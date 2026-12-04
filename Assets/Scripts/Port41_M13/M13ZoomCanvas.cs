using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>A reusable centered viewport with focal zoom and bounded elastic panning.</summary>
[DisallowMultipleComponent]
public sealed class M13ZoomCanvas : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    public const float MinZoom = 0.5f;
    public const float MaxZoom = 2f;
    public float Zoom { get; private set; } = 1f;
    public Vector2 Pan { get; private set; }
    public bool CanSelect => !dragging && !pinching && Time.frameCount > suppressedClickFrame;

    private RectTransform viewport;
    private RectTransform content;
    private Canvas canvas;
    private int pointerId;
    private bool dragging;
    private bool pinching;
    private bool waitForRelease;
    private Vector2 previousDrag;
    private float previousPinchDistance;
    private Vector2 previousPinchMidpoint;
    private int suppressedClickFrame = -1;

    public void Configure(RectTransform viewContent, float initialZoom = 1f)
    {
        viewport = (RectTransform)transform;
        content = viewContent;
        canvas = GetComponentInParent<Canvas>();
        SetView(Vector2.zero, initialZoom);
    }

    public Vector2 PanLimits
    {
        get
        {
            if (content == null || viewport == null) return Vector2.zero;
            Vector2 delta = (content.rect.size * Zoom - viewport.rect.size) * 0.5f;
            return Vector2.Max(delta, Vector2.zero);
        }
    }

    public void SetView(Vector2 pan, float zoom)
    {
        Zoom = Mathf.Clamp(zoom, MinZoom, MaxZoom);
        Pan = Clamp(pan);
        Apply();
    }

    public void PanBy(Vector2 delta) => SetView(Pan + delta, Zoom);

    public void ZoomAt(float newZoom, Vector2 viewportPoint)
    {
        float next = Mathf.Clamp(newZoom, MinZoom, MaxZoom);
        Vector2 pan = viewportPoint + (Pan - viewportPoint) * (next / Zoom);
        SetView(pan, next);
    }

    public void OnBeginDrag(PointerEventData data)
    {
        if (pinching || waitForRelease || data.button != PointerEventData.InputButton.Left
            || !TryPoint(data.position, data.pressEventCamera, out previousDrag)) return;
        dragging = true;
        pointerId = data.pointerId;
        suppressedClickFrame = Time.frameCount;
    }

    public void OnDrag(PointerEventData data)
    {
        if (!dragging || pinching || pointerId != data.pointerId
            || !TryPoint(data.position, data.pressEventCamera, out var current)) return;
        Vector2 requested = Pan + current - previousDrag;
        Vector2 floor = Clamp(requested);
        Vector2 overshoot = (requested - floor) * 0.28f;
        Pan = floor + Vector2.ClampMagnitude(overshoot, 48f);
        previousDrag = current;
        suppressedClickFrame = Time.frameCount;
        Apply();
    }

    public void OnEndDrag(PointerEventData data)
    {
        if (!dragging || pointerId != data.pointerId) return;
        dragging = false;
        suppressedClickFrame = Time.frameCount;
    }

    public void OnScroll(PointerEventData data)
    {
        if (pinching || !TryPoint(data.position, data.enterEventCamera, out var point)) return;
        ZoomAt(Zoom * Mathf.Pow(1.12f, data.scrollDelta.y), point);
        suppressedClickFrame = Time.frameCount;
    }

    private void Update()
    {
        if (viewport == null || content == null) return;
        if (Application.isMobilePlatform) ReadPinch();
        if (!dragging && !pinching)
        {
            Pan = Vector2.Lerp(Pan, Clamp(Pan), 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            if ((Pan - Clamp(Pan)).sqrMagnitude < 0.01f) Pan = Clamp(Pan);
            Apply();
        }
    }

    private void ReadPinch()
    {
        int count = Input.touchCount;
        if (count != 2)
        {
            if (pinching)
            {
                pinching = false;
                waitForRelease = true;
                suppressedClickFrame = Time.frameCount;
            }
            if (count == 0) waitForRelease = false;
            return;
        }

        var a = Input.GetTouch(0);
        var b = Input.GetTouch(1);
        if (a.phase == TouchPhase.Ended || a.phase == TouchPhase.Canceled
            || b.phase == TouchPhase.Ended || b.phase == TouchPhase.Canceled)
        {
            pinching = dragging = false;
            waitForRelease = true;
            suppressedClickFrame = Time.frameCount;
            return;
        }
        if (waitForRelease) return;
        Camera camera = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.rootCanvas.worldCamera : null;
        if (!pinching && (!RectTransformUtility.RectangleContainsScreenPoint(viewport, a.position, camera)
            || !RectTransformUtility.RectangleContainsScreenPoint(viewport, b.position, camera))) return;
        if (!TryPoint((a.position + b.position) * 0.5f, camera, out var midpoint)) return;
        float distance = Vector2.Distance(a.position, b.position);
        if (distance < 1f) return;
        if (pinching)
        {
            ZoomAt(Zoom * (distance / previousPinchDistance), previousPinchMidpoint);
            PanBy(midpoint - previousPinchMidpoint);
        }
        pinching = true;
        dragging = false;
        previousPinchDistance = distance;
        previousPinchMidpoint = midpoint;
        suppressedClickFrame = Time.frameCount;
    }

    private void OnDisable()
    {
        dragging = pinching = waitForRelease = false;
        suppressedClickFrame = Time.frameCount;
    }

    private Vector2 Clamp(Vector2 value)
    {
        Vector2 limit = PanLimits;
        return new Vector2(Mathf.Clamp(value.x, -limit.x, limit.x), Mathf.Clamp(value.y, -limit.y, limit.y));
    }

    private bool TryPoint(Vector2 point, Camera camera, out Vector2 result)
    {
        result = default;
        return viewport != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, point, camera, out result);
    }

    private void Apply()
    {
        if (content == null) return;
        content.anchoredPosition = Pan;
        content.localScale = new Vector3(Zoom, Zoom, 1f);
    }
}
