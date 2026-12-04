using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AutoChess;
using GameLevel;
using GameLevel.RogueShooting;
using GameLevel.Tower;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ZenGarden;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;
using SceneFactory = GameLevel.Scene.SceneManager;

public static class Port41Round23ModeSweepTests
{
    private static readonly SceneType[] AdventureScenes =
        { SceneType.Day, SceneType.Night, SceneType.Pool, SceneType.NightPool, SceneType.Roof, SceneType.Snow };

    public static IEnumerator RunLive(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        Require(camera == Camera.main && IOSDisplayAdapter.UsesLetterbox && input != null,
            "E26 supplemental mode sweep uses the actual level0 camera and input fixture.");
        yield return Port41Round4PlayRunner.RunSuites(23,
            ("title and talent", Port41Round22ModeTests.Flatten(VerifyTalent(camera, input, capture))),
            ("six adventure terrains", Port41Round22ModeTests.Flatten(VerifyAdventure(camera, input, capture))),
            ("Tower and survival", Port41Round22ModeTests.Flatten(VerifyTowerAndSurvival(camera, capture))),
            ("gardens and RogueShooting", Port41Round22ModeTests.Flatten(VerifyGardensAndShooting(camera, input, capture))),
            ("AutoChess shop and bench", Port41Round22ModeTests.Flatten(VerifyAutoChess(camera, input, capture))),
            ("arcade gallery", Port41Round22ModeTests.Flatten(VerifyArcadeGallery(camera, capture))));
        yield return ReturnToTitle(camera);
        Debug.Log("[E26 MODE SWEEP LIVE PASS] Six adventure terrain touch maps, talent, Tower, survival, gardens, shooting, AutoChess and arcade views.");
    }

    private static IEnumerator VerifyTalent(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle(camera);
        capture("r23-00-main-menu");
        Object.FindObjectOfType<MainMenu>().EnterNormalMenu("AdvantureStarMenu");
        yield return WaitFor(() => Object.FindObjectOfType<AdvantureStarMenu>() != null, "the real talent menu");
        var menu = Object.FindObjectOfType<AdvantureStarMenu>();
        var view = M13ProgressionView.Mount(menu.gameObject, true);
        yield return null;
        yield return null;
        Require(view != null && view.ZoomView != null && view.Nodes.Count > 0, "E26 real talent tree has nodes and viewport.");
        Canvas.ForceUpdateCanvases();
        var node = view.Nodes.FirstOrDefault(button => button != null && button.interactable && TryHit(button, out _));
        Require(node != null, "E26 a visible talent node accepts the frontmost touch.");
        string initial = view.DetailText.text;
        yield return Tap(input, node);
        Require(view.DetailText.text != initial, "E26 touching a talent node updates its detail panel.");
        capture("r23-talent-tree");
    }

    internal static IEnumerator VerifyAdventure(Camera camera, Port41Round20TouchInput input, Action<string> capture,
        SceneType[] scenes = null)
    {
        int samples = 0;
        foreach (var type in scenes ?? AdventureScenes)
        {
            yield return ReturnToTitle(camera);
            Object.FindObjectOfType<MainMenu>().gameObject.SetActive(false);
            Require(SceneFactory.TryCreateBoard(type, out var board, out var error), $"E26 actual {type} board: {error}");
            GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
            var hud = InitBoard.MountLevelHud(board, GameAPP.canvas.transform)?.GetComponent<InGameUIMgr>();
            Require(hud != null && hud.CreateAndAddCard(0, quick: true) != null,
                $"E26 {type} has the normal live battle HUD and a seed packet.");
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();

            var layout = board.SceneLayout;
            var viewport = camera.GetComponent<BoardViewportController>();
            var mouse = board.GetComponent<Mouse>();
            Require(layout.Type == type && viewport != null && viewport.IsTrackingLayout && mouse != null
                && (layout.IsNight == (type == SceneType.Night || type == SceneType.NightPool || type == SceneType.NightSnow))
                && (layout.IsPool == (type == SceneType.Pool || type == SceneType.NightPool))
                && (layout.IsRoof == (type == SceneType.Roof)) && (layout.HasSnow == (type == SceneType.Snow || type == SceneType.NightSnow)),
                $"E26 {type} publishes its own playable terrain and camera.");
            Require(Mathf.Abs(camera.orthographicSize - 5f) < .001f && Mathf.Abs(camera.transform.position.y) < .001f,
                $"E26 {type} maintains the authored battle framing.");

            try
            {
                for (int row = 0; row < layout.Rows; row++)
                {
                    int column = layout.Columns / 2 + (type == SceneType.Roof ? 1 : 0);
                    Require(viewport.TryCellToScreen(column, row, out var point) && camera.pixelRect.Contains(point)
                        && viewport.TryScreenToCell(point, out int col, out int selectedRow) && col == column && selectedRow == row,
                        $"E26 {type} camera projects visible cell ({column}, {row}) without row or column drift.");
                    input.Begin(point);
                    yield return null;
                    Require(mouse.theMouseColumn == column && mouse.theMouseRow == row,
                        $"E26 {type} actual touch reaches ({column}, {row}); received ({mouse.theMouseColumn}, {mouse.theMouseRow}).");
                    input.End(point);
                    yield return null;
                    input.Release();
                    yield return null;
                    samples++;
                }
                capture($"r23-adventure-{type.ToString().ToLowerInvariant()}");
            }
            finally { input.Release(); }
        }
        Debug.Log($"[E26 ADVENTURE TOUCH PASS] {samples} real row samples across Day, Night, Pool, NightPool, Roof and Snow.");
    }

