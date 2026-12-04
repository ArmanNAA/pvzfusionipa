using UnityEngine;

[DisallowMultipleComponent]
public class GardenCamera : MonoBehaviour
{
    public const float MinZoom = 0.55f;
    public const float MaxZoom = 1.8f;

    [Header("引用")]
    public Camera theCamrea;
    public Transform follow;
    [Header("参数")]
    public float moveSpeed;

    private Bounds worldBounds;
    private Rect visibleViewport = new Rect(0f, 0f, 1f, 1f);
    private Vector2 targetCenter;
    private float referenceSize;
    private float zoom = 1f;
    private int? firstFinger;
    private int? secondFinger;
    private Vector2 firstPosition;
    private Vector2 secondPosition;
    private bool pinchSequence;
    private int suppressTapThroughFrame = -1;

    public bool IsConfigured { get; private set; }
    public int FingerCount => (firstFinger.HasValue ? 1 : 0) + (secondFinger.HasValue ? 1 : 0);
    public bool SuppressesPlantTap => pinchSequence || Time.frameCount <= suppressTapThroughFrame;
    public Bounds WorldBounds => worldBounds;
    public Vector2 TargetCenter => targetCenter;
    public float TargetZoom => zoom;
    public float TargetSize => referenceSize / zoom;

    private void Awake()
    {
        if (theCamrea == null) theCamrea = GetComponent<Camera>();
        if (moveSpeed <= 0f) moveSpeed = 8f;
    }

    public void Configure(Camera camera, Bounds bounds, float fittedSize)
    {
        theCamrea = camera;
        worldBounds = bounds;
        visibleViewport = new Rect(0f, 0f, 1f, 1f);
        referenceSize = Mathf.Max(0.1f, fittedSize);
        zoom = 1f;
        CancelPointers();
        if (camera == null) return;
        camera.orthographic = true;
        IsConfigured = true;
        targetCenter = ClampCenter(bounds.center, referenceSize);
        ApplyTarget();
    }

    internal void Focus(Vector2 worldPosition)
    {
        if (!IsConfigured || theCamrea == null) return;
        targetCenter = ClampCenter(worldPosition, TargetSize);
        ApplyTarget();
    }

    public bool BeginPointer(int fingerId, Vector2 position)
    {
        if (!IsConfigured || firstFinger == fingerId || secondFinger == fingerId) return false;
        if (!firstFinger.HasValue)
        {
            firstFinger = fingerId;
            firstPosition = position;
            return true;
        }
        if (secondFinger.HasValue) return false;
        secondFinger = fingerId;
        secondPosition = position;
        pinchSequence = true;
        return true;
    }

    public bool HasPointer(int fingerId) => firstFinger == fingerId || secondFinger == fingerId;

    public void MovePointer(int fingerId, Vector2 position)
    {
        if (!HasPointer(fingerId) || theCamrea == null) return;
        var previousFirst = firstPosition;
        var previousSecond = secondPosition;
        if (firstFinger == fingerId) firstPosition = position;
        else secondPosition = position;

        float height = Mathf.Max(1f, theCamrea.pixelRect.height);
        if (!secondFinger.HasValue)
        {
            targetCenter = ClampCenter(targetCenter - (firstPosition - previousFirst) * (2f * TargetSize / height), TargetSize);
            return;
        }

        float previousDistance = Vector2.Distance(previousFirst, previousSecond);
        float currentDistance = Vector2.Distance(firstPosition, secondPosition);
        float scale = previousDistance > 8f && currentDistance > 8f ? currentDistance / previousDistance : 1f;
        MoveZoom(zoom * scale, (previousFirst + previousSecond) * 0.5f, (firstPosition + secondPosition) * 0.5f);
    }

    public void ZoomAt(float factor, Vector2 screenPosition)
    {
        if (IsConfigured) MoveZoom(zoom * factor, screenPosition, screenPosition);
    }

    private void MoveZoom(float nextZoom, Vector2 previousPivot, Vector2 nextPivot)
    {
        Rect viewport = theCamrea.pixelRect;
        float height = Mathf.Max(1f, viewport.height);
        Vector2 pivotInWorld = targetCenter + (previousPivot - viewport.center) * (2f * TargetSize / height);
        zoom = Mathf.Clamp(nextZoom, MinZoom, MaxZoom);
        targetCenter = ClampCenter(pivotInWorld - (nextPivot - viewport.center) * (2f * TargetSize / height), TargetSize);
    }

