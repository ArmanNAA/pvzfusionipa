using UnityEngine;
using UnityEngine.EventSystems;

public class DragView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public RectTransform rect;
    private Canvas canvas;
    private Camera cam;
    private Vector2 offset;

    private void Awake()
    {
        if (rect == null)
            rect = transform as RectTransform;
        canvas = transform.GetComponentInParent<Canvas>();
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            cam = canvas.worldCamera;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (rect == null) return;
        var parentRect = rect.parent as RectTransform;
        if (parentRect == null) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, eventData.position, cam, out var localPoint))
            offset = rect.anchoredPosition - localPoint;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (rect == null) return;
        var parentRect = rect.parent as RectTransform;
        if (parentRect == null) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, eventData.position, cam, out var localPoint))
            return;

        Vector2 target = localPoint + offset;
        Rect parentBounds = parentRect.rect;
        if (parentBounds.width > 0f && parentBounds.height > 0f)
        {
            Vector2 size = rect.rect.size;
            Vector2 pivot = rect.pivot;
            float minX = parentBounds.xMin + size.x * pivot.x;
            float maxX = parentBounds.xMax - size.x * (1f - pivot.x);
            float minY = parentBounds.yMin + size.y * pivot.y;
            float maxY = parentBounds.yMax - size.y * (1f - pivot.y);
            if (minX <= maxX) target.x = Mathf.Clamp(target.x, minX, maxX);
            if (minY <= maxY) target.y = Mathf.Clamp(target.y, minY, maxY);
        }
        rect.anchoredPosition = target;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
    }
}
