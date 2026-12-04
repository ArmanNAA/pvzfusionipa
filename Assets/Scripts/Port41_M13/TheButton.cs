using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TheButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    public UnityEvent theEvent;
    public UnityEvent theEvent_up;
    public Image image;
    public Sprite highLightSprite;
    public bool grave;
    public RectTransform background;

    [SerializeField] private bool _interactable = true;
    private Sprite originalSprite;
    private bool pressed;
    private int pointer;
    private int releasedFrame = -1;
    private Vector2 startPosition;
    private int routedFrame = -1;

    public bool Interactable { get => _interactable; set => _interactable = value; }
    public Graphic HitGraphic => image != null ? image : GetComponent<Graphic>();
    private bool CanUse => isActiveAndEnabled && Interactable && UIModalInput.CanReceive(this);

    private void Awake()
    {
        if (image == null) image = GetComponent<Image>();
        if (image != null) originalSprite = image.sprite;
    }

    private void OnDisable()
    {
        pressed = false;
        releasedFrame = -1;
        SetHighlight(false);
    }

    public virtual void OnPointerDown(PointerEventData eventData) => TryBeginPointerPress(eventData);

    protected bool TryBeginPointerPress(PointerEventData eventData)
    {
        if (!CanUse || pressed || releasedFrame == Time.frameCount || eventData == null
            || eventData.button != PointerEventData.InputButton.Left) return false;
        pointer = eventData.pointerId;
        startPosition = eventData.position;
        releasedFrame = -1;
        pressed = true;
        SetHighlight(true);
        return true;
    }

    public virtual void OnPointerUp(PointerEventData eventData)
    {
        if (!pressed || eventData == null || pointer != eventData.pointerId
            || eventData.button != PointerEventData.InputButton.Left) return;
        pressed = false;
        releasedFrame = Time.frameCount;
        SetHighlight(false);
        if (RetinaPointerInput.CommitOnPointerUp(eventData, this, startPosition))
            OnPointerClick(eventData);
    }

    public virtual void OnPointerClick(PointerEventData eventData)
    {
        if (releasedFrame != Time.frameCount || eventData == null || pointer != eventData.pointerId
            || !RetinaPointerInput.IsTap(eventData, this, startPosition)) return;
        releasedFrame = -1;
        if (CanUse) Activate();
    }

    public virtual void OnPointerEnter(PointerEventData eventData)
    {
        if (CanUse) SetHighlight(true);
    }

    public virtual void OnPointerExit(PointerEventData eventData)
    {
        SetHighlight(false);
    }

    private void SetHighlight(bool enabled)
    {
        if (image != null && highLightSprite != null)
            image.sprite = enabled ? highLightSprite : originalSprite;
    }

    private void Activate()
    {
        if (routedFrame == Time.frameCount) return;
        routedFrame = Time.frameCount;
        theEvent?.Invoke();
        theEvent_up?.Invoke();
    }

    // Canvas controls are routed through EventSystem, including desktop mouse.
    // A collider-only legacy button can still be clicked without a raycastable Graphic.
    private bool UsesCanvasPointer => HitGraphic != null && HitGraphic.raycastTarget && HitGraphic.canvas != null;
    private void OnMouseEnter() { if (!UsesCanvasPointer && CanUse) SetHighlight(true); }
    private void OnMouseExit() { if (!UsesCanvasPointer) SetHighlight(false); }
    private void OnMouseUpAsButton() { if (!UsesCanvasPointer && CanUse) Activate(); }
}
