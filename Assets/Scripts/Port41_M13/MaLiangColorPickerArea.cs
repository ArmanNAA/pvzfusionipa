using UnityEngine;
using UnityEngine.EventSystems;

public class MaLiangColorPickerArea : MonoBehaviour, IPointerDownHandler, IDragHandler,
    IPointerUpHandler, IInitializePotentialDragHandler
{
    public MaLiangColorPicker picker;
    public bool hue;

    private const int NoPointer = int.MinValue;
    private RectTransform rect;
    private int pointer = NoPointer;

    private void Awake()
    {
        rect = transform as RectTransform;
        if (picker == null) picker = GetComponentInParent<MaLiangColorPicker>();
    }

    private void OnDisable() => pointer = NoPointer;
    private void OnApplicationFocus(bool focused) { if (!focused) pointer = NoPointer; }
    private void OnApplicationPause(bool paused) { if (paused) pointer = NoPointer; }

    public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;

    public virtual void OnPointerDown(PointerEventData data)
    {
        if (pointer != NoPointer || data.button != PointerEventData.InputButton.Left ||
            picker == null || !picker.Interactable)
            return;
        pointer = data.pointerId;
        Apply(data);
    }

    public virtual void OnDrag(PointerEventData data)
    {
        if (pointer == data.pointerId) Apply(data);
    }

    public virtual void OnPointerUp(PointerEventData data)
    {
        if (pointer != data.pointerId) return;
        Apply(data);
        pointer = NoPointer;
    }

    private void Apply(PointerEventData data)
    {
        if (picker == null || !picker.Interactable)
        {
            pointer = NoPointer;
            return;
        }
        if (rect == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rect, data.position, data.pressEventCamera, out Vector2 local)) return;
        var bounds = rect.rect;
        if (bounds.width > 0f && bounds.height > 0f)
            picker.Pick(Rect.PointToNormalized(bounds, local), hue);
    }
}