    private static IEnumerator VerifyTowerAndSurvival(Camera camera, Action<string> capture)
    {
        yield return ReturnToTitle(camera);
        UIMgr.EnterGame((int)LevelType.Challenge, 199);
        yield return WaitFor(() => Board.Instance != null && Object.FindObjectOfType<InGameUI>() != null
            && (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting || GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame),
            "the actual TowerLevel2 stage");
        Require(LevelManager.TryGetLevelData(out var level) && level is TowerLevel2
            && Board.Instance.SceneLayout != null && Board.Instance.gridSystem != null,
            "E26 TowerLevel2 runs its authored terrain and active HUD.");
        for (int frame = 0; frame < 12; frame++) yield return null;
        capture("r23-tower-level-2");

        yield return ReturnToTitle(camera);
        Object.FindObjectOfType<MainMenu>().EnterSurvivalMenu();
        yield return WaitFor(() => Object.FindObjectsOfType<BaseMenu>().Any(menu => menu.name == "SurvivalMenu"),
            "the real survival menu");
        capture("r23-survival-menu");
        UIMgr.EnterGame((int)LevelType.Survival, 1);
        yield return WaitFor(() => Board.Instance != null && Object.FindObjectOfType<InGameUI>() != null
            && (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting || GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame),
            "the actual survival board and HUD");
        for (int frame = 0; frame < 12; frame++) yield return null;
        capture("r23-survival-board");
    }

    private static IEnumerator VerifyGardensAndShooting(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle(camera);
        Object.FindObjectOfType<MainMenu>().EnterGarden();
        yield return WaitFor(() => Object.FindObjectOfType<GardenUI>()?.GetComponent<GardenTouchSession>() != null,
            "the real Zen Garden");
        Require(GardenUI.Data != null, "E26 Zen Garden owns its game data.");
        capture("r23-zen-garden");

        yield return ReturnToTitle(camera);
        Object.FindObjectOfType<MainMenu>().EnterNormalMenu("BigGardenUI");
        yield return WaitFor(() => Object.FindObjectOfType<BigGardenUI>()?.GetComponent<GardenTouchSession>()?.BigGarden != null,
            "the authored Big Garden world");
        var garden = Object.FindObjectOfType<BigGardenUI>().GetComponent<GardenTouchSession>().BigGarden;
        var inner = new Rect(.08f, .14f, .84f, .74f);
        Require(garden.freeBox != null && garden.tilemap != null, "E26 Big Garden has authored plantable tiles.");
        bool plotVisible = false;
        foreach (var cell in garden.freeBox.cellBounds.allPositionsWithin)
        {
            if (!garden.freeBox.HasTile(cell) || !inner.Contains(camera.WorldToViewportPoint(garden.tilemap.GetCellCenterWorld(cell))))
                continue;
            plotVisible = true;
            break;
        }
        Require(plotVisible, "E26 Big Garden opens on a visible playable plot.");
        capture("r23-big-garden");

        yield return ReturnToTitle(camera);
        Object.FindObjectOfType<MainMenu>().EnterNormalMenu("HoverGardenInterface");
        yield return WaitFor(() => Object.FindObjectOfType<HoverGardenInterface>()?.Owner?.Run != null,
            "the real Hover Garden session");
        capture("r23-hover-garden");

        yield return ReturnToTitle(camera);
        var shootingMenu = Object.FindObjectOfType<MainMenu>();
        shootingMenu.EnterNormalMenu("ShootingLevelMenu");
        yield return WaitFor(() => Object.FindObjectOfType<ShootingLevelMenu>() != null, "the shooting menu opens");
        var levelMenu = Object.FindObjectOfType<ShootingLevelMenu>();
        capture("r23-shooting-menu");
        Require(ShootingManager.TryBeginTouchSession(levelMenu.transform.parent, () => levelMenu.gameObject.SetActive(true),
            out var launchedShooting, out _), "E26 RogueShooting touch session launches cleanly");
        levelMenu.gameObject.SetActive(false);
        yield return WaitFor(() => ShootingManager.Instance != null && ShootingManager.Instance.ShootingPlayer != null
            && ShootingManager.Instance.TouchControls != null, "the real RogueShooting touch session");
        yield return null;
        capture("r23-shooting-touch");
    }

