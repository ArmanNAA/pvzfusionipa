using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class EnglishRuntimeTranslator : MonoBehaviour
{
    private const float ScanIntervalSeconds = 0.25f;

    private static EnglishRuntimeTranslator instance;

    private readonly Dictionary<int, string> lastTextById = new Dictionary<int, string>();
    // Component instance id -> instance id of the sprite we last inspected on it. Re-checked whenever
    // the game assigns a different sprite (hover highlights, menus built after the first scan, etc.).
    private readonly Dictionary<int, int> lastSpriteByComponent = new Dictionary<int, int>();
    private readonly HashSet<int> createdSpriteIds = new HashSet<int>();
    private readonly Dictionary<int, Sprite> spriteCache = new Dictionary<int, Sprite>();
    private float nextScanTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null || !EnglishLocalizationManager.Enabled)
        {
            return;
        }
        EnglishLocalizationManager.EnsureInitialized();
        var go = new GameObject("EnglishRuntimeTranslator");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<EnglishRuntimeTranslator>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        TranslateActiveObjects();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        lastTextById.Clear();
        lastSpriteByComponent.Clear();
        TranslateActiveObjects();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextScanTime)
        {
            return;
        }
        nextScanTime = Time.unscaledTime + ScanIntervalSeconds;
        TranslateActiveObjects();
    }

    private void TranslateActiveObjects()
    {
        if (!EnglishLocalizationManager.Enabled)
        {
            return;
        }

        // 1. Translate all active TextMeshPro components (both UGUI and World-Space)
        TMP_Text[] tmpTexts = FindObjectsOfType<TMP_Text>(false);
        for (int i = 0; i < tmpTexts.Length; i++)
        {
            TMP_Text t = tmpTexts[i];
            if (t == null) continue;
            string current = t.text;
            if (string.IsNullOrEmpty(current)) continue;

            int id = t.GetInstanceID();
            if (lastTextById.TryGetValue(id, out string prev) && prev == current)
            {
                continue;
            }

            if (EnglishLocalizationManager.ContainsCjk(current))
            {
                string translated = EnglishLocalizationManager.Translate(current);
                if (translated != current)
                {
                    t.text = translated;
                    lastTextById[id] = translated;
                    continue;
                }
            }
            lastTextById[id] = current;
        }

        // 2. Translate all active legacy UGUI Text components
        Text[] legacyTexts = FindObjectsOfType<Text>(false);
        for (int i = 0; i < legacyTexts.Length; i++)
        {
            Text t = legacyTexts[i];
            if (t == null) continue;
            string current = t.text;
            if (string.IsNullOrEmpty(current)) continue;

            int id = t.GetInstanceID();
            if (lastTextById.TryGetValue(id, out string prev) && prev == current)
            {
                continue;
            }

            if (EnglishLocalizationManager.ContainsCjk(current))
            {
                string translated = EnglishLocalizationManager.Translate(current);
                if (translated != current)
                {
                    t.text = translated;
                    lastTextById[id] = translated;
                    continue;
                }
            }
            lastTextById[id] = current;
        }

        // 3. Swap matching UI Image textures
        Image[] images = FindObjectsOfType<Image>(false);
        for (int i = 0; i < images.Length; i++)
        {
            Image img = images[i];
            if (img == null || img.sprite == null || img.sprite.texture == null) continue;
            Sprite swapped = SwapIfNeeded(img.GetInstanceID(), img.sprite);
            if (swapped != null)
            {
                img.sprite = swapped;
            }
        }

        // 4. Swap matching SpriteRenderer textures (e.g., Main Menu / Ready-Set-Plant / HugeWave)
        SpriteRenderer[] renderers = FindObjectsOfType<SpriteRenderer>(false);
        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer sr = renderers[i];
            if (sr == null || sr.sprite == null || sr.sprite.texture == null) continue;
            Sprite swapped = SwapIfNeeded(sr.GetInstanceID(), sr.sprite);
            if (swapped != null)
            {
                sr.sprite = swapped;
            }
        }
    }

    private Sprite SwapIfNeeded(int componentId, Sprite current)
    {
        int spriteId = current.GetInstanceID();
        if (lastSpriteByComponent.TryGetValue(componentId, out int lastId) && lastId == spriteId)
        {
            return null;
        }
        if (createdSpriteIds.Contains(spriteId))
        {
            lastSpriteByComponent[componentId] = spriteId;
            return null;
        }

        Sprite replacement = TryBuildReplacementSprite(current);
        lastSpriteByComponent[componentId] = replacement != null ? replacement.GetInstanceID() : spriteId;
        return replacement;
    }

    private Sprite TryBuildReplacementSprite(Sprite original)
    {
        if (original == null || original.texture == null)
        {
            return null;
        }

        int originalId = original.GetInstanceID();
        if (spriteCache.TryGetValue(originalId, out Sprite cached))
        {
            return cached;
        }

        Texture2D sourceTex = original.texture;
        if (!EnglishLocalizationManager.TryGetTexture(sourceTex.name, out Texture2D replacementTex))
        {
            // Also try matching by sprite name, but only when the sprite covers its whole texture
            // (a sprite name match on an atlas would otherwise stretch one sub-image over the atlas).
            if (!EnglishLocalizationManager.TryGetTexture(original.name, out replacementTex) || !CoversWholeTexture(original))
            {
                spriteCache[originalId] = null;
                return null;
            }
        }

        // Map the original sprite's rect (which may be trimmed or be one cell of an atlas)
        // onto the replacement texture. The English textures are drawn at the same layout as
        // the originals, so a proportional mapping keeps every sub-sprite in place.
        float scaleX = sourceTex.width > 0 ? (float)replacementTex.width / sourceTex.width : 1f;
        float scaleY = sourceTex.height > 0 ? (float)replacementTex.height / sourceTex.height : 1f;

        Rect origRect = original.rect;
        float x = Mathf.Clamp(origRect.x * scaleX, 0f, replacementTex.width);
        float y = Mathf.Clamp(origRect.y * scaleY, 0f, replacementTex.height);
        float w = Mathf.Clamp(origRect.width * scaleX, 1f, replacementTex.width - x);
        float h = Mathf.Clamp(origRect.height * scaleY, 1f, replacementTex.height - y);
        Rect newRect = new Rect(x, y, w, h);

        Vector2 normalizedPivot = new Vector2(
            origRect.width > 0f ? original.pivot.x / origRect.width : 0.5f,
            origRect.height > 0f ? original.pivot.y / origRect.height : 0.5f
        );

        Vector4 origBorder = original.border;
        Vector4 scaledBorder = new Vector4(
            origBorder.x * scaleX,
            origBorder.y * scaleY,
            origBorder.z * scaleX,
            origBorder.w * scaleY
        );

        Sprite created;
        try
        {
            created = Sprite.Create(
                replacementTex,
                newRect,
                normalizedPivot,
                original.pixelsPerUnit * scaleX,
                0,
                SpriteMeshType.FullRect,
                scaledBorder
            );
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[EnglishLocalization] Could not build sprite for {original.name}: {ex.Message}");
            spriteCache[originalId] = null;
            return null;
        }

        created.name = original.name + "_EN";
        spriteCache[originalId] = created;
        createdSpriteIds.Add(created.GetInstanceID());
        return created;
    }

    private static bool CoversWholeTexture(Sprite sprite)
    {
        Rect r = sprite.rect;
        return Mathf.Abs(r.width - sprite.texture.width) <= 8f
            && Mathf.Abs(r.height - sprite.texture.height) <= 8f;
    }
}