    public void EndPointer(int fingerId)
    {
        if (firstFinger == fingerId)
        {
            firstFinger = secondFinger;
            firstPosition = secondPosition;
            secondFinger = null;
        }
        else if (secondFinger == fingerId) secondFinger = null;
        if (pinchSequence && FingerCount == 0)
        {
            pinchSequence = false;
            suppressTapThroughFrame = Time.frameCount;
        }
    }

    public void CancelPointers()
    {
        if (pinchSequence) suppressTapThroughFrame = Time.frameCount;
        pinchSequence = false;
        firstFinger = secondFinger = null;
    }

    // The hover HUD has a smaller play window than the camera output. Keep
    // the camera rect intact so ScreenSpaceCamera HUDs still use the whole display.
    internal void FitViewport(Rect pixels)
    {
        if (!IsConfigured || theCamrea == null) return;
        Rect output = theCamrea.pixelRect;
        if (output.width <= 0f || output.height <= 0f) return;
        Vector2 min = Rect.PointToNormalized(output, pixels.min);
        Vector2 max = Rect.PointToNormalized(output, pixels.max);
        Rect next = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        if (next.width <= 0f || next.height <= 0f || next == visibleViewport) return;

        Vector2 focus = targetCenter + ViewportOffset(TargetSize);
        CancelPointers();
        visibleViewport = next;
        float aspect = Mathf.Max(0.1f, theCamrea.aspect);
        referenceSize = Mathf.Max(worldBounds.extents.y / next.height,
            worldBounds.extents.x / (aspect * next.width));
        targetCenter = ClampCenter(focus - ViewportOffset(TargetSize), TargetSize);
        ApplyTarget();
    }

    private Vector2 ViewportOffset(float size)
    {
        float aspect = Mathf.Max(0.1f, theCamrea == null ? 1f : theCamrea.aspect);
        return Vector2.Scale(visibleViewport.center - Vector2.one * 0.5f, new Vector2(2f * size * aspect, 2f * size));
    }

    public Vector2 ClampCenter(Vector2 center, float size)
    {
        float halfWidth = size * Mathf.Max(0.1f, theCamrea == null ? 1f : theCamrea.aspect) * visibleViewport.width;
        Vector2 offset = ViewportOffset(size);
        Vector2 focus = center + offset;
        return new Vector2(
            ClampAxis(focus.x, worldBounds.min.x, worldBounds.max.x, halfWidth),
            ClampAxis(focus.y, worldBounds.min.y, worldBounds.max.y, size * visibleViewport.height)) - offset;
    }

    private static float ClampAxis(float value, float low, float high, float halfExtent) =>
        high - low > halfExtent * 2f ? Mathf.Clamp(value, low + halfExtent, high - halfExtent) : (low + high) * 0.5f;

    private void ApplyTarget()
    {
        theCamrea.orthographicSize = TargetSize;
        var position = theCamrea.transform.position;
        theCamrea.transform.position = new Vector3(targetCenter.x, targetCenter.y, position.z);
    }

    private void LateUpdate()
    {
        if (theCamrea == null) return;
        float step = 1f - Mathf.Exp(-Mathf.Max(0.1f, moveSpeed) * Time.unscaledDeltaTime);
        var position = theCamrea.transform.position;
        if (!IsConfigured)
        {
            if (follow != null)
                theCamrea.transform.position = Vector3.Lerp(position, new Vector3(follow.position.x, follow.position.y, position.z), step);
            return;
        }
        float size = Mathf.Lerp(theCamrea.orthographicSize, TargetSize, step);
        theCamrea.orthographicSize = size;
        targetCenter = ClampCenter(targetCenter, TargetSize);
        Vector2 next = ClampCenter(Vector2.Lerp(position, targetCenter, step), size);
        theCamrea.transform.position = new Vector3(next.x, next.y, position.z);
    }

    private void OnDisable() => CancelPointers();
}
