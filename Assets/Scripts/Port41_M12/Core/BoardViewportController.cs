using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;

/// <summary>Fits the playable area into the safe viewport and owns panning for opted-in boards.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(1010)]
public sealed class BoardViewportController : MonoBehaviour
{
    public readonly struct Layout
    {
        public readonly float HalfHeight;
        public readonly float CenterY;
        public readonly Vector2 HorizontalLimits;
        public readonly float WorldWidth;

        public Layout(float halfHeight, float centerY, Vector2 horizontalLimits, float worldWidth)
        {
            HalfHeight = halfHeight;
            CenterY = centerY;
            HorizontalLimits = horizontalLimits;
            WorldWidth = worldWidth;
        }
    }

    private const float StandardBattleCenterX = 1f;
    private const float SpecialBoardMinimumHalfHeight = 5.4f;

    private Camera view;
    private Board board;
    private bool horizontalPan;
    private Rect presentationBounds;
    private bool previousProjection;
    private float previousSize;
    private Vector3 previousPosition;
    private float targetX;
    private Rect lastPixelRect;
    private Rect lastSafeArea;
    private bool layoutValid;
    private bool lastLetterbox;
    private Layout currentLayout;
    private int captureCount;
    private int firstFinger, secondFinger;
    private bool blockedUntilRelease;
    private bool dragging;
    private Vector2 dragOrigin;
    private float dragAnchorX;

    public bool IsTrackingLayout => isActiveAndEnabled && board != null && board.SceneLayout != null
        && Board.Instance == board;

    public bool IsPanDragging => dragging;

    private bool HasPanRange => layoutValid
        && currentLayout.HorizontalLimits.y > currentLayout.HorizontalLimits.x;

    public static bool CanPan(Camera camera) => camera != null
        && camera.TryGetComponent<BoardViewportController>(out var controller) && controller.IsTrackingLayout
        && controller.HasPanRange;

    public static bool TryGetBattleCameraPosition(Camera camera, out Vector3 position)
    {
        position = camera != null ? camera.transform.position : default;
        if (camera == null) return false;
        bool tracking = camera.TryGetComponent<BoardViewportController>(out var controller)
            && controller.IsTrackingLayout && controller.layoutValid;
        if (!IOSDisplayAdapter.UsesLetterbox && (!tracking ||
            (controller.board.SceneLayout.Type != SceneType.MidMap
                && controller.board.SceneLayout.Type != SceneType.BilliardBallMidDay))) return false;
        if (tracking)
        {
            position.x = ClampCenterX(controller.targetX, controller.currentLayout, false);
            position.y = controller.currentLayout.CenterY;
        }
        else
        {
            position.x = StandardBattleCenterX;
            position.y = 0f;
        }
        return true;
    }

    internal static bool UsesStandardBattleFrame(Board owner) => owner != null
        && (owner.SceneLayout?.UsesStandardLawn ?? (owner.roadNum <= 6 && !owner.isTowerDefense))
        && !owner.TryGetComponent<AutoChess.RoundManager>(out _);

    internal static void RefreshModeFraming(Board owner)
    {
        var camera = Camera.main;
        if (camera != null && camera.TryGetComponent<BoardViewportController>(out var controller)
            && controller.IsTrackingLayout && controller.board == owner)
            controller.ApplyLayout(true);
    }

    public static BoardViewportController Attach(Board owner, Camera camera, bool horizontalPan)
    {
        if (owner == null || camera == null || owner.SceneLayout == null) return null;
        if (!camera.TryGetComponent<BoardViewportController>(out var controller))
            controller = camera.gameObject.AddComponent<BoardViewportController>();
        controller.Release();
        controller.board = owner;
        controller.view = camera;
        controller.horizontalPan = horizontalPan;
        controller.presentationBounds = IncludeSceneArtwork(owner);
        controller.previousProjection = camera.orthographic;
        controller.previousSize = camera.orthographicSize;
        controller.previousPosition = camera.transform.position;
        camera.orthographic = true;
        controller.targetX = owner.SceneLayout.Bounds.center.x;
        controller.enabled = true;
        controller.ApplyLayout(true);
        return controller;
    }

