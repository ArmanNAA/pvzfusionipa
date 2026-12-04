using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ModeInventoryTile : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IPointerExitHandler, IPointerClickHandler
{
    public const float HoldSeconds = .35f;
    private const float DragDistance = 12f;
    private ModeInventoryPanel panel;
    private TextMeshProUGUI text;
    private Image background;
    private Image portrait;
    private PointerEventData pointer;
    private Vector2 origin;
    private float pressedAt;
    private bool released;
    public ModeInventoryPanel.Entry Entry { get; private set; }
    public string Caption => text.text;

    internal void Initialize(ModeInventoryPanel owner, TextMeshProUGUI label, Image image, Image preview)
    {
        panel = owner;
        text = label;
        background = image;
        portrait = preview;
    }

    internal void Bind(ModeInventoryPanel.Entry entry, bool selected)
    {
        if (Entry != entry)
        {
            pointer = null;
            released = false;
            Entry = entry;
            text.text = entry.Title;
            portrait.sprite = entry.Portrait?.Invoke();
            portrait.enabled = portrait.sprite != null;
            text.rectTransform.anchorMin = new Vector2(portrait.enabled ? .29f : 0f, 0f);
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        }
        SetSelected(selected);
    }

    internal void SetSelected(bool selected) =>
        background.color = selected ? new Color32(188, 218, 146, 255) : new Color32(248, 233, 199, 255);

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!UIModalInput.CanReceive(this) || eventData.button != PointerEventData.InputButton.Left
            || (pointer != null && !released)) return;
        pointer = eventData;
        origin = eventData.position;
        pressedAt = Time.unscaledTime;
        released = false;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (pointer != eventData) return;
        released = UIModalInput.CanReceive(this) && !Dragged();
        if (!released) pointer = null;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (pointer != eventData) return;
        pointer = null;
        released = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (pointer != eventData || !released || eventData.button != PointerEventData.InputButton.Left) return;
        pointer = null;
        released = false;
        panel.SelectEntry(this, false);
    }

    private bool Dragged() => pointer.dragging || (pointer.position - origin).sqrMagnitude > DragDistance * DragDistance;

    private void Update()
    {
        if (pointer == null || released) return;
        if (!UIModalInput.CanReceive(this) || Dragged())
        {
            pointer = null;
            return;
        }
        if (Time.unscaledTime - pressedAt < HoldSeconds) return;
        pointer = null;
        panel.SelectEntry(this, true);
    }

    private void OnDisable()
    {
        pointer = null;
        released = false;
    }
}
