using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    public UnityEvent clickEvent;
    public UnityEvent<UIButton> onSelect;
    public Sprite highLightSprite;
    public Image image;
    public ButtonSoundType buttonSoundType;
    public RectTransform rectTransform;
    public bool useLight;
    public GameObject selectedLight;
    protected Vector3 originPosition;

    [SerializeField] private bool _interactable = true;
    private Sprite originSprite;
    private bool pressed;
    private int pointer;
    private int releasedFrame = -1;
    private Vector2 startPosition;
    private int activationFrame = -1;

    public bool Interactable { get => _interactable; set => _interactable = value; }
    public Graphic HitGraphic => image != null ? image : GetComponent<Graphic>();
    private bool CanUse => isActiveAndEnabled && Interactable && UIModalInput.CanReceive(this);
    protected bool UsesCanvasPointer => HitGraphic != null && HitGraphic.raycastTarget && HitGraphic.canvas != null;

    public void Confirm() => OnClicked();

    public virtual void OnClicked() => TryActivate();

    protected bool TryActivate()
    {
        if (!CanUse || activationFrame == Time.frameCount) return false;
        activationFrame = Time.frameCount;
        onSelect?.Invoke(this);
        clickEvent?.Invoke();
        return true;
    }

    public void OnDisSelect()
    {
        if (selectedLight != null) selectedLight.SetActive(false);
        SetHighlight(false);
    }

    protected virtual void OnDisable() => CancelPress();

    protected void CancelPress()
    {
        pressed = false;
        releasedFrame = -1;
        OnDisSelect();
    }

    protected virtual void Start()
    {
        if (rectTransform == null) rectTransform = transform as RectTransform;
        if (rectTransform != null) originPosition = rectTransform.anchoredPosition;
        if (image == null) image = GetComponent<Image>();
        if (image != null) originSprite = image.sprite;
    }

    protected virtual void OnMouseDown()
    {
        if (!UsesCanvasPointer && CanUse) SetHighlight(true);
    }

    protected virtual void OnMouseEnter()
    {
        if (!UsesCanvasPointer && CanUse) SetHighlight(true);
    }

    protected virtual void OnMouseExit()
    {
        if (!UsesCanvasPointer) SetHighlight(false);
    }

    protected virtual void OnMouseUp()
    {
        if (!UsesCanvasPointer) SetHighlight(false);
    }

    protected virtual void OnMouseUpAsButton()
    {
        if (!UsesCanvasPointer) OnClicked();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (CanUse) SetHighlight(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetHighlight(false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!CanUse || eventData.button != PointerEventData.InputButton.Left || pressed) return;
        pressed = true;
        pointer = eventData.pointerId;
        startPosition = eventData.position;
        releasedFrame = -1;
        SetHighlight(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!pressed || pointer != eventData.pointerId) return;
        pressed = false;
        releasedFrame = Time.frameCount;
        SetHighlight(false);
        if (RetinaPointerInput.CommitOnPointerUp(eventData, this, startPosition))
            OnPointerClick(eventData);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (releasedFrame != Time.frameCount || pointer != eventData.pointerId
            || !RetinaPointerInput.IsTap(eventData, this, startPosition)) return;
        releasedFrame = -1;
        if (CanUse) OnClicked();
    }

    private void SetHighlight(bool enabled)
    {
        // A HUD may switch to its stock Button before this component's Start
        // captures the normal sprite. Disabling it must keep the authored art.
        if (image != null && highLightSprite != null && (enabled || originSprite != null))
            image.sprite = enabled ? highLightSprite : originSprite;
        if (useLight && selectedLight != null)
            selectedLight.SetActive(enabled);
    }
}
