using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ZenGarden;

public enum GardenTouchTool
{
    Water, Fertilizer, BugSpray, Phonograph, Shovel, FishRod, Inventory, Zen
}

/// <summary>Captures a single EventSystem pointer from an authored garden control.</summary>
[DisallowMultipleComponent]
public sealed class GardenToolTouch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler, ICancelHandler
{
    private GardenTouchSession session;
    private GardenTouchTool tool;
    private HoverGardenDragItem hoverItem;
    private GardenTool zenTool;
    private int? pointer;

    public static void Bind(GameObject control, GardenTouchSession owner, GardenTouchTool action, HoverGardenDragItem item = null, GardenTool nativeTool = null)
    {
        if (control == null) return;
        var slot = control.GetComponent<GardenToolTouch>();
        if (slot == null)
        {
            slot = control.AddComponent<GardenToolTouch>();
        }
        if (slot.session != owner || slot.tool != action || slot.hoverItem != item || slot.zenTool != nativeTool)
            slot.Cancel();
        slot.session = owner;
        slot.tool = action;
        slot.hoverItem = item;
        slot.zenTool = nativeTool;
        var hit = control.GetComponent<Graphic>();
        if (hit == null && control.TryGetComponent<RectTransform>(out _))
        {
            var image = control.AddComponent<Image>();
            image.color = Color.clear;
            hit = image;
        }
        if (hit != null)
        {
            hit.raycastTarget = true;
            UISafeAreaAdapter.EnsureTouchTarget(hit);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (session == null || eventData.button != PointerEventData.InputButton.Left) return;
        if (pointer.HasValue && session.IsDraggingTool) return;
        pointer = null;
        if (session.BeginTool(tool, eventData.pointerId, eventData.position, hoverItem, zenTool)) pointer = eventData.pointerId;
    }

    public void OnBeginDrag(PointerEventData eventData) => OnDrag(eventData);
    public void OnDrag(PointerEventData eventData)
    {
        if (pointer == eventData.pointerId && session != null) session.MoveTool(eventData.pointerId, eventData.position);
    }

    public void OnPointerUp(PointerEventData eventData) => Finish(eventData);
    public void OnEndDrag(PointerEventData eventData) => Finish(eventData);
    public void OnCancel(BaseEventData eventData) => Cancel();

    private void Finish(PointerEventData eventData)
    {
        if (pointer != eventData.pointerId) return;
        pointer = null;
        if (session != null) session.EndTool(eventData.pointerId, eventData.position);
    }

    private void Cancel()
    {
        int? captured = pointer;
        pointer = null;
        if (captured.HasValue && session != null) session.CancelTool(captured.Value);
    }

    private void OnDisable() => Cancel();

    private void OnApplicationPause(bool paused)
    {
        if (paused) Cancel();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) Cancel();
    }
}
