using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Fits the authored UI inside the platform's usable screen rectangle.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class UISafeAreaAdapter : MonoBehaviour, ICanvasRaycastFilter
{
    private RectTransform layout;
    private RectTransform referenceParent;
    private Vector2 originalMin;
    private Vector2 originalMax;
    private Vector2 originalPosition;
    private Vector3 originalScale;
    private Rect previousSafeArea;
    private Vector2 previousResolution;
    private Vector2 previousParentSize;
    private bool previousProjectedValid;
    private bool previousUsesLetterbox;
    private Vector2 hitTestResolution;
    private float hitTestScale;
    private bool hasLayout;
    private bool wasAnimatingEntrance;
    private bool hasHitGeometry;
    private bool fitInteractiveGeometry = true;
    private RectTransform menuBackdrop;
    private float menuBackdropAspect;
    private RectTransform viewportLayer;
    private bool preparedArt;
    private bool titleScreen;
    private readonly List<TitleArtwork> legacyArtwork = new List<TitleArtwork>();
    private float legacyArtworkWidth;
    private readonly List<TitleCreditPair> titleCredits = new List<TitleCreditPair>();

    private readonly struct TitleCreditPair
    {
        public readonly TMP_Text Shadow;
        public readonly TMP_Text Foreground;

        public TitleCreditPair(TMP_Text shadow, TMP_Text foreground)
        {
            Shadow = shadow;
            Foreground = foreground;
        }
    }

    private readonly struct TitleArtwork
    {
        public readonly RectTransform Rect;
        public readonly Vector2 Position;
        public readonly Vector3 Scale;

        public TitleArtwork(RectTransform rect)
        {
            Rect = rect;
            Position = rect.anchoredPosition;
            Scale = rect.localScale;
        }
    }
    private readonly Vector3[] corners = new Vector3[4];

    public static UISafeAreaAdapter Attach(GameObject root)
    {
        if (root == null || !root.TryGetComponent<RectTransform>(out _)) return null;
        return root.TryGetComponent<UISafeAreaAdapter>(out var adapter) ? adapter : root.AddComponent<UISafeAreaAdapter>();
    }

    private void Awake() => layout = GetComponent<RectTransform>();

    private void OnEnable()
    {
        IOSDisplayAdapter.SafeAreaChanged += Refresh;
        hasLayout = false;
        hasHitGeometry = false;
    }

    private void OnDisable() => IOSDisplayAdapter.SafeAreaChanged -= Refresh;

    private bool HasUnsettledEntrance()
    {
        if (!Application.isPlaying) return false;
        if (GetComponent<MainMenu>() == null && GetComponent<BaseMenu>() == null) return false;
        if (!TryGetComponent<Animator>(out var anim) || !anim.isActiveAndEnabled || anim.runtimeAnimatorController == null)
            return false;
        if (anim.IsInTransition(0)) return true;
        AnimatorStateInfo state = anim.GetCurrentAnimatorStateInfo(0);
        return state.normalizedTime < 1f && (state.IsName("enter") || state.IsName("Enter")
            || state.IsName("Base Layer.enter") || state.IsName("Base Layer.Enter")
            || state.IsName("ShopEnter") || state.IsName("Base Layer.ShopEnter"));
    }

    private void LateUpdate()
    {
        if (GetComponent<MainMenu>() != null || GetComponent<BaseMenu>() != null)
        {
            if (HasUnsettledEntrance())
                wasAnimatingEntrance = true;
            else if (wasAnimatingEntrance)
            {
                wasAnimatingEntrance = false;
                hasLayout = false;
            }
        }
        Refresh();
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;
        float scale = canvas.rootCanvas.scaleFactor;
        if (hasHitGeometry && Mathf.Approximately(hitTestScale, scale)
            && hitTestResolution == new Vector2(IOSDisplayAdapter.ViewportSize.x, IOSDisplayAdapter.ViewportSize.y)) return;

        hasHitGeometry = true;
        hitTestScale = scale;
        hitTestResolution = new Vector2(IOSDisplayAdapter.ViewportSize.x, IOSDisplayAdapter.ViewportSize.y);
        RefreshHitTargets();
    }

    public void RefreshHitTargets()
    {
        foreach (var control in GetComponentsInChildren<Selectable>(true))
            EnsureTouchTarget(control.targetGraphic);
        foreach (var control in GetComponentsInChildren<UIButton>(true))
            EnsureTouchTarget(control.HitGraphic);
        foreach (var control in GetComponentsInChildren<TheButton>(true))
            EnsureTouchTarget(control.HitGraphic);
        foreach (var control in GetComponentsInChildren<CardUI>(true))
            EnsureTouchTarget(control.GetComponent<Graphic>());
        foreach (var control in GetComponentsInChildren<IZECard>(true))
            EnsureTouchTarget(control.GetComponent<Graphic>());
        foreach (var control in GetComponentsInChildren<ShovelMgr>(true))
            EnsureTouchTarget(control.GetComponent<Graphic>());
        foreach (var control in GetComponentsInChildren<GloveMgr>(true))
            EnsureTouchTarget(control.GetComponent<Graphic>());
        foreach (var control in GetComponentsInChildren<InGameTool>(true))
        {
            var graphic = control.GetComponent<Graphic>();
            if (graphic == null)
            {
                var hammer = control.transform.Find("hammer");
                if (hammer != null) graphic = hammer.GetComponent<Graphic>();
            }
            EnsureTouchTarget(graphic);
        }
    }

    private void OnTransformParentChanged()
    {
        hasLayout = false;
        hasHitGeometry = false;
    }

    private void OnTransformChildrenChanged() => InvalidateLayout();

    internal void InvalidateLayout()
    {
        hasLayout = false;
        hasHitGeometry = false;
    }

    internal void UseViewportAnchorsOnly()
    {
        fitInteractiveGeometry = false;
        InvalidateLayout();
    }

    private void Refresh() => ApplyViewport(IOSDisplayAdapter.SafeArea, IOSDisplayAdapter.ViewportSize.x, IOSDisplayAdapter.ViewportSize.y, true);

    // Synthetic viewport arguments let geometry be verified without changing Screen or a device.
    public bool ApplyViewport(Rect safeArea, int width, int height) => ApplyViewport(safeArea, width, height, false);

    private bool ApplyViewport(Rect safeArea, int width, int height, bool projectFromScreen)
    {
        if (layout == null) layout = GetComponent<RectTransform>();
        if (width <= 0 || height <= 0 || !(layout.parent is RectTransform parent))
            return false;

        // An ancestor already applies the viewport transform to its entire subtree.
        var outer = parent.GetComponentInParent<UISafeAreaAdapter>();
        if (outer != null && outer.isActiveAndEnabled) return false;
        if (parent.rect.width <= 0f || parent.rect.height <= 0f) return false;

        var izHud = GetComponent<InGameUI_IZ>();
        if (referenceParent != parent)
        {
            // This authored root has a historical negative size delta and fixed scale.
            // Give both prefab previews and mounted IZ gameplay the same safe-area root.
            if (izHud != null) InGameHudControls.Stretch(layout);
            else PrepareAuthoredArt();
            referenceParent = parent;
            originalMin = layout.anchorMin;
            originalMax = layout.anchorMax;
            originalPosition = layout.anchoredPosition;
            originalScale = layout.localScale;
            hasLayout = false;
        }

        Vector4 inset = IOSDisplayAdapter.ComputeNormalizedSafePadding(safeArea, width, height);
        Vector2 min = new Vector2(inset.x, inset.y);
        Vector2 max = new Vector2(1f - inset.z, 1f - inset.w);
        Vector2 projectedMin = Vector2.zero;
        Vector2 projectedMax = Vector2.one;
        bool projectedValid = projectFromScreen && IOSDisplayAdapter.GetSafeAnchors(layout, out projectedMin, out projectedMax);
        if (projectedValid)
        {
            min = projectedMin;
            max = projectedMax;
        }
        bool usesLetterbox = IOSDisplayAdapter.UsesLetterbox;
        Vector2 resolution = new Vector2(width, height);
        if (hasLayout && previousSafeArea == safeArea && previousResolution == resolution
            && previousParentSize == parent.rect.size
            && previousProjectedValid == projectedValid
            && previousUsesLetterbox == usesLetterbox)
            return true;
        hasLayout = true;
        hasHitGeometry = false;
        previousSafeArea = safeArea;
        previousResolution = resolution;
        previousParentSize = parent.rect.size;
        previousProjectedValid = projectedValid;
        previousUsesLetterbox = usesLetterbox;
        Vector2 size = max - min;
        layout.anchorMin = RemapAnchor(originalMin, min, max);
        layout.anchorMax = RemapAnchor(originalMax, min, max);
        bool isAuthoredTitle41 = GetComponent<MainMenu>() != null;
        if (isAuthoredTitle41)
        {
            Rect parentRect = parent.rect;
            Rect safeRect = Rect.MinMaxRect(
                parentRect.xMin + parentRect.width * min.x,
                parentRect.yMin + parentRect.height * min.y,
                parentRect.xMin + parentRect.width * max.x,
                parentRect.yMin + parentRect.height * max.y);
            float fit = Mathf.Min(safeRect.width / 1920f, safeRect.height / 1080f);
            Vector2 anchorCenter = parentRect.min + Vector2.Scale(parentRect.size, (layout.anchorMin + layout.anchorMax) * 0.5f);
            layout.anchoredPosition = (safeRect.center - anchorCenter) + originalPosition * fit;
            layout.localScale = originalScale * fit;
            bool titleSettled = !HasUnsettledEntrance();
            if (fitInteractiveGeometry && titleSettled)
                FitInteractiveGeometry(parent, min, max, minFit: Application.isPlaying ? 0.90f : 0f);
            else if (!titleSettled)
                hasLayout = false;
            EnsureTitleEdgeBleed(parentRect, Mathf.Abs(layout.localScale.x / originalScale.x));
            return true;
        }
        // Fully stretched controls lay themselves out against the new anchors. Older
        // authored fixed-coordinate menus keep their shape and shrink uniformly.
        float scale = originalMax == originalMin ? Mathf.Min(size.x, size.y) : 1f;
        layout.anchoredPosition = originalPosition * scale;
        layout.localScale = originalScale * scale;
        GetComponent<GameLevel.RogueShooting.AlmanacShootingMenu>()?.FitPaperLayout();
        if (izHud != null)
            izHud.FitHud();
        else if (TryGetComponent<InGameUIMgr>(out var battleHud) && battleHud != null)
        {
            battleHud.RefreshLayoutImmediate();
            RefreshHitTargets();
        }
        else if (fitInteractiveGeometry && (GetComponent<BaseMenu>() != null || titleScreen)
            && GetComponent<InGameUIMgr>() == null)
        {
            if (HasUnsettledEntrance())
                hasLayout = false;
            else
                FitInteractiveGeometry(parent, min, max);
        }
        FitMenuBackdrop(parent);
        FitViewportLayer(parent, min);
        FitLegacyHudBack(parent, max);
        return true;
    }

    private void EnsureTitleEdgeBleed(Rect parentRect, float fit)
    {
        if (Mathf.Abs(parentRect.width - 1920f) < 2f && Mathf.Abs(parentRect.height - 1080f) < 2f && fit >= 0.999f)
            return;
        float invScaleX = Mathf.Abs(layout.localScale.x) > 0.001f ? 1f / Mathf.Abs(layout.localScale.x) : 1f;
        float invScaleY = Mathf.Abs(layout.localScale.y) > 0.001f ? 1f / Mathf.Abs(layout.localScale.y) : 1f;
        float w = Mathf.Max(parentRect.width * invScaleX * 1.1f, 2200f);
        float h = Mathf.Max(parentRect.height * invScaleY * 1.1f, 1600f);
        var bleed = layout.Find("TitleEdgeBleed") as RectTransform;
        if (bleed == null)
        {
            bleed = EvolutionCardPanel.MakeRect("TitleEdgeBleed", layout);
            bleed.anchorMin = bleed.anchorMax = new Vector2(0.5f, 0.5f);
            bleed.pivot = new Vector2(0.5f, 0.5f);

            var sky = EvolutionCardPanel.MakeRect("SkyBleed", bleed);
            sky.anchorMin = new Vector2(0f, 0.45f);
            sky.anchorMax = new Vector2(1f, 1f);
            sky.offsetMin = sky.offsetMax = Vector2.zero;
            var skyImg = sky.gameObject.AddComponent<Image>();
            skyImg.color = new Color32(128, 204, 246, 255);
            skyImg.raycastTarget = false;

            var sand = EvolutionCardPanel.MakeRect("BeachBleed", bleed);
            sand.anchorMin = new Vector2(0f, 0f);
            sand.anchorMax = new Vector2(1f, 0.45f);
            sand.offsetMin = sand.offsetMax = Vector2.zero;
            var sandImg = sand.gameObject.AddComponent<Image>();
            sandImg.color = new Color32(215, 180, 118, 255);
            sandImg.raycastTarget = false;
        }
        bleed.SetAsFirstSibling();
        bleed.anchoredPosition = Vector2.zero;
        bleed.sizeDelta = new Vector2(w, h);
    }

    private void FitLegacyHudBack(RectTransform parent, Vector2 safeMax)
    {
        if (GetComponent<InGameUIMgr>() == null || GetComponent<InGameUI>() != null ||
            !(layout.Find("BackToMenu") is RectTransform back)) return;
        Vector2 corner = parent.rect.min + Vector2.Scale(parent.rect.size, safeMax);
        Vector2 localCorner = layout.InverseTransformPoint(parent.TransformPoint(corner));
        back.anchorMin = back.anchorMax = layout.pivot;
        back.pivot = Vector2.one;
        back.anchoredPosition = localCorner + new Vector2(-12f, -10f);
    }

    private void PrepareAuthoredArt()
    {
        if (preparedArt) return;
        preparedArt = true;
        if (GetComponent<MainMenu>() != null)
        {
            // The title uses its own safe-area scale and edge bleed.
            titleScreen = false;
            return;
        }
        titleScreen = GetComponent<MainMenu_Mgr>() != null;
        bool adventure = GetComponent<AdvantureMenu>() != null || GetComponent<AdvantureMenu2>() != null;
        if (!titleScreen && !adventure) return;

        if (titleScreen)
            PrepareTitleCredits();

        if (adventure)
        {
            foreach (string name in new[] { "Goback", "MissionAward", "StarAward", "StarGame", "ChangeDifficulty" })
                if (layout.Find(name) is RectTransform button)
                    button.localScale *= 0.68f;
        }

        var background = layout.Find("Background");
        if (background == null) background = layout.Find("Sky");
        var image = background != null ? background.GetComponent<Image>() : null;
        if (image == null || image.sprite == null || image.sprite.rect.height <= 0f) return;
        menuBackdrop = image.rectTransform;
        menuBackdropAspect = image.sprite.rect.width / image.sprite.rect.height;
        image.preserveAspect = true;
        image.raycastTarget = false;
        if (GetComponent<MainMenu_Mgr>() != null)
        {
            legacyArtworkWidth = menuBackdrop.rect.width;
            foreach (string name in new[] { "House", "Tree" })
                if (layout.Find(name) is RectTransform art)
                    legacyArtwork.Add(new TitleArtwork(art));
        }
    }

    private void PrepareTitleCredits()
    {
        foreach (var (shadowPath, foregroundPath) in new[]
        {
            ("Leaves/info", "Leaves/info2"),
            ("Leaves/info3", "Leaves/info4")
        })
        {
            var shadow = layout.Find(shadowPath)?.GetComponent<TMP_Text>();
            var foreground = layout.Find(foregroundPath)?.GetComponent<TMP_Text>();
            if (shadow == null && foreground == null) continue;
            if (viewportLayer == null)
                viewportLayer = EvolutionCardPanel.MakeRect("Title viewport", layout);
            if (shadow != null)
                ConfigureTitleCreditText(shadow, true);
            if (foreground != null)
                ConfigureTitleCreditText(foreground, false);
            titleCredits.Add(new TitleCreditPair(shadow, foreground));
        }
    }

    private void ConfigureTitleCreditText(TMP_Text credit, bool allowRaycast)
    {
        credit.transform.SetParent(viewportLayer, false);
        credit.enableAutoSizing = true;
        credit.fontSizeMin = 12f;
        credit.fontSizeMax = 16f;
        credit.alignment = TextAlignmentOptions.MidlineLeft;
        credit.raycastTarget = allowRaycast;
    }

    private void FitMenuBackdrop(RectTransform parent)
    {
        if (menuBackdrop == null || menuBackdropAspect <= 0f) return;
        Rect visible = RectIn(parent, layout);
        float height = Mathf.Max(visible.height, visible.width / menuBackdropAspect);
        menuBackdrop.anchorMin = menuBackdrop.anchorMax = layout.pivot;
        menuBackdrop.pivot = new Vector2(0.5f, 0.5f);
        menuBackdrop.localScale = Vector3.one;
        menuBackdrop.anchoredPosition = visible.center;
        menuBackdrop.sizeDelta = new Vector2(height * menuBackdropAspect, height);
        if (legacyArtworkWidth <= 0f) return;
        float artworkScale = menuBackdrop.sizeDelta.x / legacyArtworkWidth;
        foreach (var layer in legacyArtwork)
        {
            layer.Rect.anchoredPosition = visible.center + layer.Position * artworkScale;
            layer.Rect.localScale = layer.Scale * artworkScale;
        }
    }

    internal void AttachViewportLayer(RectTransform layer)
    {
        viewportLayer = layer;
        hasLayout = false;
    }

    private void FitViewportLayer(RectTransform parent, Vector2 safeMin)
    {
        if (viewportLayer == null) return;
        Rect visible = RectIn(parent, layout);
        float scaleX = Mathf.Max(0.001f, Mathf.Abs(layout.localScale.x));
        float scaleY = Mathf.Max(0.001f, Mathf.Abs(layout.localScale.y));
        viewportLayer.anchorMin = viewportLayer.anchorMax = layout.pivot;
        viewportLayer.pivot = new Vector2(0.5f, 0.5f);
        viewportLayer.localScale = new Vector3(1f / scaleX, 1f / scaleY, 1f);
        viewportLayer.anchoredPosition = visible.center;
        viewportLayer.sizeDelta = Vector2.Scale(visible.size, new Vector2(scaleX, scaleY));
        foreach (var corner in viewportLayer.GetComponentsInChildren<EvolutionEntryButton>(true))
            corner.FitCorner();
        for (int i = 0; i < titleCredits.Count; i++)
        {
            Vector2 basePos = new Vector2(24f, 16f + (titleCredits.Count - i - 1) * 32f);
            Vector2 creditSize = new Vector2(viewportLayer.rect.width * 0.26f, 30f);
            if (titleCredits[i].Shadow != null)
            {
                var sRect = titleCredits[i].Shadow.rectTransform;
                sRect.anchorMin = sRect.anchorMax = safeMin;
                sRect.pivot = Vector2.zero;
                sRect.anchoredPosition = basePos + new Vector2(1.5f, -1.5f);
                sRect.sizeDelta = creditSize;
                if (sRect.TryGetComponent<BoxCollider2D>(out var box))
                {
                    box.size = creditSize;
                    box.offset = creditSize * 0.5f;
                }
            }
            if (titleCredits[i].Foreground != null)
            {
                var fRect = titleCredits[i].Foreground.rectTransform;
                fRect.anchorMin = fRect.anchorMax = safeMin;
                fRect.pivot = Vector2.zero;
                fRect.anchoredPosition = basePos;
                fRect.sizeDelta = creditSize;
            }
        }
    }

    public bool IsRaycastLocationValid(Vector2 screenPosition, Camera eventCamera)
    {
        // CameraCanvasRaycaster has already tested the physical point before
        // projecting onto its moving canvas plane. Its adjusted point can be
        // outside the physical viewport pitch while still hitting a valid graphic.
        if (IOSDisplayAdapter.UsesLetterbox && eventCamera != null
            && GetComponentInParent<Canvas>() is Canvas canvas
            && canvas.rootCanvas.TryGetComponent<CameraCanvasRaycaster>(out _))
            return true;
        Rect safe = IOSDisplayAdapter.SafeArea;
        return safe.width <= 0 || safe.height <= 0 || safe.Contains(screenPosition);
    }

    private void FitInteractiveGeometry(RectTransform parent, Vector2 min, Vector2 max, float minFit = 0f)
    {
        if (!TryGetBounds(out Rect authored, true)) return;
        float padding = GetComponent<GameLevel.RogueShooting.AlmanacShootingMenu>() != null ||
            GetComponent<GameLevel.Abyss.AbyssStorageMenu>() != null ? 24f : 3f;
        Rect safe = Rect.MinMaxRect(
            parent.rect.xMin + parent.rect.width * min.x + padding, parent.rect.yMin + parent.rect.height * min.y + padding,
            parent.rect.xMax * max.x - padding + parent.rect.xMin * (1f - max.x), parent.rect.yMin + parent.rect.height * max.y - padding);
        float fit = Mathf.Clamp(Mathf.Min(1f, safe.width / Mathf.Max(1f, authored.width), safe.height / Mathf.Max(1f, authored.height)), minFit, 1f);
        Vector2 pivot = layout.localPosition;
        Vector2 lower = pivot + (authored.min - pivot) * fit;
        Vector2 upper = pivot + (authored.max - pivot) * fit;
        layout.localScale *= fit;
        layout.anchoredPosition += new Vector2(
            Mathf.Clamp(0f, safe.xMin - lower.x, safe.xMax - upper.x),
            Mathf.Clamp(0f, safe.yMin - lower.y, safe.yMax - upper.y));
    }

    public bool TryGetInteractiveBounds(out Rect bounds) => TryGetBounds(out bounds, false);

    private bool TryGetBounds(out Rect bounds, bool fitRoot)
    {
        bounds = default;
        if (layout == null) layout = GetComponent<RectTransform>();
        if (!(layout.parent is RectTransform parent)) return false;

        Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        foreach (var rect in ControlRects())
        {
            if (rect == null || !IsVisibleChild(rect) ||
                (fitRoot && viewportLayer != null && rect.IsChildOf(viewportLayer))) continue;
            Rect visible = RectIn(rect, parent);
            // Scroll and zoom content intentionally extends beyond its stencil.
            // Fit what can be interacted with inside the viewport.
            for (Transform node = rect.parent; node != null && node != parent; node = node.parent)
            {
                var rectMask = node.GetComponent<RectMask2D>();
                var stencil = node.GetComponent<Mask>();
                if ((rectMask == null || !rectMask.enabled) && (stencil == null || !stencil.enabled)) continue;
                if (!(node is RectTransform clip)) continue;
                Rect limit = RectIn(clip, parent);
                visible = Rect.MinMaxRect(Mathf.Max(visible.xMin, limit.xMin), Mathf.Max(visible.yMin, limit.yMin),
                    Mathf.Min(visible.xMax, limit.xMax), Mathf.Min(visible.yMax, limit.yMax));
                if (visible.width <= 0f || visible.height <= 0f) break;
            }
            if (visible.width <= 0f || visible.height <= 0f) continue;
            min = Vector2.Min(min, visible.min);
            max = Vector2.Max(max, visible.max);
        }

        if (float.IsInfinity(min.x)) return false;
        bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return true;
    }

    private Rect RectIn(RectTransform rect, RectTransform space)
    {
        rect.GetWorldCorners(corners);
        Vector2 min = space.InverseTransformPoint(corners[0]);
        Vector2 max = min;
        for (int i = 1; i < corners.Length; i++)
        {
            Vector2 corner = space.InverseTransformPoint(corners[i]);
            min = Vector2.Min(min, corner);
            max = Vector2.Max(max, corner);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private IEnumerable<RectTransform> ControlRects()
    {
        if (GetComponent<GameLevel.RogueShooting.AlmanacShootingMenu>() != null &&
            Round17MenuBindings.Find(layout, "Design1920") is RectTransform shootingFrame)
            yield return shootingFrame;
        if (GetComponent<GameLevel.Abyss.AbyssStorageMenu>() != null &&
            layout.Find("Background") is RectTransform warehouseFrame)
            yield return warehouseFrame;

        foreach (var graphic in VisibleControlGraphics())
            if (graphic != null && graphic.enabled) yield return graphic.rectTransform;
        foreach (var scroll in GetComponentsInChildren<ScrollRect>(true))
            if (scroll.enabled) yield return scroll.transform as RectTransform;
        foreach (var card in GetComponentsInChildren<CardUI>(true))
            if (card.enabled) yield return card.transform as RectTransform;
        foreach (var card in GetComponentsInChildren<IZECard>(true))
            if (card.enabled) yield return card.transform as RectTransform;
        bool choiceMenu = GetComponent<MultipleChoiceMenu>() != null || GetComponent<MultipleChoiceMenu3>() != null ||
            GetComponent<EveBuffMenu>() != null;
        if (!choiceMenu) yield break;
        foreach (var window in GetComponentsInChildren<BaseWindow>(true))
        {
            if (!window.enabled) continue;
            yield return window.transform as RectTransform;
            if (window.frameImage != null && window.frameImage.enabled)
                yield return window.frameImage.rectTransform;
        }
    }

    private IEnumerable<Graphic> VisibleControlGraphics()
    {
        foreach (var control in GetComponentsInChildren<Selectable>(true))
            if (control.enabled) yield return control.targetGraphic;
        foreach (var control in GetComponentsInChildren<UIButton>(true))
            if (control.enabled) yield return control.HitGraphic;
        foreach (var control in GetComponentsInChildren<TheButton>(true))
            if (control.enabled) yield return control.HitGraphic;
        if (!titleScreen) yield break;
        foreach (var control in GetComponentsInChildren<MainMenu_Btn>(true))
            if (control.enabled) yield return control.GetComponent<Image>();
        foreach (string name in new[] { "Nameboard", "Nameboard2", "Setname", "Playername", "Grave" })
            yield return layout.Find(name)?.GetComponent<Graphic>();
    }

    private bool IsVisibleChild(Transform child)
    {
        for (var node = child; node != null; node = node.parent)
        {
            if (!node.gameObject.activeSelf) return false;
            if (node.TryGetComponent<CanvasGroup>(out var group) && group.alpha <= 0.001f) return false;
            if (node == layout) break;
        }
        return true;
    }

    public static Vector2 RemapAnchor(Vector2 anchor, Vector2 min, Vector2 max) =>
        min + Vector2.Scale(max - min, anchor);

    public static float TouchTargetPixels(float dpi) =>
        44f * (dpi > 0f ? Mathf.Clamp(Mathf.Round(dpi / 132f), 1f, 3f) : 2f);

    public static void EnsureTouchTarget(Graphic graphic)
    {
        if (graphic == null) return;
        if (graphic.GetComponentInParent<MaLiangMenu>(true)?.FitPaletteHitArea(graphic) == true) return;
        if (graphic.GetComponentInParent<HoverGardenInterface>(true)?.FitCompactControl(graphic) == true) return;
        // Seed packets share densely packed rows. Inflating one Graphic lets it
        // capture a neighboring packet before that packet sees the same press.
        if (graphic.GetComponentInParent<CardUI>(true) != null ||
            graphic.GetComponentInParent<IZECard>(true) != null)
        {
            graphic.raycastPadding = Vector4.zero;
            return;
        }
        if (graphic.canvas == null || !graphic.raycastTarget) return;
        Canvas canvas = graphic.canvas.rootCanvas;
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransform rect = graphic.rectTransform;
        Vector2 center = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
        float pxX = Vector2.Distance(center, RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center + Vector2.right)));
        float pxY = Vector2.Distance(center, RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center + Vector2.up)));
        if (pxX < 0.25f || pxY < 0.25f || rect.rect.width <= 0f || rect.rect.height <= 0f)
        {
            graphic.raycastPadding = Vector4.zero;
            return;
        }

        float minPixels = TouchTargetPixels(Screen.dpi);
        float x = Mathf.Clamp((minPixels / pxX - rect.rect.width) * 0.5f, 0f, rect.rect.width * 0.5f);
        float y = Mathf.Clamp((minPixels / pxY - rect.rect.height) * 0.5f, 0f, rect.rect.height * 0.75f);
        graphic.raycastPadding = new Vector4(-x, -y, -x, -y);
    }
}
