using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Audits every authored view in logical CanvasScaler units at the device's pixel resolution.</summary>
public static class Port41Round18InventoryTests
{
    private const string ResourceRoot = "Assets/Resources/ui/";
    private const int PrefabTarget = 258;
    private const float PixelTolerance = 2f;

    private readonly struct Viewport
    {
        public readonly string Id;
        public readonly int Width, Height;
        public readonly Rect Safe;
        public Viewport(string suffix, int width, int height, int left, int bottom, int right, int top)
        {
            Id = $"{width}x{height}-{suffix}";
            Width = width;
            Height = height;
            Safe = new Rect(left, bottom, width - left - right, height - bottom - top);
        }
    }

    private static readonly Viewport[] Viewports =
    {
        new Viewport("symmetric", 2048, 1536, 0, 24, 0, 24),
        new Viewport("asymmetric", 2048, 1536, 55, 23, 22, 35),
        new Viewport("symmetric", 2732, 2048, 0, 32, 0, 32),
        new Viewport("asymmetric", 2732, 2048, 74, 31, 46, 38),
    };

    [Serializable]
    private sealed class Inventory
    {
        public int prefabCount;
        public int sceneCount;
        public int sceneCanvasCount;
        public int geometrySamples;
        public int hardIssues;
        public int reviewIssues;
        public int contextualObservations;
        public List<AssetSummary> inventory = new List<AssetSummary>();
        public List<Finding> findings = new List<Finding>();
    }

    [Serializable]
    private sealed class AssetSummary
    {
        public string asset;
        public string role;
        public int nodes;
        public int texts;
        public int controls;
        public int masks;
        public int scrollers;
        public int canvases;
        public int samples;
        public int hardIssues;
        public int reviewIssues;
        public int contextualObservations;
    }

    [Serializable]
    private sealed class Finding
    {
        public string asset, viewport, hierarchy, kind, severity, reason;
        public Rect bounds, expected;
    }

    private readonly struct Control
    {
        public readonly MonoBehaviour Handler;
        public readonly Graphic Target;
        public readonly RectTransform Rect;
        public Control(MonoBehaviour handler, Graphic target, RectTransform rect)
        {
            Handler = handler;
            Target = target;
            Rect = rect;
        }
    }

    public static void Baseline() => ScanAndWrite("layout_before.json", false);

    public static void Run() => ScanAndWrite("layout_after.json", true);

