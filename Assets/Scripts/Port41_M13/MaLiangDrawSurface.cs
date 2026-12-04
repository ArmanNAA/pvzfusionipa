using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MaLiangDrawSurface : MonoBehaviour, IPointerDownHandler, IDragHandler,
    IPointerUpHandler, IInitializePotentialDragHandler
{
    public const int pencil = 0;
    public const int eraser = 1;
    public const int line = 2;
    public const int rectangle = 3;
    public const int fill = 4;
    public const int eyedropper = 5;
    public const int ellipse = 6;

    private const int NoPointer = int.MinValue;
    private RectTransform rect;
    private int pointer = NoPointer;
    private Vector2 shapeStart;

    public event Action<Color> OnColorPicked;
    public MaLiangCanvasData Drawing { get; private set; }
    public int Tool { get; private set; }
    private bool IsShape => Tool == line || Tool == rectangle || Tool == ellipse;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        Drawing = new MaLiangCanvasData();
        if (TryGetComponent<RawImage>(out var graphic))
        {
            graphic.texture = Drawing.Texture;
            graphic.raycastTarget = true;
        }
        // Authored drawing surfaces outside a BaseMenu must also own world input.
        if (GetComponentInParent<BaseMenu>() == null && GetComponentInParent<UIModalInput>() == null)
            UIModalInput.Attach(gameObject);
    }

    public void SetTool(int tool)
    {
        EndStroke();
        Tool = Mathf.Clamp(tool, pencil, ellipse);
        if (Drawing != null) Drawing.Eraser = (Tool == eraser);
    }

    public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;

    public virtual void OnPointerDown(PointerEventData data)
    {
        if (pointer != NoPointer || data.button != PointerEventData.InputButton.Left
            || !UIModalInput.CanReceive(this) || Drawing == null
            || !TryPoint(data, true, out Vector2 point))
            return;

        if (Tool == fill)
        {
            Drawing.Fill(point);
            return;
        }
        if (Tool == eyedropper)
        {
            var color = Drawing.Sample(point);
            if (color.a != 0)
            {
                Drawing.Color = color;
                OnColorPicked?.Invoke(color);
            }
            return;
        }

        pointer = data.pointerId;
        if (IsShape)
        {
            shapeStart = point;
            Drawing.BeginShape();
            Drawing.PreviewShape(shapeStart, point, Tool);
        }
        else Drawing.Begin(point);
    }

    public virtual void OnDrag(PointerEventData data)
    {
        if (pointer != data.pointerId || pointer == NoPointer) return;
        if (!UIModalInput.CanReceive(this))
        {
            EndStroke();
            return;
        }
        if (!TryPoint(data, false, out Vector2 point)) return;
        if (IsShape) Drawing.PreviewShape(shapeStart, point, Tool);
        else Drawing.Paint(point);
    }

    public virtual void OnPointerUp(PointerEventData data)
    {
        if (pointer != data.pointerId || pointer == NoPointer) return;
        OnDrag(data);
        EndStroke();
    }

    private bool TryPoint(PointerEventData data, bool requireInside, out Vector2 point)
    {
        point = default;
        if (rect == null || !IOSDisplayAdapter.TryScreenToCanvasLocal(
                rect, data.position, data.pressEventCamera, out var local))
            return false;
        Rect bounds = rect.rect;
        if (bounds.width <= 0f || bounds.height <= 0f || (requireInside && !bounds.Contains(local)))
            return false;
        point = Rect.PointToNormalized(bounds, local) * (MaLiangCanvasData.resolution - 1);
        return true;
    }

    public void EndStroke()
    {
        pointer = NoPointer;
        Drawing?.End();
    }

    private void OnDisable() => EndStroke();
    private void OnApplicationFocus(bool focused) { if (!focused) EndStroke(); }
    private void OnApplicationPause(bool paused) { if (paused) EndStroke(); }
    private void OnDestroy() => Drawing?.Dispose();
}