    private static IEnumerator VerifyAutoChess(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle(camera);
        var directory = Port41VerificationPaths.Scratch($"e26-chess-{Guid.NewGuid():N}");
        using var save = AutoChessSaveSystem.UseTestSaveDirectory(directory);
        var title = Object.FindObjectOfType<MainMenu>();
        Require(M16ModeMenuEntry.TryLaunch(title, M16ModeMenuEntry.Mode.AutoChess, out var close, out var error),
            $"E26 opens AutoChess from the real title: {error}");
        try
        {
            yield return WaitFor(() => AutoChessUI.Instance != null && ShopManager.Instance != null
                && ShopManager.Instance.CurrentShopPlants.Count == 5, "AutoChess live shop");
            yield return null;
            var ui = AutoChessUI.Instance;
            var shop = ShopManager.Instance;
            var economy = EconomyManager.Instance;
            Require(economy != null && Board.Instance?.SceneLayout?.Type == SceneType.Day,
                "E26 AutoChess retains the real Day board, shop and wallet.");
            economy.EarnGold(40);
            var reroll = ChessButton(ui, "刷新商店");
            int gold = economy.CurrentGold;
            yield return Tap(input, reroll);
            Require(shop.RerollCountThisRound == 1 && economy.CurrentGold == gold - shop.RefreshCost,
                "E26 the visible reroll button actually spends gold and refreshes stock.");
            int[] offers = Enumerable.Range(0, 5).Where(i => shop.CurrentShopPlants[i] != null).Take(3).ToArray();
            Require(offers.Length == 3, "E26 shop has at least three actual offers.");
            foreach (int slot in offers)
            {
                int expected = economy.CurrentGold - shop.CurrentShopPlants[slot].Cost;
                yield return Tap(input, ChessButton(ui, $"Shop offer {slot}"));
                Require(shop.CurrentShopPlants[slot] == null && economy.CurrentGold == expected,
                    $"E26 offer {slot} is purchased into the visible bench.");
            }
            yield return Tap(input, ChessButton(ui, "Acquired plant 0"));

            Canvas.ForceUpdateCanvases();
            var status = ui.GetComponentsInChildren<TMP_Text>().Single(label => label.name == "Shop status");
            Require(status.text.Contains($"金币 {economy.CurrentGold}"), "E26 AutoChess status reflects the live wallet after reroll and purchases.");
            var buttons = ui.GetComponentsInChildren<Button>().Where(button => button.isActiveAndEnabled).ToArray();
            Require(buttons.Count(button => button.name.StartsWith("Acquired plant ", StringComparison.Ordinal)) == 9
                && buttons.Count(button => button.interactable && button.name.StartsWith("Acquired plant ", StringComparison.Ordinal)) == 3,
                "E26 the bench renders all nine tiles and only occupied slots take input.");
            var rects = new List<Rect> { ScreenBounds(status.rectTransform, camera) };
            AssertTextFits(status);
            foreach (var button in buttons)
            {
                var rect = ScreenBounds((RectTransform)button.transform, camera);
                Require(camera.pixelRect.Contains(rect.min) && camera.pixelRect.Contains(rect.max - Vector2.one * .1f),
                    $"E26 AutoChess control {button.name} stays within the letterbox viewport.");
                Require(rects.All(prior => !prior.Overlaps(rect)), $"E26 AutoChess status/controls/bench do not overlap {button.name}.");
                rects.Add(rect);
                AssertTextFits(button.GetComponentInChildren<TMP_Text>());
                if (button.IsInteractable())
                    Require(TryHit(button, out _), $"E26 {button.name} owns its visible center raycast.");
            }
            capture("r23-18-autochess");
            Debug.Log($"[E26 AUTOCHESS LIVE PASS] Status and {buttons.Length} visible non-overlapping controls, with real reroll, purchase and bench taps.");
        }
        finally
        {
            input.Release();
            close?.Invoke();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
        yield return null;
    }

    private static IEnumerator VerifyArcadeGallery(Camera camera, Action<string> capture)
    {
        foreach (var mode in new[] { M16ModeMenuEntry.Mode.Fruit, M16ModeMenuEntry.Mode.Zuma,
            M16ModeMenuEntry.Mode.Minesweeper, M16ModeMenuEntry.Mode.Bejeweled })
        {
            yield return ReturnToTitle(camera);
            var title = Object.FindObjectOfType<MainMenu>();
            Require(M16ModeMenuEntry.TryLaunch(title, mode, out var close, out var error),
                $"E26 opens real {mode} arcade view: {error}");
            try
            {
                yield return null;
                yield return null;
                Require(mode == M16ModeMenuEntry.Mode.Zuma
                        ? M16ArcadeGestureSession.Current?.Shooter != null : Board.Instance != null,
                    $"E26 {mode} has its live playfield.");
                capture($"r23-arcade-{mode.ToString().ToLowerInvariant()}");
            }
            finally { close?.Invoke(); }
        }
    }

    private static IEnumerator ReturnToTitle(Camera camera)
    {
        var shooting = ShootingManager.Instance;
        if (shooting != null && shooting.TouchControls != null) shooting.CloseTouchSession(false);
        UIMgr.EnterMainMenu();
        yield return WaitFor(() => Object.FindObjectOfType<MainMenu>() != null && Board.Instance == null, "the title after clean teardown");
        yield return null;
        Require(Time.timeScale > 0 && Mathf.Abs(camera.pixelRect.width / camera.pixelRect.height - 16f / 9f) < .01f,
            "E26 title teardown resumes time and preserves 16:9.");
    }

    private static IEnumerator WaitFor(Func<bool> predicate, string name)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + 20;
        while (!predicate() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        Require(predicate(), $"E26 waited for {name}.");
    }

    private static Button FindVisibleButton(string name) =>
        Object.FindObjectsOfType<Button>().FirstOrDefault(button => button.name == name && button.isActiveAndEnabled);

    private static Button ChessButton(AutoChessUI ui, string name)
    {
        var button = ui.GetComponentsInChildren<Button>().SingleOrDefault(candidate => candidate.name == name);
        Require(button != null && button.IsInteractable(), $"E26 live AutoChess control {name} is enabled.");
        return button;
    }

    private static IEnumerator Tap(Port41Round20TouchInput input, Button button)
    {
        Canvas.ForceUpdateCanvases();
        Require(TryHit(button, out var point), $"E26 {button?.name} owns its touch point.");
        input.Begin(point);
        yield return null;
        input.End(point);
        yield return null;
        input.Release();
        yield return null;
    }

    private static bool TryHit(Button button, out Vector2 point)
    {
        point = default;
        var camera = Camera.main;
        if (button == null || camera == null) return false;
        var rect = (RectTransform)button.transform;
        point = ScreenBounds(rect, camera).center;
        if (!camera.pixelRect.Contains(point)) return false;
        var events = EventSystem.current;
        if (events == null) return false;
        var hits = new List<RaycastResult>();
        events.RaycastAll(new PointerEventData(events) { position = point }, hits);
        return hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject;
    }

    private static Rect ScreenBounds(RectTransform rect, Camera camera)
    {
        var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
        var view = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera ?? camera;
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(view, corners[0]);
        Vector2 max = min;
        for (int i = 1; i < corners.Length; i++)
        {
            Vector2 point = RectTransformUtility.WorldToScreenPoint(view, corners[i]);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static void AssertTextFits(TMP_Text label)
    {
        Require(label != null && !string.IsNullOrWhiteSpace(label.text), "E26 the AutoChess control has a visible label.");
        label.ForceMeshUpdate();
        Require(!label.isTextOverflowing && label.textInfo.characterCount > 0,
            $"E26 AutoChess label fits its real text container: {label.text}.");
    }
}
