using UnityEngine;
using UnityEngine.EventSystems;

public enum M16SwipeDirection { Up, Down, Left, Right }

/// <summary>Translates one touch into a cell press or a single four-direction swipe.</summary>
[DisallowMultipleComponent]
public sealed class M16GridGestureSurface : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, ICancelHandler
{
    public const float HoldTime = 0.35f;

    private M16GridGestureSession session;
    private int? pointer;
    private Vector2 origin;
    private int column;
    private int row;
    private float downAt;
    private float maxTravel;
    private bool nativeTouch;
    private bool rightButton;

    public bool HasPointer => pointer.HasValue;
    public static float SwipeThreshold => Mathf.Clamp(0.045f * Mathf.Min(Screen.width, Screen.height), 26f, 108f);

    internal void Bind(M16GridGestureSession owner) => session = owner;

    public static bool TryClassifySwipe(Vector2 delta, float threshold, out M16SwipeDirection direction)
    {
        float x = Mathf.Abs(delta.x);
        float y = Mathf.Abs(delta.y);
        direction = x > y ? (delta.x > 0 ? M16SwipeDirection.Right : M16SwipeDirection.Left)
            : (delta.y > 0 ? M16SwipeDirection.Up : M16SwipeDirection.Down);
        return Mathf.Max(x, y) >= Mathf.Max(1f, threshold);
    }

    internal static Vector2Int CellOffset(M16SwipeDirection direction) => direction switch
    {
        M16SwipeDirection.Left => Vector2Int.left,
        M16SwipeDirection.Right => Vector2Int.right,
        M16SwipeDirection.Up => Vector2Int.down,
        _ => Vector2Int.up
    };

    public void OnPointerDown(PointerEventData data)
    {
        if (pointer.HasValue || session == null || !session.AllowsInput
            || (data.button != PointerEventData.InputButton.Left
                && !(session.Mode == M16GridMode.Minesweeper && data.button == PointerEventData.InputButton.Right))
            || !session.TryCell(data.position, out column, out row)) return;

        pointer = data.pointerId;
        origin = data.position;
        downAt = Time.unscaledTime;
        maxTravel = 0f;
        rightButton = data.button == PointerEventData.InputButton.Right;
        nativeTouch = data.pointerId >= 0 && M16WorldPointer.TryRead(data.pointerId, out _, out _);
    }

    public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;
    public void OnBeginDrag(PointerEventData data) => TrackTravel(data);
    public void OnDrag(PointerEventData data) => TrackTravel(data);

    public void OnPointerUp(PointerEventData data)
    {
        if (pointer != data.pointerId) return;
        TrackTravel(data);
        var delta = data.position - origin;
        float duration = Time.unscaledTime - downAt;
        Rect safe = IOSDisplayAdapter.SafeArea;
        bool canComplete = session != null && session.AllowsInput && IsContactLive()
            && (safe.width <= 0f || safe.height <= 0f || safe.Contains(data.position));
        bool flag = rightButton || duration >= HoldTime;
        Cancel();
        if (!canComplete) return;

        if (session.Mode == M16GridMode.Minesweeper)
        {
            float dragTolerance = Mathf.Max(9f, SwipeThreshold * 0.36f);
            if (maxTravel <= dragTolerance && session.TryCell(data.position, out int targetColumn, out int targetRow)
                && column == targetColumn && row == targetRow)
                session.PressCell(column, row, flag);
        }
        else if (TryClassifySwipe(delta, SwipeThreshold, out var direction))
            session.Swipe(column, row, direction);
        else if (session.Mode == M16GridMode.Bejeweled && maxTravel <= Mathf.Max(9f, SwipeThreshold * 0.36f)
            && session.TryCell(data.position, out int tappedColumn, out int tappedRow)
            && column == tappedColumn && row == tappedRow)
            session.Bejeweled.TapCell(column, row);
    }

    private void TrackTravel(PointerEventData data)
    {
        if (pointer == data.pointerId) maxTravel = Mathf.Max(maxTravel, Vector2.Distance(origin, data.position));
    }

    public void Cancel() => pointer = null;
    public void OnCancel(BaseEventData data) => Cancel();

    private bool IsContactLive() => !nativeTouch || pointer.HasValue
        && M16WorldPointer.TryRead(pointer.Value, out _, out var phase) && phase != TouchPhase.Canceled;

    private void Update()
    {
        if (HasPointer && (session == null || !session.AllowsInput || !IsContactLive())) Cancel();
    }

    private void OnDisable() => Cancel();

    private void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
    private void OnApplicationPause(bool paused) { if (paused) Cancel(); }
}
