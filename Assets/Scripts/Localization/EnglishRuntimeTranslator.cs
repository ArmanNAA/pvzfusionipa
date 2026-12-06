using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class EnglishRuntimeTranslator : MonoBehaviour
{
    // Text and sprites are scanned on alternating ticks, so each is checked every 0.25s
    // but the cost is split across two frames instead of landing on one.
    private const float TickIntervalSeconds = 0.125f;
    private const int MaxTrackedComponents = 20000;

    private static EnglishRuntimeTranslator instance;

    // Legacy UI Text only understands closed <b>/<i>/<size>/<color> tags and prints anything else
    // literally. The pack's strings are written for TextMeshPro, so drop the tags legacy Text can't use.
    private static readonly Regex LegacyUnsupportedTag = new Regex(
        @"</?(size|align|alpha|line-height|voffset|font|mark|cspace|mspace|indent|margin|pos|sprite|lowercase|uppercase|smallcaps|s|u|sup|sub|nobr|width|rotate|style|link|gradient|page)(=[^>]*)?>",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex SizeTag = new Regex(@"</?size(=[^>]*)?>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex AnyTag = new Regex(@"<[^>]*>", RegexOptions.Compiled);

    private readonly Dictionary<int, string> lastTextById = new Dictionary<int, string>();
    // Component instance id -> the Chinese text it held before we translated it.
    private readonly Dictionary<int, string> sourceTextById = new Dictionary<int, string>();
    // Component instance id -> instance id of the sprite we last inspected on it. Re-checked whenever
    // the game assigns a different sprite (hover highlights, menus built after the first scan, etc.).
    private readonly Dictionary<int, int> lastSpriteByComponent = new Dictionary<int, int>();
    private readonly HashSet<int> createdSpriteIds = new HashSet<int>();
    private readonly Dictionary<int, Sprite> spriteCache = new Dictionary<int, Sprite>();
    // Texture instance id -> whether the English pack has a texture with that name. Lets gameplay
    // sprites (plants, zombies, bullets, which never have replacements) be rejected without
    // allocating texture.name strings.
    private readonly Dictionary<int, bool> textureHasReplacement = new Dictionary<int, bool>();
    private float nextTickTime;
    private bool spritePassNext;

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
        sourceTextById.Clear();
        lastSpriteByComponent.Clear();
        TranslateActiveObjects();
    }

    private void Update()
    {
        if (!EnglishLocalizationManager.Enabled || Time.unscaledTime < nextTickTime)
        {
            return;
        }
        nextTickTime = Time.unscaledTime + TickIntervalSeconds;

        if (lastTextById.Count > MaxTrackedComponents)
        {
            lastTextById.Clear();
            sourceTextById.Clear();
        }
        if (lastSpriteByComponent.Count > MaxTrackedComponents) lastSpriteByComponent.Clear();

        if (spritePassNext)
        {
            TranslateSprites();
        }
        else
        {
            TranslateTexts();
        }
        spritePassNext = !spritePassNext;
    }

    /// <summary>
    /// The text a label held before it was translated (the game's original Chinese), or its
    /// current text if it hasn't been translated. Game code that recognises labels by their
    /// Chinese text should read this instead of <c>label.text</c>, so the check works whether
    /// or not the translator has already run on that label.
    /// </summary>
    public static string SourceText(TMP_Text label)
    {
        if (label == null) return null;
        string current = label.text;
        if (instance == null) return current;
        int id = label.GetInstanceID();
        if (instance.sourceTextById.TryGetValue(id, out string source)
            && instance.lastTextById.TryGetValue(id, out string translated)
            && translated == current)
        {
            return source;
        }
        return current;
    }

    private void TranslateActiveObjects()
    {
        if (!EnglishLocalizationManager.Enabled)
        {
            return;
        }
        TranslateTexts();
        TranslateSprites();
    }

    private void TranslateTexts()
    {
        // 1. Translate all active TextMeshPro components (both UGUI and World-Space)
        TMP_Text[] tmpTexts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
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

            if (EnglishLocalizationManager.ContainsCjk(current) || EnglishLocalizationManager.IsLevelName(current))
            {
                string translated = TranslateContextual(t, current);
                if (translated != current && !t.richText)
                {
                    translated = AnyTag.Replace(translated, string.Empty);
                }
                if (translated != current)
                {
                    translated = StripSizeTagIfShortUi(translated);
                    t.text = translated;
                    FitTranslatedTmpText(t, current, translated);
                    lastTextById[id] = translated;
                    sourceTextById[id] = current;
                    continue;
                }
            }
            lastTextById[id] = current;
        }

        // 2. Translate all active legacy UGUI Text components
        Text[] legacyTexts = FindObjectsByType<Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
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

            if (EnglishLocalizationManager.ContainsCjk(current) || EnglishLocalizationManager.IsLevelName(current))
            {
                string translated = TranslateContextual(t, current);
                if (translated != current)
                {
                    translated = t.supportRichText
                        ? LegacyUnsupportedTag.Replace(translated, string.Empty)
                        : AnyTag.Replace(translated, string.Empty);
                }
                if (translated != current)
                {
                    t.text = translated;
                    lastTextById[id] = translated;
                    sourceTextById[id] = current;
                    continue;
                }
            }
            lastTextById[id] = current;
        }

    }

    private static string TranslateContextual(Component label, string current)
    {
        string trimmed = current.Trim();
        if (label != null && IsActionButtonLabel(label))
        {
            if (trimmed == "关闭") return "Close";
            if (trimmed == "开启") return "Open";
        }
        return EnglishLocalizationManager.Translate(current);
    }

    private static string StripSizeTagIfShortUi(string text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf("size", System.StringComparison.OrdinalIgnoreCase) < 0)
            return text;
        string plain = AnyTag.Replace(text, string.Empty).Trim();
        // Strip PC-tuned <size=...> tags from short UI labels so TMP auto-sizing can fit iOS buttons cleanly.
        if (plain.Length <= 48 && plain.IndexOf('\n') < 0)
        {
            return SizeTag.Replace(text, string.Empty);
        }
        return text;
    }

    private static bool IsActionButtonLabel(Component label)
    {
        if (label.GetComponentInParent<Toggle>() != null)
        {
            return false;
        }
        if (label.GetComponentInParent<Button>() != null
            || label.GetComponentInParent<UIButton>() != null
            || label.GetComponentInParent<UIBtn>() != null
            || label.GetComponentInParent<NormalBtn>() != null)
        {
            return true;
        }
        string n = label.gameObject.name;
        string p = label.transform.parent != null ? label.transform.parent.name : string.Empty;
        return n.IndexOf("Close", System.StringComparison.OrdinalIgnoreCase) >= 0
            || p.IndexOf("Close", System.StringComparison.OrdinalIgnoreCase) >= 0
            || p.IndexOf("Cancel", System.StringComparison.OrdinalIgnoreCase) >= 0
            || p.IndexOf("Exit", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static void FitTranslatedTmpText(TMP_Text t, string source, string translated)
    {
        if (t == null || string.IsNullOrEmpty(translated)) return;
        string plain = AnyTag.Replace(translated, string.Empty).Trim();
        if (plain.Length == 0 || plain.Length > 48 || plain.IndexOf('\n') >= 0) return;

        bool isSingleWord = plain.IndexOf(' ') < 0;
        bool isAlmanacHeader = plain.IndexOf("Almanac", System.StringComparison.OrdinalIgnoreCase) >= 0;
        if (!t.enableAutoSizing && (plain.Length > source.Length || isAlmanacHeader))
        {
            float maxSize = t.fontSize > 0f ? t.fontSize : 24f;
            t.enableAutoSizing = true;
            t.fontSizeMax = maxSize;
            t.fontSizeMin = Mathf.Max(8f, maxSize * (isAlmanacHeader ? 0.35f : 0.45f));
        }
        if (isSingleWord || isAlmanacHeader)
        {
            t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Overflow;
        }
    }

    private void TranslateSprites()
    {
        // 3. Swap matching UI Image textures
        Image[] images = FindObjectsByType<Image>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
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
        SpriteRenderer[] renderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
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

        if (!MayHaveReplacement(current))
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

        if (sourceTex.width <= 0 || sourceTex.height <= 0 || replacementTex.width <= 0 || replacementTex.height <= 0)
        {
            spriteCache[originalId] = null;
            return null;
        }
        float srcAspect = (float)sourceTex.width / sourceTex.height;
        float repAspect = (float)replacementTex.width / replacementTex.height;
        float aspectRatioDiff = srcAspect > repAspect ? srcAspect / repAspect : repAspect / srcAspect;
        if (aspectRatioDiff > 1.35f)
        {
            spriteCache[originalId] = null;
            return null;
        }

        // Map the original sprite's rect (which may be trimmed or be one cell of an atlas)
        // onto the replacement texture. The English textures are drawn at the same layout as
        // the originals, so a proportional mapping keeps every sub-sprite in place.
        float scaleX = (float)replacementTex.width / sourceTex.width;
        float scaleY = (float)replacementTex.height / sourceTex.height;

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

    private bool MayHaveReplacement(Sprite sprite)
    {
        Texture2D tex = sprite.texture;
        int texId = tex.GetInstanceID();
        if (!textureHasReplacement.TryGetValue(texId, out bool has))
        {
            has = EnglishLocalizationManager.TryGetTexture(tex.name, out _);
            textureHasReplacement[texId] = has;
        }
        // A whole-texture sprite can also match by sprite name (handled in TryBuildReplacementSprite).
        return has || CoversWholeTexture(sprite);
    }

    private static bool CoversWholeTexture(Sprite sprite)
    {
        Rect r = sprite.rect;
        return Mathf.Abs(r.width - sprite.texture.width) <= 8f
            && Mathf.Abs(r.height - sprite.texture.height) <= 8f;
    }
}