    private static Rect IncludeSceneArtwork(Board owner)
    {
        Rect area = owner.SceneLayout.Bounds;
        if (owner.SceneLayout.Type == SceneType.AutoChess)
        {
            var sprite = owner.transform.Find("GardenBattle/background_chess_1")?.GetComponent<SpriteRenderer>();
            if (sprite != null) area = Include(area, sprite.bounds);
        }
        else if (owner.SceneLayout.Type == SceneType.PVPScaryPot)
        {
            foreach (var label in owner.GetComponentsInChildren<TextMeshPro>())
            {
                string source = EnglishRuntimeTranslator.SourceText(label);
                if (source != "玩家A" && source != "玩家B") continue;
                label.ForceMeshUpdate();
                if (label.TryGetComponent<Renderer>(out var renderer))
                    area = Include(area, renderer.bounds);
            }
        }
        return area;
    }

    private static Rect Include(Rect area, Bounds art)
    {
        // Ignore a yet-uninitialized optional renderer.
        if (art.size.x <= 0f || art.size.y <= 0f) return area;
        return Rect.MinMaxRect(Mathf.Min(area.xMin, art.min.x), Mathf.Min(area.yMin, art.min.y),
            Mathf.Max(area.xMax, art.max.x), Mathf.Max(area.yMax, art.max.y));
    }

    public static Layout ComputeLayout(Rect boardBounds, Rect pixelBounds, Rect screenSafeArea, bool horizontalPan) =>
        ComputeLayout(boardBounds, pixelBounds, screenSafeArea, horizontalPan, 5f);

    private static Layout ComputeLayout(Rect boardBounds, Rect pixelBounds, Rect screenSafeArea, bool horizontalPan,
        float minimumHalfHeight)
    {
        float width = Mathf.Max(pixelBounds.width, 1f);
        float height = Mathf.Max(pixelBounds.height, 1f);
        Rect safe = Rect.MinMaxRect(Mathf.Max(pixelBounds.xMin, screenSafeArea.xMin),
            Mathf.Max(pixelBounds.yMin, screenSafeArea.yMin),
            Mathf.Min(pixelBounds.xMax, screenSafeArea.xMax), Mathf.Min(pixelBounds.yMax, screenSafeArea.yMax));
        if (safe.width <= 0f || safe.height <= 0f) safe = pixelBounds;

        float visibleHeightFraction = Mathf.Max(safe.height, 1f) / height;
        float halfHeight = Mathf.Max(minimumHalfHeight, boardBounds.height / (2f * visibleHeightFraction));
        if (!horizontalPan)
            halfHeight = Mathf.Max(halfHeight, boardBounds.width * height / (2f * Mathf.Max(safe.width, 1f)));

        float worldHeight = 2f * halfHeight;
        float worldWidth = worldHeight * width / height;
        float xOffset = ((safe.center.x - pixelBounds.xMin) / width - 0.5f) * worldWidth;
        float yOffset = ((safe.center.y - pixelBounds.yMin) / height - 0.5f) * worldHeight;
        float centerX = boardBounds.center.x - xOffset;
        float halfVisibleWidth = worldWidth * safe.width / (2f * width);
        float travel = horizontalPan ? Mathf.Max(0f, boardBounds.width * 0.5f - halfVisibleWidth) : 0f;
        return new Layout(halfHeight, boardBounds.center.y - yOffset,
            new Vector2(centerX - travel, centerX + travel), worldWidth);
    }

    public static float ClampCenterX(float x, Layout layout, bool dragging)
    {
        float bounded = Mathf.Clamp(x, layout.HorizontalLimits.x, layout.HorizontalLimits.y);
        if (!dragging || layout.HorizontalLimits.x == layout.HorizontalLimits.y) return bounded;
        // A small, bounded overscroll while dragging is returned to the limit on release.
        return bounded + Mathf.Clamp((x - bounded) * 0.22f, -0.55f, 0.55f);
    }

    public bool TryScreenToCell(Vector2 screen, out int column, out int row)
    {
        column = row = -1;
        if (!IsTrackingLayout || !layoutValid || view == null || !view.pixelRect.Contains(screen)) return false;
        Ray ray = view.ScreenPointToRay(screen);
        if (!new Plane(Vector3.forward, Vector3.zero).Raycast(ray, out float distance)) return false;
        return board.SceneLayout.TryWorldToCell(ray.GetPoint(distance), out column, out row);
    }

