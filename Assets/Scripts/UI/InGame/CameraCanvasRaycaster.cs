using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Projects screen input onto the camera canvas even while the lawn camera pans.</summary>
public sealed class CameraCanvasRaycaster : GraphicRaycaster
{
    private Canvas screenCanvas;

    public override Camera eventCamera
    {
        get
        {
            screenCanvas ??= GetComponent<Canvas>();
            var root = screenCanvas != null ? screenCanvas.rootCanvas : null;
            return root != null && root.renderMode == RenderMode.ScreenSpaceCamera && root.worldCamera != null
                ? root.worldCamera : base.eventCamera;
        }
    }

    public override void Raycast(PointerEventData eventData, List<RaycastResult> results)
    {
        screenCanvas ??= GetComponent<Canvas>();
        var camera = eventCamera;
        if (!IOSDisplayAdapter.ContainsGameplayPoint(camera != null ? camera : Camera.main, eventData.position)) return;
        var root = screenCanvas != null ? screenCanvas.rootCanvas : null;
        if (root == null || root.renderMode != RenderMode.ScreenSpaceCamera
            || camera == null || camera.targetDisplay != 0 || Display.displays.Length != 1
            || blockingObjects != BlockingObjects.None || !(root.transform is RectTransform rect))
        {
            base.Raycast(eventData, results);
            return;
        }

        Vector2 original = eventData.position;
        Rect viewport = camera.pixelRect;
        if (!viewport.Contains(original)) return;
        Vector2 uv = Rect.PointToNormalized(viewport, original);
        Vector2 local = rect.rect.min + Vector2.Scale(rect.rect.size, uv);
        Vector2 adjusted = camera.WorldToScreenPoint(rect.TransformPoint(local));
        if (!viewport.Contains(adjusted))
        {
            RaycastBeyondProjectedEdge(adjusted, camera, results);
            return;
        }

        // uGUI still owns depth ordering, graphic filters and masks. Use the screen
        // projection of the authored canvas plane for that raycast only.
        eventData.position = adjusted;
        try { base.Raycast(eventData, results); }
        finally { eventData.position = original; }
    }

    private void RaycastBeyondProjectedEdge(Vector2 position, Camera camera, List<RaycastResult> results)
    {
        // During a pan the previous canvas plane can extend past the new camera
        // viewport, even though this contact is inside its physical screen bounds.
        var graphics = GraphicRegistry.GetRaycastableGraphicsForCanvas(screenCanvas);
        var ray = camera.ScreenPointToRay(position);
        var added = new List<RaycastResult>();
        for (int index = 0; index < graphics.Count; index++)
        {
            var graphic = graphics[index];
            if (graphic == null || !graphic.isActiveAndEnabled || !graphic.raycastTarget
                || graphic.depth < 0 || graphic.canvasRenderer.cull) continue;
            if (!CanvasGroupAllowsRaycasts(graphic.transform)) continue;
            var rect = graphic.rectTransform;
            if (!RectTransformUtility.RectangleContainsScreenPoint(rect, position, camera, graphic.raycastPadding)
                || !graphic.Raycast(position, camera)) continue;
            if (!PassesRectMask2D(graphic.transform, position, camera)) continue;
            float forward = Vector3.Dot(rect.forward, ray.direction);
            if (Mathf.Abs(forward) < 0.0001f || (ignoreReversedGraphics && forward < 0f)) continue;
            float distance = Vector3.Dot(rect.forward, rect.position - ray.origin) / forward;
            if (distance < 0f || distance > camera.farClipPlane) continue;
            added.Add(new RaycastResult
            {
                gameObject = graphic.gameObject,
                module = this,
                distance = distance,
                screenPosition = position,
                index = results.Count + added.Count,
                depth = graphic.depth,
                sortingLayer = screenCanvas.sortingLayerID,
                sortingOrder = screenCanvas.sortingOrder,
                worldPosition = ray.GetPoint(distance),
                worldNormal = -rect.forward
            });
        }
        added.Sort((a, b) =>
        {
            int order = b.sortingOrder.CompareTo(a.sortingOrder);
            if (order != 0) return order;
            return b.depth.CompareTo(a.depth);
        });
        results.AddRange(added);
    }

    private static bool CanvasGroupAllowsRaycasts(Transform node)
    {
        bool ignoreParents = false;
        while (node != null && !ignoreParents)
        {
            var groups = node.GetComponents<CanvasGroup>();
            for (int i = 0; i < groups.Length; i++)
            {
                var group = groups[i];
                if (group == null) continue;
                if (!group.blocksRaycasts) return false;
                if (group.ignoreParentGroups) ignoreParents = true;
            }
            node = node.parent;
        }
        return true;
    }

    private static bool PassesRectMask2D(Transform node, Vector2 position, Camera camera)
    {
        for (var cur = node.parent; cur != null; cur = cur.parent)
        {
            if (cur.TryGetComponent<RectMask2D>(out var mask) && mask.enabled && cur is RectTransform clip)
                if (!RectTransformUtility.RectangleContainsScreenPoint(clip, position, camera)) return false;
        }
        return true;
    }
}