    private static void ScanAndWrite(string output, bool requireHealthy)
    {
        Port41Round2PrefabTests.ProtectFontCachesDuringBatchValidation();
        var report = new Inventory();
        var paths = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/ui" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.StartsWith(ResourceRoot, StringComparison.OrdinalIgnoreCase) &&
                path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.Ordinal).OrderBy(path => path, StringComparer.Ordinal).ToArray();
        report.prefabCount = paths.Length;
        var scene = EditorSceneManager.NewPreviewScene();
        var host = new GameObject("E21 audit canvas", typeof(Canvas));
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(host, scene);
        var viewport = new GameObject("E21 logical viewport", typeof(RectTransform)).GetComponent<RectTransform>();
        viewport.SetParent(host.transform, false);
        try
        {
            foreach (string path in paths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                string key = path.Substring("Assets/Resources/".Length);
                key = key.Substring(0, key.Length - ".prefab".Length);
                var loaded = Resources.Load<GameObject>(key);
                bool fullScreen = IsComposedScreen(path, prefab);
                var summary = NewSummary(report, path, fullScreen ? "composed-ui" : "reusable-component");
                if (prefab == null || loaded != prefab)
                {
                    Add(report, summary, "asset", null, "resource-load", "hard",
                        $"Resources key {key} must resolve the same prefab as AssetDatabase.");
                    continue;
                }
                ScanTree(report, summary, prefab, viewport, fullScreen);
            }

            foreach (string path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal))
            {
                report.sceneCount++;
                var inspected = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
                bool opened = !inspected.IsValid() || !inspected.isLoaded;
                if (opened) inspected = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    foreach (var canvas in inspected.GetRootGameObjects()
                        .SelectMany(root => root.GetComponentsInChildren<Canvas>(true)))
                    {
                        report.sceneCanvasCount++;
                        var summary = NewSummary(report, path + "#" + PathOf(canvas.transform), "scene-canvas");
                        ScanTree(report, summary, canvas.gameObject, viewport, canvas.isRootCanvas);
                    }
                }
                finally
                {
                    if (opened) EditorSceneManager.CloseScene(inspected, true);
                }
            }
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }

        string outRoot = Environment.GetEnvironmentVariable("PORT41_R18_GEOMETRY_DIR");
        if (string.IsNullOrWhiteSpace(outRoot))
            outRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Codex_Runs/R18_Screenshots"));
        Directory.CreateDirectory(outRoot);
        string file = Path.Combine(outRoot, output);
        File.WriteAllText(file, JsonUtility.ToJson(report, true) + "\n");
        Debug.Log($"[E21 INVENTORY {(requireHealthy ? "AUDIT" : "BASELINE")}] {report.prefabCount} prefabs, " +
            $"{report.sceneCanvasCount} scene canvases, {report.geometrySamples} viewport samples, {report.hardIssues} hard, " +
            $"{report.reviewIssues} review and {report.contextualObservations} contextual findings. {file}");
        if (!requireHealthy) return;
        Port41EngineeringTests.Require(report.prefabCount == PrefabTarget, $"E21 expected {PrefabTarget} UI prefabs, found {report.prefabCount}.");
        Port41EngineeringTests.Require(report.sceneCanvasCount > 0 &&
            report.geometrySamples == (report.prefabCount + report.sceneCanvasCount) * Viewports.Length,
            $"E21 each authored tree must be measured at all four iPad viewports. See {file}.");
        Port41EngineeringTests.Require(report.hardIssues == 0,
            "E21 actionable layout findings: " + string.Join(" | ", report.findings.Where(item => item.severity == "hard")
                .Take(8).Select(item => $"{item.asset} {item.viewport} {item.kind} {item.hierarchy}")) + $". See {file}.");
        Debug.Log("[E21 INVENTORY PASS] All 258 authored UI prefabs and scene canvases resolved and met enforced 4:3 invariants.");
    }

    private static AssetSummary NewSummary(Inventory report, string path, string role)
    {
        var entry = new AssetSummary { asset = path, role = role };
        report.inventory.Add(entry);
        return entry;
    }

    private static bool IsComposedScreen(string path, GameObject prefab)
    {
        if (prefab == null) return false;
        string relative = path.Substring(ResourceRoot.Length);
        // The IZ Zombie prefab is a tray card group. Its graphic/IZECard handler
        // lives on a child so its placement is determined by the running HUD.
        if (relative.StartsWith("prefabs/sample/", StringComparison.OrdinalIgnoreCase)
            || relative.Equals("ingamemenu/ize/Zombie.prefab", StringComparison.OrdinalIgnoreCase)
            || prefab.GetComponent<IZECard>() != null
            || prefab.GetComponent<CardUI>() != null) return false;
        return prefab.GetComponent<BaseMenu>() != null || prefab.GetComponent<Canvas>() != null
            || relative.StartsWith("mainmenu/", StringComparison.OrdinalIgnoreCase)
            || relative.StartsWith("pausemenu/", StringComparison.OrdinalIgnoreCase)
            || relative.StartsWith("ingamemenu/", StringComparison.OrdinalIgnoreCase);
    }

    private static void ScanTree(Inventory report, AssetSummary entry, GameObject source, RectTransform parent, bool composed)
    {
        var assetNodes = source.GetComponentsInChildren<Transform>(true);
        entry.nodes = assetNodes.Length;
        entry.canvases = source.GetComponentsInChildren<Canvas>(true).Length;
        entry.scrollers = source.GetComponentsInChildren<ScrollRect>(true).Length;
        entry.masks = source.GetComponentsInChildren<RectMask2D>(true).Length + source.GetComponentsInChildren<Mask>(true).Length;
        var assetLabels = source.GetComponentsInChildren<TMP_Text>(true);
        entry.texts = assetLabels.Length;
        entry.controls = FindControls(source).Count;
        foreach (var node in assetNodes)
        {
            int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject);
            if (missing > 0) Add(report, entry, "asset", node, "missing-script", "hard", $"{missing} unresolved MonoBehaviour slots.");
        }
        foreach (var text in assetLabels)
            if (text.font == null)
                Add(report, entry, "asset", text.transform, "missing-tmp-font", "hard", "The TMP text has no assigned font asset.");

        var instance = Object.Instantiate(source, parent, false);
        try
        {
            instance.name = source.name;
            instance.SetActive(true);
            var scaler = instance.GetComponent<CanvasScaler>();
            Vector2 reference = scaler != null && scaler.referenceResolution.x > 0 && scaler.referenceResolution.y > 0
                ? scaler.referenceResolution : new Vector2(1920, 1080);
            float match = scaler != null ? scaler.matchWidthOrHeight : 0.5f;
            // The test fixture owns the physical device viewport. Native Canvas resolution
            // changes are simulated by sizing its logical child using CanvasScaler math.
            if (scaler != null) scaler.enabled = false;
            var adapter = composed ? UISafeAreaAdapter.Attach(instance) : null;
            foreach (var profile in Viewports)
            {
                float scale = Mathf.Exp(Mathf.Lerp(Mathf.Log(profile.Width / reference.x),
                    Mathf.Log(profile.Height / reference.y), Mathf.Clamp01(match)));
                parent.sizeDelta = new Vector2(profile.Width, profile.Height) / scale;
                Canvas.ForceUpdateCanvases();
                if (adapter != null) adapter.ApplyViewport(profile.Safe, profile.Width, profile.Height);
                if (instance.transform is RectTransform rootRect) LayoutRebuilder.ForceRebuildLayoutImmediate(rootRect);
                Canvas.ForceUpdateCanvases();

                entry.samples++;
                report.geometrySamples++;
                InspectViewport(report, entry, instance, parent, profile, scale, composed);
            }
        }
        finally { Object.DestroyImmediate(instance); }
    }

    private static List<Control> FindControls(GameObject owner)
    {
        var found = new List<Control>();
        var seen = new HashSet<RectTransform>();
        foreach (var behaviour in owner.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (behaviour == null || !(behaviour.transform is RectTransform rect)) continue;
            Graphic target;
            if (behaviour is Selectable selectable) target = selectable.targetGraphic;
            else if (behaviour is UIButton button) target = button.HitGraphic;
            else if (behaviour is TheButton theButton) target = theButton.HitGraphic;
            else if (behaviour is ScrollRect scroll)
            {
                if (scroll.viewport != null) rect = scroll.viewport;
                target = scroll.GetComponent<Graphic>();
            }
            else if (behaviour is IPointerClickHandler || behaviour is IPointerDownHandler ||
                behaviour is IDragHandler || behaviour is IBeginDragHandler ||
                behaviour is CardUI || behaviour is IZECard ||
                behaviour is ShovelMgr || behaviour is GloveMgr)
                target = behaviour.GetComponent<Graphic>();
            else continue;
            if (target != null && !(behaviour is ScrollRect)) rect = target.rectTransform;
            if (seen.Add(rect)) found.Add(new Control(behaviour, target, rect));
        }
        return found;
    }

    private static void InspectViewport(Inventory report, AssetSummary entry, GameObject instance, RectTransform parent,
        Viewport profile, float scale, bool composed)
    {
        Rect safe = profile.Safe;
        var corners = new Vector3[4];
        var visible = new List<(Control control, Rect bounds)>();
        var transforms = instance.GetComponentsInChildren<RectTransform>(true);
        foreach (var rect in transforms)
        {
            var bounds = BoundsOf(rect, parent, scale, corners);
            if (!Finite(bounds.xMin) || !Finite(bounds.yMin) || !Finite(bounds.xMax) || !Finite(bounds.yMax))
            {
                Add(report, entry, profile.Id, rect, "nonfinite-geometry", "hard", "A RectTransform produced non-finite world bounds.", bounds, safe);
                continue;
            }
            var min = rect.anchorMin;
            var max = rect.anchorMax;
            if (min.x > max.x || min.y > max.y)
                Add(report, entry, profile.Id, rect, "reversed-anchors", "review",
                    "The authored anchor order is reversed. Runtime interaction and clipping are measured separately.", bounds, safe);
            if (rect.rect.width < -PixelTolerance || rect.rect.height < -PixelTolerance)
                Add(report, entry, profile.Id, rect, "negative-layout", "review",
                    "The resolved rectangle has a negative axis. Fixed-size and animated fragments may defer size to their owner.", bounds, safe);
        }

        foreach (var c in FindControls(instance))
        {
            var bounds = BoundsOf(c.Rect, parent, scale, corners);
            if (!c.Handler.isActiveAndEnabled || !c.Rect.gameObject.activeInHierarchy ||
                c.Handler is Selectable select && !select.IsInteractable())
                continue;
            float alpha = c.Target != null ? c.Target.canvasRenderer.GetInheritedAlpha() * c.Target.color.a : 1f;
            var clip = ClipOf(c, parent, scale, corners);
            if (clip.HasValue && !Contains(clip.Value, bounds))
            {
                Add(report, entry, profile.Id, c.Handler.transform, "scroll-or-mask-clip", "context",
                    "Clipped content can scroll or reveal within the authored mask.", bounds, clip.Value);
                if (!Intersects(clip.Value, bounds)) continue;
                bounds = Intersection(clip.Value, bounds);
            }
            if (alpha <= 0.005f)
            {
                if (c.Target != null && c.Target.raycastTarget)
                    Add(report, entry, profile.Id, c.Handler.transform, "invisible-input-surface", "context",
                        "Intentional tap surfaces and hidden overlays are verified in their live mode.", bounds, safe);
                continue;
            }
            if (bounds.width <= 0 || bounds.height <= 0)
            {
                Add(report, entry, profile.Id, c.Handler.transform, "control-empty", "review",
                    "The enabled control has no laid-out pixel area in the prefab preview.", bounds, safe);
                continue;
            }
            if (!Contains(safe, bounds))
                Add(report, entry, profile.Id, c.Handler.transform, "control-outside-safe", composed ? "hard" : "context",
                    composed ? "An enabled control has visible bounds outside the iPad safe rectangle."
                    : "Component placement is inherited from its runtime host.", bounds, safe);
            if (c.Target != null && c.Target.raycastTarget && !(c.Handler is ScrollRect))
                visible.Add((c, bounds));
        }
        for (int i = 0; i < visible.Count; i++)
        for (int j = i + 1; j < visible.Count; j++)
        {
            var (a, first) = visible[i];
            var (b, second) = visible[j];
            if (a.Handler.transform.parent != b.Handler.transform.parent || !Intersects(first, second)) continue;
            Rect overlap = Intersection(first, second);
            float smaller = Mathf.Min(first.width * first.height, second.width * second.height);
            if (overlap.width * overlap.height < smaller * .15f) continue;
            Add(report, entry, profile.Id, a.Handler.transform, "overlapping-sibling-controls", "review",
                "Visible raycastable siblings overlap. Inspect rendered layering against " + PathOf(b.Handler.transform) + ".",
                overlap, safe);
        }

        foreach (var text in instance.GetComponentsInChildren<TMP_Text>())
        {
            if (!text.isActiveAndEnabled || text.font == null || string.IsNullOrWhiteSpace(text.text)
                || text.overflowMode != TextOverflowModes.Overflow || text.enableAutoSizing) continue;
            Vector2 size = text.rectTransform.rect.size;
            if (size.x < 1f || size.y < 1f) continue;
            Vector2 preferred = text.GetPreferredValues(text.text, size.x, 0f);
            if ((preferred.y - size.y) * scale > PixelTolerance ||
                (!text.enableWordWrapping && (preferred.x - size.x) * scale > PixelTolerance))
                Add(report, entry, profile.Id, text.transform, "text-overflow", "review",
                    $"Text requests {preferred.x:0.#}×{preferred.y:0.#} logical units in {size.x:0.#}×{size.y:0.#}.",
                    BoundsOf(text.rectTransform, parent, scale, corners), safe);
        }
    }

    private static Rect? ClipOf(Control c, RectTransform parent, float scale, Vector3[] corners)
    {
        Rect? clip = null;
        for (var node = c.Rect.parent; node != null && node != parent; node = node.parent)
        {
            if (!(node is RectTransform rect)) continue;
            if (!(node.TryGetComponent<RectMask2D>(out var rectangular) && rectangular.isActiveAndEnabled) &&
                !(node.TryGetComponent<Mask>(out var mask) && mask.isActiveAndEnabled)) continue;
            Rect bounds = BoundsOf(rect, parent, scale, corners);
            clip = clip.HasValue ? Intersection(clip.Value, bounds) : bounds;
        }
        return clip;
    }

    private static Rect BoundsOf(RectTransform rect, RectTransform parent, float scale, Vector3[] corners)
    {
        rect.GetWorldCorners(corners);
        Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        Vector2 origin = parent.rect.min;
        foreach (var corner in corners)
        {
            Vector2 local = parent.InverseTransformPoint(corner);
            Vector2 pixel = (local - origin) * scale;
            min = Vector2.Min(min, pixel);
            max = Vector2.Max(max, pixel);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    private static bool Contains(Rect outer, Rect inner) => inner.xMin >= outer.xMin - PixelTolerance &&
        inner.yMin >= outer.yMin - PixelTolerance && inner.xMax <= outer.xMax + PixelTolerance &&
        inner.yMax <= outer.yMax + PixelTolerance;
    private static bool Intersects(Rect a, Rect b) => Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > PixelTolerance &&
        Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > PixelTolerance;
    private static Rect Intersection(Rect a, Rect b)
    {
        float x = Mathf.Max(a.xMin, b.xMin);
        float y = Mathf.Max(a.yMin, b.yMin);
        return new Rect(x, y, Mathf.Max(0, Mathf.Min(a.xMax, b.xMax) - x), Mathf.Max(0, Mathf.Min(a.yMax, b.yMax) - y));
    }

    private static string PathOf(Transform node)
    {
        var names = new Stack<string>();
        for (; node != null; node = node.parent) names.Push($"{node.name}[{node.GetSiblingIndex()}]");
        return string.Join("/", names);
    }

    private static void Add(Inventory report, AssetSummary entry, string viewport, Transform element,
        string kind, string severity, string reason, Rect bounds = default, Rect expected = default)
    {
        report.findings.Add(new Finding
        {
            asset = entry.asset, viewport = viewport, hierarchy = PathOf(element), kind = kind,
            severity = severity, reason = reason, bounds = bounds, expected = expected
        });
        switch (severity)
        {
            case "hard": report.hardIssues++; entry.hardIssues++; break;
            case "review": report.reviewIssues++; entry.reviewIssues++; break;
            default: report.contextualObservations++; entry.contextualObservations++; break;
        }
    }
}
