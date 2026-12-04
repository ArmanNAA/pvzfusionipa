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
    private readonly HashSet<int> swappedSpriteComponents = new HashSet<int>();
    private readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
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
        swappedSpriteComponents.Clear();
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
            int id = img.GetInstanceID();
            if (swappedSpriteComponents.Contains(id)) continue;

            Sprite replacement = TryBuildReplacementSprite(img.sprite);
            if (replacement != null)
            {
                img.sprite = replacement;
            }
            swappedSpriteComponents.Add(id);
        }

        // 4. Swap matching SpriteRenderer textures (e.g., Main Menu / Ready-Set-Plant / HugeWave)
        SpriteRenderer[] renderers = FindObjectsOfType<SpriteRenderer>(false);
        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer sr = renderers[i];
            if (sr == null || sr.sprite == null || sr.sprite.texture == null) continue;
            int id = sr.GetInstanceID();
            if (swappedSpriteComponents.Contains(id)) continue;

            Sprite replacement = TryBuildReplacementSprite(sr.sprite);
            if (replacement != null)
            {
                sr.sprite = replacement;
            }
            swappedSpriteComponents.Add(id);
        }
    }

    private Sprite TryBuildReplacementSprite(Sprite original)
    {
        if (original == null || original.texture == null)
        {
            return null;
        }

        string texName = original.texture.name;
        if (!EnglishLocalizationManager.TryGetTexture(texName, out Texture2D replacementTex))
        {
            // Also try matching by sprite name
            if (!EnglishLocalizationManager.TryGetTexture(original.name, out replacementTex))
            {
                return null;
            }
            texName = original.name;
        }

        // Only replace full-texture sprites safely (avoid slicing mismatched sub-rects on sprite atlases)
        Rect origRect = original.rect;
        bool isFullTexture = Mathf.Abs(origRect.width - original.texture.width) <= 2f
                          && Mathf.Abs(origRect.height - original.texture.height) <= 2f;
        if (!isFullTexture)
        {
            return null;
        }

        string cacheKey = $"{texName}_{original.pixelsPerUnit:F2}_{original.pivot.x:F2}_{original.pivot.y:F2}";
        if (spriteCache.TryGetValue(cacheKey, out Sprite cached))
        {
            return cached;
        }

        Vector2 normalizedPivot = new Vector2(
            origRect.width > 0f ? original.pivot.x / origRect.width : 0.5f,
            origRect.height > 0f ? original.pivot.y / origRect.height : 0.5f
        );

        float scaleX = origRect.width > 0f ? replacementTex.width / origRect.width : 1f;
        float scaleY = origRect.height > 0f ? replacementTex.height / origRect.height : 1f;
        Vector4 origBorder = original.border;
        Vector4 scaledBorder = new Vector4(
            origBorder.x * scaleX,
            origBorder.y * scaleY,
            origBorder.z * scaleX,
            origBorder.w * scaleY
        );

        Sprite created = Sprite.Create(
            replacementTex,
            new Rect(0f, 0f, replacementTex.width, replacementTex.height),
            normalizedPivot,
            original.pixelsPerUnit,
            0,
            SpriteMeshType.FullRect,
            scaledBorder
        );
        created.name = original.name + "_EN";
        spriteCache[cacheKey] = created;
        return created;
    }
}
