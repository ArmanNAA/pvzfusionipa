using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Uses the same physical tap tolerance for uGUI drag startup and game controls.</summary>
public static class RetinaPointerInput
{
    public static int DragThresholdForDpi(float dpi) =>
        Mathf.RoundToInt(Mathf.Clamp((dpi > 0f ? dpi : 264f) * 0.14f, 28f, 48f));

    public static int TapRadius => DragThresholdForDpi(IOSDisplayAdapter.PointerDpi);

    public static void ConfigureEventSystem(EventSystem events, float dpi)
    {
        if (events != null) events.pixelDragThreshold = DragThresholdForDpi(dpi);
    }

    internal static bool IsTap(PointerEventData data, Component control, Vector2 pressPosition)
    {
        if (data == null || control == null || data.button != PointerEventData.InputButton.Left)
            return false;
        var camera = data.pressEventCamera;
        if (camera == null) camera = Camera.main;
        if (!IOSDisplayAdapter.ContainsGameplayPoint(camera, pressPosition)
            || !IOSDisplayAdapter.ContainsGameplayPoint(camera, data.position)) return false;
        int radius = TapRadius;
        if ((data.position - pressPosition).sqrMagnitude >= radius * radius) return false;
        if (!data.dragging) return true;

        var scroll = data.pointerDrag != null
            ? data.pointerDrag.GetComponent<ScrollRect>()
            : control.GetComponentInParent<ScrollRect>();
        return scroll == null || !scroll.isActiveAndEnabled || !control.transform.IsChildOf(scroll.transform);
    }

    // uGUI only sends PointerClick when the release still hits the original handler. A
    // finger can roll just across a tight slot edge without ever starting a scroll.
    internal static bool CommitOnPointerUp(PointerEventData data, Component control, Vector2 pressPosition)
    {
        if (data == null || data.pointerId < 0 || !data.eligibleForClick
            || !IsTap(data, control, pressPosition) || data.pointerPress != control.gameObject) return false;
        var current = data.pointerCurrentRaycast.isValid ? data.pointerCurrentRaycast.gameObject : null;
        return current == null || ExecuteEvents.GetEventHandler<IPointerClickHandler>(current) != control.gameObject;
    }
}
