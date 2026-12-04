using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;

public static class Port41Round16GestureTests
{
    public static void Run()
    {
        var lawn = Resources.Load<GameObject>(GameLevel.Scene.SceneManager.GetBackgroundPath(SceneType.Day));
        var pot = Resources.Load<GameObject>("griditem/scarypot/ScaryPot");
        var modal = Resources.Load<GameObject>("ui/prefabs/GardenProtectionMenu");
        Require(lawn != null && pot != null && pot.GetComponent<ScaryPot>() != null
            && modal != null && modal.GetComponent<BaseMenu>() != null, "E19 finds the actual grid world, pot and modal prefabs.");
        foreach (var prefab in new[] { lawn, pot, modal })
            foreach (var child in prefab.GetComponentsInChildren<Transform>(true))
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0,
                    $"E19 {prefab.name}/{child.name} retains attached components.");

        const float threshold = 40f;
        Require(!M16GridGestureSurface.TryClassifySwipe(new Vector2(21, -25), threshold, out _),
            "E19 below-threshold gestures are ignored.");
        foreach (var (direction, delta) in new[]
        {
            (M16SwipeDirection.Right, new Vector2(65, 11)), (M16SwipeDirection.Left, new Vector2(-49, 12)),
            (M16SwipeDirection.Up, new Vector2(12, 58)), (M16SwipeDirection.Down, new Vector2(9, -59))
        })
            Require(M16GridGestureSurface.TryClassifySwipe(delta, threshold, out var result) && result == direction,
                $"E19 a decisive {direction} swipe dispatches only its dominant axis.");
        Require(Mathf.Approximately(UISafeAreaAdapter.TouchTargetPixels(264f), 88f), "E19 Retina target is 88 px at iPad scale.");
        Debug.Log("[E19 GRID ASSETS PASS] Actual Day, ScaryPot and garden modal prefabs, four swipe axes and Retina target.");
    }

    public static IEnumerator RunLive()
    {
        var host = new GameObject("E19 world gesture fixture", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        GameObject extraEvents = EventSystem.current == null ? new GameObject("E19 EventSystem", typeof(EventSystem)) : null;
        M16GridGestureSession session = null;
        int returned = 0;
        try
        {
            Require(M16GridGestureSession.TryOpen(M16GridMode.Minesweeper, host.transform, () => returned++, out session, out var error),
                $"E19 minesweeper opens on the authored lawn. {error}");
            yield return null;
            Canvas.ForceUpdateCanvases();
            var surface = session.Surface;
            var manager = session.Minesweeper;
            var safeCell = manager.GetCell(2, 3);
            var flagCell = manager.GetCell(2, 4);
            var driftCell = manager.GetCell(2, 5);
            Require(safeCell != null && flagCell != null && driftCell != null
                && safeCell.GetComponent<ScaryPot>() != null, "E19 actual authored pot actors present mine interactions.");
            PointerEventData pressed;
            for (int round = 0; round < 2; round++)
            {
                pressed = Pointer(121, CellScreen(4, 2));
                surface.OnPointerDown(pressed);
                float deadline = Time.unscaledTime + M16GridGestureSurface.HoldTime + 0.025f;
                while (Time.unscaledTime < deadline) yield return null;
                surface.OnPointerUp(pressed);
                Require(flagCell.IsFlagged == (round == 0) && !flagCell.IsRevealed && !surface.HasPointer,
                    "E19 a stationary hold toggles flag state without revealing the cell.");
            }

            Vector2 origin = CellScreen(5, 2);
            pressed = Pointer(130, origin);
            surface.OnPointerDown(pressed);
            pressed.position += Vector2.right * M16GridGestureSurface.SwipeThreshold;
            surface.OnDrag(pressed);
            pressed.position = origin;
            surface.OnPointerUp(pressed);
            Require(!driftCell.IsFlagged && !driftCell.IsRevealed, "E19 a dragged finger cannot reveal an apparent tap on return.");
            surface.OnPointerDown(pressed);
            Require(surface.HasPointer, "E19 the next pointer begins independently.");
            var modal = Object.Instantiate(Resources.Load<GameObject>("ui/prefabs/GardenProtectionMenu"), host.transform);
            modal.SetActive(true);
            UIModalInput.Attach(modal);
            surface.OnPointerUp(pressed);
            Require(!surface.HasPointer && !driftCell.IsRevealed
                && !surface.GetComponentInParent<CanvasGroup>().blocksRaycasts,
                "E19 an actual modal releases capture synchronously and owns raycasts.");
            Object.DestroyImmediate(modal);
            yield return null;

            pressed = Pointer(116, CellScreen(3, 2));
            surface.OnPointerDown(pressed);
            surface.OnPointerUp(Pointer(117, pressed.position));
            Require(surface.HasPointer && !safeCell.IsRevealed, "E19 another touch ID cannot release the captured cell.");
            surface.OnPointerUp(pressed);
            Require(safeCell.IsRevealed && !safeCell.IsMine && safeCell.SurroundingMines == 0
                && manager.mineGrid != null && flagCell.IsRevealed,
                "E19 a short press reveals a real zero cell and cascades to its safe neighbour.");
            session.Close();
            session.Close();
            yield return null;
            yield return null;
            Require(returned == 1 && !surface && Board.Instance == null && MinesweeperManager.Instance == null,
                "E19 closing the grid releases board, HUD, static owner and return callback once.");

            Require(M16GridGestureSession.TryOpen(M16GridMode.Bejeweled, host.transform, null, out session, out error),
                $"E19 Bejeweled opens on a real board. {error}");
            yield return null;
            int row = session.Lawn.roadNum / 2;
            var beforeLeft = session.Lawn.gridSystem.GetGrid(2, row).plants[0];
            var beforeRight = session.Lawn.gridSystem.GetGrid(3, row).plants[0];
            // Select a color absent from the random opening board to isolate the exchange from match clearing.
            var exchangeType = MixData.PlantType.ElectricOnion;
            Require(beforeLeft != null && beforeRight != null && !session.Bejeweled.currentPlants.Contains(exchangeType),
                "E19 the exchange fixture has two actors and a distinct color.");
            beforeLeft.thePlantType = beforeRight.thePlantType = (int)exchangeType;
            Swipe(session.Surface, CellScreen(2, row), Vector2.right);
            Require(beforeLeft.thePlantColumn == 3 && beforeRight.thePlantColumn == 2
                && session.Lawn.gridSystem.GetGrid(2, row).plants[0] == beforeRight,
                "E19 the shared swipe calls the available exchange action on two actual actors and updates registration.");
            session.Close();
            yield return null;
            yield return null;

            Require(M16GridGestureSession.TryOpen(M16GridMode.Game2048, host.transform, null, out session, out error),
                $"E19 Game2048 opens on a real board. {error}");
            yield return null;
            Swipe(session.Surface, CellScreen(2, 2), Vector2.up);
            Require(session.Game2048.MoveInProgress, "E19 the swipe starts the 2048 slide and locks further input.");
            float slideDeadline = Time.realtimeSinceStartup + 3f;
            while (session.Game2048.MoveInProgress && Time.realtimeSinceStartup < slideDeadline)
                yield return null;
            Require(!session.Game2048.MoveInProgress, "E19 the 2048 slide finishes and releases its input lock.");
            session.Close();
            yield return null;
            yield return null;

            Require(M16GridGestureSession.TryOpen(M16GridMode.Snake, host.transform, null, out session, out error),
                $"E19 Snake opens on a real board. {error}");
            yield return null;
            Swipe(session.Surface, CellScreen(2, 2), Vector2.left);
            Require(session.Snake.Facing == SnakeManager.Direction.Left, "E19 actual snake controller changes turn direction.");
            session.Surface.OnPointerDown(Pointer(151, CellScreen(2, 2)));
            Require(session.Surface.HasPointer, "E19 lifecycle test begins with an active captured pointer.");
            surface = session.Surface;
            session.Close();
            Require(!surface.HasPointer, "E19 leaving a mode immediately releases the active finger.");
            yield return null;
            yield return null;
            Require(!surface && Board.Instance == null && BejeweledManager.Instance == null,
                "E19 the UI, board and staged manager references are released.");
        }
        finally
        {
            if (session != null) session.Close();
            Object.DestroyImmediate(host);
            if (extraEvents != null) Object.DestroyImmediate(extraEvents);
        }
        yield return null;
        Debug.Log("[E19 GRID LIVE PASS] Real mine cells and modal, authored actor exchange, 2048 dispatch, snake turn, and pointer teardown.");
    }

    private static Vector2 CellScreen(int column, int row)
    {
        Require(Camera.main != null && Camera.main.TryGetComponent<BoardViewportController>(out var _),
            "E19 the real board viewport exists.");
        Require(Camera.main.GetComponent<BoardViewportController>().TryCellToScreen(column, row, out var result),
            $"E19 cell ({column}, {row}) projects into the board viewport.");
        return result;
    }

    private static PointerEventData Pointer(int finger, Vector2 position) => new PointerEventData(EventSystem.current)
    {
        pointerId = finger, position = position, button = PointerEventData.InputButton.Left
    };

    private static void Swipe(M16GridGestureSurface surface, Vector2 position, Vector2 direction)
    {
        var pointer = Pointer(143, position);
        surface.OnPointerDown(pointer);
        pointer.position += direction * (M16GridGestureSurface.SwipeThreshold + 25f);
        surface.OnDrag(pointer);
        surface.OnPointerUp(pointer);
    }
}