    public bool TryCellToScreen(int column, int row, out Vector2 screen)
    {
        screen = default;
        if (!IsTrackingLayout || !layoutValid || view == null || column < 0 || row < 0
            || column >= board.SceneLayout.Columns || row >= board.SceneLayout.Rows) return false;
        Vector2 worldPoint = board.SceneLayout.VisualCellCenter(column, row);
        screen = view.WorldToScreenPoint(new Vector3(worldPoint.x, worldPoint.y, 0f));
        return true;
    }

    private void LateUpdate()
    {
        if (!IsTrackingLayout)
        {
            Release();
            enabled = false;
            return;
        }
        if (!layoutValid || lastPixelRect != view.pixelRect || lastSafeArea != IOSDisplayAdapter.SafeArea
            || lastLetterbox != IOSDisplayAdapter.UsesLetterbox)
            ApplyLayout(true);

        if (horizontalPan && (HasPanRange || captureCount > 0 || blockedUntilRelease))
            ReadPan(currentLayout);
    }

    private void ApplyLayout(bool immediate)
    {
        if (view == null || view.pixelWidth <= 0 || view.pixelHeight <= 0)
        {
            if (captureCount > 0) BlockPanUntilRelease();
            layoutValid = false;
            return;
        }
        Rect safeArea = IOSDisplayAdapter.SafeArea;
        Rect safe = safeArea;
        bool letterbox = IOSDisplayAdapter.UsesLetterbox;
        Rect pixels = view.pixelRect;
        var bounds = presentationBounds;
        if (letterbox)
        {
            // Include the mower and zombie entrances beyond the playable grid.
            bounds.xMin = Mathf.Min(bounds.xMin, board.SceneLayout.Bounds.xMin - 1.65f);
            bounds.xMax = Mathf.Max(bounds.xMax, board.SceneLayout.Bounds.xMax + 2.45f);
        }
        else
        {
            // The older full-screen geometry remains available to editor fixtures.
            safe.height *= board.SceneLayout.Type == SceneType.AutoChess ? 0.78f : 0.9f;
        }
        bool rhythmStage = board != null && board.GetComponentInChildren<RhythmGame.RhythmGameManager>(false) != null;
        // Billiard's table collision area extends past the lawn artwork.
        bool fitsLawnArtwork = UsesStandardBattleFrame(board) || board.SceneLayout.Type == SceneType.BilliardBallDay;
        float battleHalfHeight = IOSDisplayAdapter.EffectiveBattleOrthoSize;
        var nextLayout = rhythmStage
            ? new Layout(7f, -1f, new Vector2(6f, 6f), 14f * pixels.width / Mathf.Max(1f, pixels.height))
            : letterbox && fitsLawnArtwork
            ? new Layout(battleHalfHeight, 0f, Vector2.one * StandardBattleCenterX,
                2f * battleHalfHeight * IOSDisplayAdapter.TargetAspect)
            : ComputeLayout(bounds, pixels, safe, horizontalPan, letterbox ? SpecialBoardMinimumHalfHeight : 5f);
        if (captureCount > 0 && (lastPixelRect != pixels || lastSafeArea != safeArea || lastLetterbox != letterbox
            || currentLayout.WorldWidth != nextLayout.WorldWidth
            || currentLayout.HorizontalLimits != nextLayout.HorizontalLimits))
            BlockPanUntilRelease();
        currentLayout = nextLayout;
        lastPixelRect = pixels;
        lastSafeArea = safeArea;
        lastLetterbox = letterbox;
        layoutValid = true;
        view.orthographicSize = currentLayout.HalfHeight;
        targetX = ClampCenterX(targetX, currentLayout, false);
        // Preserve InitBoard's intro / seed-selection camera pan so preview zombies stay visible.
        if (GameAPP.theGameStatus != 2 && GameAPP.theGameStatus != 3)
        {
            Vector3 position = view.transform.position;
            position.x = targetX;
            position.y = currentLayout.CenterY;
            view.transform.position = position;
        }
    }

