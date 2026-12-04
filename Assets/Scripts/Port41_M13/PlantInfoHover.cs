using UnityEngine;
using UnityEngine.EventSystems;

public class PlantInfoHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler,
    IPointerUpHandler, IPointerClickHandler
{
    private PlantDataMenu owner;
    private TravelRogueTooltip tooltip;
    private Vector2 pressPosition;
    private int? pressedPointer;
    private int? clickPointer;

    public string Body { get; private set; }
    public string Title { get; private set; }

    public void Configure(PlantDataMenu menu, string title, string body)
    {
        owner = menu;
        Title = title;
        Body = body;
        if (tooltip != null) tooltip.Hide();
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left || pressedPointer.HasValue
            || !UIModalInput.CanReceive(this)) return;
        pressPosition = e.position;
        pressedPointer = e.pointerId;
        clickPointer = null;
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (pressedPointer != e.pointerId) return;
        pressedPointer = null;
        clickPointer = UIModalInput.CanReceive(this) && !EvolutionCardTile.IsScrollGesture(pressPosition, e.position)
            && !e.dragging ? (int?)e.pointerId : null;
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (clickPointer != e.pointerId) return;
        clickPointer = null;
        if (!UIModalInput.CanReceive(this) || string.IsNullOrWhiteSpace(Title)) return;
        if (tooltip == null) tooltip = TravelRogueTooltip.Create(owner != null ? owner.transform : transform);
        if (tooltip != null) tooltip.Show(Title, Body, transform as RectTransform);
    }

    // Retain the old EventSystem hooks; entering and leaving never changes a touch-selected detail.
                    public virtual void OnPointerEnter(PointerEventData pointer)
    {
        if (pointer == null || !UIModalInput.CanReceive(this) || string.IsNullOrWhiteSpace(Title)) return;
        if (Input.touchCount > 0 || pointer.pointerId >= 0) return;
        if (tooltip == null) tooltip = TravelRogueTooltip.Create(owner != null ? owner.transform : transform);
        if (tooltip != null) tooltip.Show(Title, Body, transform as RectTransform);
    }

    private void OnEnable() => UIModalInput.WorldInputBlocked += CancelWhenCovered;

    private void CancelWhenCovered()
    {
        if (UIModalInput.CanReceive(this)) return;
        pressedPointer = clickPointer = null;
        if (tooltip != null) tooltip.Hide();
    }

    private void OnDisable()
    {
        UIModalInput.WorldInputBlocked -= CancelWhenCovered;
        pressedPointer = clickPointer = null;
        if (tooltip == null) return;
        tooltip.Hide();
        if (Application.isPlaying) Destroy(tooltip.gameObject);
        else DestroyImmediate(tooltip.gameObject);
        tooltip = null;
    }

            public virtual void OnPointerExit(PointerEventData pointer)
    {
        if (pointer == null || Input.touchCount > 0 || pointer.pointerId >= 0) return;
        if (tooltip != null) tooltip.Hide();
    }
}
