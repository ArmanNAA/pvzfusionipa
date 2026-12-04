using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;

public static class Port41Round22ModeTests
{
    private static readonly List<string> layoutFailures = new List<string>();
    private static int auditedFrames;

    public static bool Running { get; private set; }

    internal static string ScreenshotDirectory => Environment.GetEnvironmentVariable("PORT41_E25_CAPTURE_ROOT")
        ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../Codex_Runs/R22_Screenshots"));

    public static void Run()
    {
        string ingredients = Path.Combine(Application.streamingAssetsPath, "MaLiang");
        Require(File.Exists(Path.Combine(ingredients, "ViT_B32_Visual.mlmodelc", "model.mil"))
            && File.Exists(Path.Combine(ingredients, "maliang_clip_index.bytes")),
            "E25 player StreamingAssets contains the compiled CoreML program and retrieval index.");
        Port41Round22BBoardTests.Run();
        Port41Round22CoreMLTests.Run();
        Debug.Log("[E25 PASS] StreamingAssets, CoreML native inference, rejections and memory lifecycle.");
    }

    public static IEnumerator RunLive()
    {
        Running = true;
        layoutFailures.Clear();
        auditedFrames = 0;
        try
        {
            // The initial title plays its authored entrance before its controls settle.
            var entrance = Port41Round23FullParityTests.WaitFor(
                () => Port41Round29MenuTests.TitleIsIdle(Object.FindObjectOfType<MainMenu>()),
                "the classic title completes its entrance before the layout and raycast audit");
            while (entrance.MoveNext()) yield return entrance.Current;
            var realScene = Port41Round20RealTouchTests.RunLetterbox();
            try
            {
                while (realScene.MoveNext()) yield return realScene.Current;
            }
            finally { (realScene as IDisposable)?.Dispose(); }
            Require(auditedFrames >= 20, $"E25 audited authored controls across the full scene sweep ({auditedFrames} frames).");
            Require(layoutFailures.Count == 0, "E25 UI audit found layout or raycast defects:\n"
                + string.Join("\n", layoutFailures.Distinct()));
            Debug.Log($"[E25 SWEEP PASS] {auditedFrames} actual scene captures checked for control bounds, raycasts and black-bar routing.");
        }
        finally { Running = false; }
    }

    internal static IEnumerator Sweep(Camera camera, RenderTexture target, Texture2D pixels)
    {
        void Capture(string name) => Port41Round21VisionLetterboxTests.Capture(camera, target, pixels,
            name.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? name : name + ".png");

        yield return Port41Round4PlayRunner.RunSuites(22,
            ("Full mode operations", Flatten(Port41Round22OperationalTests.RunLive(camera, Capture))),
            ("Arcade and status lifecycle", Flatten(Port41Round22ArcadeTests.RunLive(camera, Capture))));
        UIMgr.EnterMainMenu();
        yield return null;
        yield return null;
        Require(GameAPP.board == null && GameAPP.canvas.GetComponentInChildren<MainMenu>() != null,
            "E25 all mode teardown returns to a playable title screen.");
    }

    internal static IEnumerator Flatten(IEnumerator initial)
    {
        var chain = new Stack<IEnumerator>();
        chain.Push(initial);
        try
        {
            while (chain.Count > 0)
            {
                var step = chain.Peek();
                if (!step.MoveNext())
                {
                    (chain.Pop() as IDisposable)?.Dispose();
                    continue;
                }
                if (step.Current is IEnumerator inner) chain.Push(inner);
                else yield return step.Current;
            }
        }
        finally
        {
            while (chain.Count > 0) (chain.Pop() as IDisposable)?.Dispose();
        }
    }

    internal static void ValidateFrame(Camera camera, string name, string suite = "E26")
    {
        int count = auditedFrames;
        int previous = layoutFailures.Count;
        try
        {
            AuditFrame(camera, name, suite);
            Require(layoutFailures.Count == previous, string.Join("\n", layoutFailures.Skip(previous)));
        }
        finally
        {
            layoutFailures.RemoveRange(previous, layoutFailures.Count - previous);
            auditedFrames = count;
        }
    }