    private void ReadPan(Layout layout)
    {
        int status = GameAPP.theGameStatus;
        if (status != (int)GameAPP.GameStatus.InGame)
        {
            EndCapture();
            return;
        }

        var input = EventSystem.current != null ? EventSystem.current.currentInputModule?.input : null;
        int count = input != null ? input.touchCount : Input.touchCount;
        if (!HasPanRange)
        {
            if (count > 0 || (!Application.isMobilePlatform && Input.GetMouseButton(2)))
                BlockPanUntilRelease();
            else
                EndCapture();
            return;
        }
        Vector2 point;
        if (count > 0 || Application.isMobilePlatform)
        {
            if (count == 0)
            {
                EndCapture();
                return;
            }
            if (count != 2)
            {
                // Let a second finger join an untouched lawn, but don't turn an
                // interrupted drag or a card gesture into a pan on the next frame.
                if (captureCount > 0 || count > 2 || (Mouse.Instance != null && Mouse.Instance.ViewportGestureBusy))
                    blockedUntilRelease = true;
                dragging = false;
                return;
            }
            var first = input != null ? input.GetTouch(0) : Input.GetTouch(0);
            var second = input != null ? input.GetTouch(1) : Input.GetTouch(1);
            if (first.phase == TouchPhase.Ended || first.phase == TouchPhase.Canceled
                || second.phase == TouchPhase.Ended || second.phase == TouchPhase.Canceled
                || !view.pixelRect.Contains(first.position) || !view.pixelRect.Contains(second.position))
            {
                blockedUntilRelease = true;
                dragging = false;
                return;
            }
            point = (first.position + second.position) * 0.5f;
            if (count != captureCount)
            {
                firstFinger = first.fingerId;
                secondFinger = second.fingerId;
                if (TouchSkillRouter.IsPointerOverUI(firstFinger, first.position, out _)
                    || TouchSkillRouter.IsPointerOverUI(secondFinger, second.position, out _))
                    blockedUntilRelease = true;
            }
            else if (!((first.fingerId == firstFinger && second.fingerId == secondFinger)
                || (first.fingerId == secondFinger && second.fingerId == firstFinger)))
                blockedUntilRelease = true;
        }
        else
        {
            count = Input.GetMouseButton(2) ? 1 : 0;
            if (count == 0)
            {
                EndCapture();
                return;
            }
            point = Input.mousePosition;
            if (!view.pixelRect.Contains(point))
            {
                BlockPanUntilRelease();
                return;
            }
            if (count != captureCount && TouchSkillRouter.IsPointerOverUI(-1, point, out _))
                blockedUntilRelease = true;
        }

        if (TouchSkillRouter.ModalOpen || (Mouse.Instance != null && Mouse.Instance.ViewportGestureBusy))
            blockedUntilRelease = true;
        if (blockedUntilRelease)
        {
            dragging = false;
            return;
        }

        if (captureCount != count)
        {
            captureCount = count;
            dragOrigin = point;
            dragAnchorX = view.transform.position.x;
            dragging = false;
        }
        float dx = point.x - dragOrigin.x;
        if (!dragging && Mathf.Abs(dx) < 16f) return;
        dragging = true;
        targetX = ClampCenterX(dragAnchorX - dx * layout.WorldWidth / view.pixelWidth, layout, false);
        Vector3 cameraPosition = view.transform.position;
        if (cameraPosition.x != targetX)
        {
            cameraPosition.x = targetX;
            view.transform.position = cameraPosition;
        }
    }

    internal void BlockPanUntilRelease()
    {
        dragging = false;
        blockedUntilRelease = true;
    }

    private void EndCapture()
    {
        dragging = false;
        captureCount = 0;
        blockedUntilRelease = false;
    }

    private void OnDisable() => Release();

    private void Release()
    {
        if (view != null)
        {
            view.orthographic = previousProjection;
            view.orthographicSize = previousSize;
            Vector3 position = view.transform.position;
            position.x = previousPosition.x;
            position.y = previousPosition.y;
            view.transform.position = position;
        }
        view = null;
        board = null;
        layoutValid = false;
        EndCapture();
    }
}
