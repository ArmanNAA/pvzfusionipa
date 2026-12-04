using System.Collections;
using System.Reflection;
using System.Linq;
using TMPro;
using UnityEngine.UI;
using UnityEngine;
using static Port41EngineeringTests;

public static class Port41Round12Tests
{
    public static void TestE15()
    {
        TestViewportMath();
        Port41Round12SceneTests.Run();
        Port41Round12TerrainTests.Run();
        Port41Round12LevelsTests.Run();
        Debug.Log("[E15 PASS] M12 scene, terrain, safe-area camera, event graphs and level sources.");
    }

    public static IEnumerator RunLive() => Port41Round4PlayRunner.RunSuites(12,
        ("Scene and camera", Port41Round12SceneTests.RunLive()),
        ("Terrain", Port41Round12TerrainTests.RunLive()),
        ("Events and levels", Port41Round12LevelsTests.RunLive()),
        ("Level browser", TestBrowserLive()));

    private static void TestViewportMath()
    {
        var screen = new Rect(0, 0, 2732, 2048);
        var safe = new Rect(100, 80, 2540, 1800);
        var board = new Rect(-6, -4, 14, 8);
        var fixedView = BoardViewportController.ComputeLayout(board, screen, safe, false);
        float safeWorldWidth = fixedView.WorldWidth * (safe.width / screen.width);
        float safeWorldHeight = 2f * fixedView.HalfHeight * (safe.height / screen.height);
        Require(safeWorldWidth >= board.width - 0.001f && safeWorldHeight >= board.height - 0.001f,
            "E15 4:3 safe area must contain the full fixed-field rectangle.");
        Require(fixedView.HorizontalLimits.x == fixedView.HorizontalLimits.y,
            "E15 a fixed board cannot drift horizontally.");
        float visibleCenterY = fixedView.CenterY + (safe.center.y / screen.height - 0.5f) * 2f * fixedView.HalfHeight;
        Require(Mathf.Abs(visibleCenterY - board.center.y) < 0.001f, "E15 asymmetric safe-area centering.");

        var longBoard = new Rect(-6, -4, 28, 8);
        var pan = BoardViewportController.ComputeLayout(longBoard, screen, safe, true);
        Require(pan.HorizontalLimits.x < pan.HorizontalLimits.y && pan.HalfHeight <= fixedView.HalfHeight,
            "E15 wide board scrolls while preserving vertical zoom.");
        Require(BoardViewportController.ClampCenterX(-100f, pan, false) == pan.HorizontalLimits.x
            && BoardViewportController.ClampCenterX(100f, pan, false) == pan.HorizontalLimits.y,
            "E15 viewport clamps both field edges.");
        float pull = BoardViewportController.ClampCenterX(100f, pan, true);
        Require(pull > pan.HorizontalLimits.y && pull <= pan.HorizontalLimits.y + 0.551f,
            "E15 a drag can resist displacement only within the bounded edge allowance.");

        var wideScreen = new Rect(0f, 0f, 2340f, 1080f);
        var wideSafe = new Rect(70f, 20f, 2200f, 1040f);
        var wideView = BoardViewportController.ComputeLayout(board, wideScreen, wideSafe, false);
        Require(wideView.WorldWidth * wideSafe.width / wideScreen.width >= board.width - 0.001f,
            "E15 wide screens also respect safe insets.");
        Debug.Log("[E15 VIEWPORT EDIT PASS] iPad 4:3, asymmetric safe area, wide display and bounded panning.");
    }

    private static IEnumerator TestBrowserLive()
    {
        var shell = new GameObject("E15 level browser canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        shell.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var menu = new GameObject("E15 menu", typeof(RectTransform));
        menu.transform.SetParent(shell.transform, false);
        RectTransform rect = menu.GetComponent<RectTransform>();
        rect.anchorMin = rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.anchorMax = Vector2.one;
        EvolutionCardPanel panel = null;
        try
        {
            GameLevel.M12LevelBrowser.Attach(menu);
            var entry = menu.GetComponentInChildren<EvolutionEntryButton>();
            Require(entry != null, "E15 main menu attaches the safe-area browser entry.");
            entry.onClick.Invoke();
            panel = Object.FindObjectOfType<EvolutionCardPanel>();
            Require(panel != null && EvolutionCardPanel.IsOpen, "E15 opens the actual runtime level list.");
            yield return null;
            Canvas.ForceUpdateCanvases();
            foreach (string label in new[] { "探索", "IZ", "本地自定义" })
            {
                var tab = panel.GetComponentsInChildren<Button>()
                    .FirstOrDefault(button => button.GetComponentInChildren<TMP_Text>()?.text == label);
                Require(tab != null, $"E15 level list exposes the {label} filter.");
                tab.onClick.Invoke();
            }
            panel.Close();
            yield return null;
        }
        finally
        {
            if (panel != null) panel.Close();
            Object.DestroyImmediate(shell);
        }
        Debug.Log("[E15 BROWSER LIVE PASS] Shared safe-area list opens, filters and closes from the menu.");
    }

    internal static void ValidateLiveViewport(Board board)
    {
        var camera = Camera.main;
        Require(board != null && board.SceneLayout != null && camera != null
            && camera.TryGetComponent<BoardViewportController>(out _),
            "E15 authored board must configure the actual main camera.");
        var controller = camera.GetComponent<BoardViewportController>();
        Require(controller.IsTrackingLayout && camera.orthographic, "E15 viewport tracks the active board.");
        int column = board.SceneLayout.Columns / 2;
        int rows = board.SceneLayout.Rows;
        for (int row = 0; row < rows; row++)
        {
            Require(controller.TryCellToScreen(column, row, out var screen)
                && controller.TryScreenToCell(screen, out int c, out int r) && c == column && r == row,
                $"E15 physical projection must round-trip cell ({column}, {row}).");
        }
        Require(!controller.TryScreenToCell(new Vector2(-20f, -20f), out _, out _),
            "E15 touches outside the camera are rejected.");
        if (board.SceneLayout.HorizontalPan)
        {
            Rect safe = Screen.safeArea;
            safe.height *= 0.9f;
            var layout = BoardViewportController.ComputeLayout(board.SceneLayout.Bounds, camera.pixelRect, safe, true);
            var target = typeof(BoardViewportController).GetField("targetX", BindingFlags.NonPublic | BindingFlags.Instance);
            var apply = typeof(BoardViewportController).GetMethod("ApplyLayout", BindingFlags.NonPublic | BindingFlags.Instance);
            float original = (float)target.GetValue(controller);
            try
            {
                foreach (float edge in new[] { layout.HorizontalLimits.x, layout.HorizontalLimits.y })
                {
                    target.SetValue(controller, edge);
                    apply.Invoke(controller, new object[] { true });
                    Require(Mathf.Abs(camera.transform.position.x - edge) < 0.001f,
                        "E15 live camera reaches the computed left and right limits.");
                }
            }
            finally
            {
                target.SetValue(controller, original);
                apply.Invoke(controller, new object[] { true });
            }
        }
        Debug.Log("[E15 VIEWPORT LIVE PASS] Actual scene camera projects the board's playable rows.");
    }
}