    internal static void AuditFrame(Camera camera, string name, string suite = "E25")
    {
        Canvas.ForceUpdateCanvases();
        var frame = camera.pixelRect;
        Require(Mathf.Abs(frame.width / frame.height - 16f / 9f) < .001f,
            $"E25 {name} retains the true 16:9 projection.");
        var events = EventSystem.current;
        Require(events != null, "E25 level0 EventSystem remains live for all mode controls.");
        var candidates = new HashSet<Graphic>();
        foreach (var control in Object.FindObjectsOfType<Selectable>())
            if (control.IsActive() && control.IsInteractable()) candidates.Add(control.targetGraphic);
        foreach (var control in Object.FindObjectsOfType<UIButton>())
            if (control.isActiveAndEnabled && control.Interactable) candidates.Add(control.HitGraphic);
        foreach (var control in Object.FindObjectsOfType<TheButton>())
            if (control.isActiveAndEnabled && control.Interactable) candidates.Add(control.HitGraphic);
        foreach (var card in Object.FindObjectsOfType<CardUI>())
            if (card.isActiveAndEnabled) candidates.Add(card.GetComponent<Graphic>());
        foreach (var card in Object.FindObjectsOfType<IZECard>())
            if (card.isActiveAndEnabled) candidates.Add(card.GetComponent<Graphic>());
        foreach (var card in Object.FindObjectsOfType<TheCard>())
            if (card.isActiveAndEnabled) candidates.Add(card.GetComponent<Graphic>());
        foreach (var stick in Object.FindObjectsOfType<GameLevel.RogueShooting.RogueShootingPointer>())
            if (stick.isActiveAndEnabled && stick.TryGetComponent<Graphic>(out var sg) && sg.color.a > 0.01f)
                candidates.Add(sg);

        int failureStart = layoutFailures.Count;
        var pointer = new PointerEventData(events) { pointerId = 1625, button = PointerEventData.InputButton.Left };
        var hits = new List<RaycastResult>();
        int visible = 0, reached = 0, outside = 0, blocked = 0;
        foreach (var graphic in candidates)
        {
            if (graphic == null || !graphic.isActiveAndEnabled || !graphic.raycastTarget || graphic.canvas == null
                || graphic.canvasRenderer.cull || !UIModalInput.CanReceive(graphic)) continue;
            var canvas = graphic.canvas.rootCanvas;
            if (canvas.renderMode == RenderMode.WorldSpace || !(canvas.transform is RectTransform plane)) continue;
            var item = graphic.rectTransform;
            Rect bounds = ScreenBounds(item, plane, frame);
            if (bounds.width < 2 || bounds.height < 2) continue;
            for (var parent = item.parent; parent != null; parent = parent.parent)
            {
                if (!(parent is RectTransform maskRect)) continue;
                if (parent.TryGetComponent<RectMask2D>(out var mask) && mask.isActiveAndEnabled
                    || parent.TryGetComponent<Mask>(out var stencil) && stencil.isActiveAndEnabled)
                    bounds = Intersect(bounds, ScreenBounds(maskRect, plane, frame));
            }
            if (bounds.width < 2 || bounds.height < 2) continue;

            visible++;
            string path = HierarchyPath(item);
            if (bounds.xMin < frame.xMin - 2 || bounds.xMax > frame.xMax + 2
                || bounds.yMin < frame.yMin - 2 || bounds.yMax > frame.yMax + 2)
            {
                outside++;
                layoutFailures.Add($"{name} outside {path}: {bounds}");
            }

            var owner = PointerOwner(graphic.gameObject);
            GameObject hit = null;
            bool reachable = false;
            foreach (var uv in new[] { new Vector2(.5f, .5f), new Vector2(.25f, .5f), new Vector2(.75f, .5f),
                new Vector2(.5f, .25f), new Vector2(.5f, .75f) })
            {
                pointer.position = Rect.NormalizedToPoint(bounds, uv);
                events.RaycastAll(pointer, hits);
                hit = hits.FirstOrDefault(result => result.module is GraphicRaycaster).gameObject;
                if (hit == null) continue;
                if (hit == graphic.gameObject || hit.transform.IsChildOf(graphic.transform)
                    || owner != null && owner == PointerOwner(hit))
                {
                    reachable = true;
                    break;
                }
            }
            if (reachable) reached++;
            else
            {
                blocked++;
                layoutFailures.Add($"{name} blocked {path} by {(hit != null ? HierarchyPath(hit.transform) : "no graphic hit")}");
            }
        }

        foreach (var point in new[] { new Vector2(frame.center.x, frame.yMin - 4), new Vector2(frame.center.x, frame.yMax + 4) })
            Require(!IOSDisplayAdapter.ContainsGameplayPoint(camera, point) && !TouchSkillRouter.IsPointerOverUI(1625, point, out _),
                $"E25 {name} rejects input from the black bars.");
        Require(visible > 0 && reached > 0, $"E25 {name} has real reachable UI controls ({reached}/{visible}).");
        auditedFrames++;
        Debug.Log($"[{suite} UI AUDIT] {name} visible={visible} reachable={reached} outside={outside} blocked={blocked}");
        if (layoutFailures.Count > failureStart)
            Debug.LogWarning(string.Join("\n", layoutFailures.Skip(failureStart)));
    }

    private static Rect ScreenBounds(RectTransform rect, RectTransform plane, Rect frame)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector2 low = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 high = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        foreach (var corner in corners)
        {
            Vector2 local = plane.InverseTransformPoint(corner);
            Vector2 uv = new Vector2((local.x - plane.rect.xMin) / plane.rect.width, (local.y - plane.rect.yMin) / plane.rect.height);
            var point = frame.min + Vector2.Scale(uv, frame.size);
            low = Vector2.Min(low, point);
            high = Vector2.Max(high, point);
        }
        return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
    }

    private static Rect Intersect(Rect a, Rect b) =>
        Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin), Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));

    private static string HierarchyPath(Transform target)
    {
        string path = target.name;
        for (var node = target.parent; node != null && node.parent != null; node = node.parent)
            path = node.name + "/" + path;
        return path;
    }

    private static GameObject PointerOwner(GameObject item) =>
        ExecuteEvents.GetEventHandler<IPointerClickHandler>(item) ?? ExecuteEvents.GetEventHandler<IPointerDownHandler>(item);
}
