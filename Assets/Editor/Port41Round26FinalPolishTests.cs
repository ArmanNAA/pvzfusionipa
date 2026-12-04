using System;
using System.Collections;
using System.IO;
using System.Linq;
using GameLevel;
using HuaLun;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static Port41EngineeringTests;
using static Port41Round23FullParityTests;
using Object = UnityEngine.Object;

public static class Port41Round26FinalPolishTests
{
    private static string ScreenshotDirectory => Environment.GetEnvironmentVariable("PORT41_E29_CAPTURE_ROOT")
        ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../Codex_Runs/R26_Screenshots"));

    private static readonly SceneType[] AdventureTerrains =
    {
        SceneType.Day, SceneType.Night, SceneType.Pool, SceneType.NightPool,
        SceneType.Roof, SceneType.Snow, SceneType.NightSnow
    };

    public static void Run()
    {
        int ui = SortingLayer.GetLayerValueFromName("UI");
        foreach (string world in new[] { "Default", "up", "up1", "zombie0", "zombie5", "bullet5", "plant5", "particle5" })
            Require(ui > SortingLayer.GetLayerValueFromName(world), $"E29 the HUD is authored above {world}.");
        var hud = Resources.Load<GameObject>("ui/prefabs/HuaLunHUD")?.GetComponent<HuaLunManager>();
        Require(hud != null && hud.HomeButton != null
            && FindHuaLunButton(hud, "普攻") != null && FindHuaLunButton(hud, "战技") != null,
            "E29 the authored HuaLun shell retains its two inert actions and working return control.");
        Port41Round26ProgressionTests.Run();
        Debug.Log("[E29 PASS] Authored HUD ordering, progression and playable mode presentation contracts.");
    }

    public static IEnumerator RunLive() =>
        Port41Round22ModeTests.Flatten(RunGallery(26, ScreenshotDirectory, RunCampaign, includeParityScreens: false));

    private static IEnumerator RunCampaign(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        IEnumerator Steps(IEnumerator run) => Port41Round22ModeTests.Flatten(run);
        void CaptureRound26(string name) => capture(name.StartsWith("r25-", StringComparison.Ordinal) ? "r26-" + name.Substring(4) : name);
        yield return Port41Round4PlayRunner.RunSuites(26,
            ("HuaLun shell and input isolation", Steps(VerifyHuaLun(camera, input, capture))),
            ("Bowling trim, conveyor balance and overlaid HUD", Steps(VerifyBowling(camera, input, CaptureRound26))),
            ("Canonical Day, Night, Pool, Roof, Snow and NightSnow framing", Steps(Port41Round23ModeSweepTests.VerifyAdventure(camera, input, capture, AdventureTerrains))),
            ("Battle root, projected overlay and modal ordering", Steps(VerifyHudOrdering(camera, input, capture))),
            ("Billiard and Jigsaw framed views", Steps(Port41Round22ArcadeTests.VerifyTrimmedLawnFrames(camera, input,
                name => capture("r26-" + name.Replace("r25-", ""))))),
            ("Small and cream-paper TallNut recognition and placement", Steps(Port41Round25MaLiangTests.RunLive(camera, input, CaptureRound26))),
            ("Tower and Eve authored visuals", Steps(Port41Round26ModeVisualTests.RunLive(camera, input, capture))),
            ("Progression loadouts and round-scaled combat", Steps(Port41Round26ProgressionTests.RunLive(camera, input, capture))),
            ("God Shooting continuous scheduler and award", Steps(Port41Round26ShootingTests.RunLive(camera, input, capture))));
    }

    private static IEnumerator VerifyBowling(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        void AuditAndCapture(string name)
        {
            VerifyLawnFrame(camera, "Bowling");
            VerifyBattleCanvasOrder(Board.Instance);
            capture(name);
        }
        yield return Port41Round25BowlingTests.VerifyBowling(camera, input, AuditAndCapture);
        Debug.Log("[E29 BOWLING TRIM PASS] The actual Starlight menu enters the authored Day frame without restoring the menu zoom.");
    }

    private static IEnumerator VerifyHudOrdering(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        yield return EnterBattle(LevelType.Advanture, 1, camera, input);
        var board = Board.Instance;
        var hud = InGameUIMgr.Instance;
        VerifyLawnFrame(camera, "Adventure");
        VerifyBattleCanvasOrder(board);

        var pauseButton = hud.IngameMenu != null ? hud.IngameMenu.GetComponent<Graphic>() : null;
        Require(pauseButton != null, "E29 the real right-hand pause button has a raycastable graphic.");
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, pauseButton.rectTransform.TransformPoint(pauseButton.rectTransform.rect.center));
        var zombie = board.createZombie.SetZombie(0, 0, 16, 6.4f)?.GetComponent<Zombie>();
        Require(zombie != null, "E29 the actual top-row Zomboni prefab is registered.");
        zombie.theOriginSpeed = zombie.theSpeed = 0f;
        yield return null;
        var world = zombie.GetComponentsInChildren<SpriteRenderer>().Where(renderer => renderer.enabled && renderer.sprite != null).ToArray();
        Require(world.Length > 0, "E29 a real Zomboni has visible chassis sprites.");
        var chassis = world.OrderByDescending(renderer => renderer.bounds.size.x * renderer.bounds.size.y).First();
        Vector3 behindButton = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, Mathf.Abs(camera.transform.position.z)));
        Vector2 delta = (Vector2)(behindButton - chassis.bounds.center);
        zombie.transform.position += (Vector3)delta;
        Vector2 low = camera.WorldToScreenPoint(chassis.bounds.min);
        Vector2 high = camera.WorldToScreenPoint(chassis.bounds.max);
        Require(Rect.MinMaxRect(low.x, low.y, high.x, high.y).Contains(screen),
            "E29 the real Zomboni chassis occupies the pause control's screen point.");
        int ui = SortingLayer.GetLayerValueFromName("UI");
        foreach (var renderer in world)
        {
            var group = renderer.GetComponentInParent<SortingGroup>();
            Require(SortingLayer.GetLayerValueFromID(group != null ? group.sortingLayerID : renderer.sortingLayerID) < ui,
                "E29 the Zomboni render groups cannot occlude the UI layer.");
        }

        capture("r26-adventure-hud-over-zomboni");
        yield return Tap(input, camera, pauseButton);
        yield return WaitFor(() => PauseMenu.Instance != null, "a real touch over the hostile actor opens Pause");
        var pause = PauseMenu.Instance;
        var modalCanvas = pause.GetComponentInParent<Canvas>().rootCanvas;
        var otherCanvas = GameAPP.canvasUp.GetComponent<Canvas>();
        Require(modalCanvas.sortingLayerName == "UI" && modalCanvas.sortingOrder > otherCanvas.sortingOrder
            && UIModalInput.BlocksWorldInput, "E29 Pause owns modal order above both battle roots.");
        capture("r26-adventure-hud-modal");
        pause.PopMenu();
        yield return null;
        VerifyBattleCanvasOrder(board);
        Require(GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame && Time.timeScale > 0f,
            "E29 modal teardown restores the authored battle layers and gameplay.");
        yield return ReturnToTitle();
    }

    private static void VerifyLawnFrame(Camera camera, string mode)
    {
        float bottom = camera.ViewportToWorldPoint(Vector3.zero).y;
        Require(Mathf.Abs(bottom + 5f) < .005f && Mathf.Abs(camera.orthographicSize - 5f) < .005f,
            $"E29 {mode} retains native artwork bottom -5 and half-height 5 (actual bottom {bottom}, size {camera.orthographicSize}).");
    }

    private static void VerifyBattleCanvasOrder(Board board)
    {
        Require(board != null && board.theInGameUI != null, "E29 the active board owns a real battle HUD.");
        var primary = GameAPP.canvas.GetComponent<Canvas>();
        var upper = GameAPP.canvasUp.GetComponent<Canvas>();
        var hud = board.theInGameUI.GetComponentInParent<Canvas>().rootCanvas;
        Require(primary.sortingLayerName == "UI" && upper.sortingLayerName == "UI"
            && primary.sortingOrder == -100 && upper.sortingOrder == -90 && (hud == primary || hud == upper),
            $"E29 the gameplay roots stay on UI in font/pointer order; Canvas={primary.sortingLayerName}:{primary.sortingOrder}, CanvasUp={upper.sortingLayerName}:{upper.sortingOrder}.");
    }

    private static IEnumerator VerifyHuaLun(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        Object.FindObjectOfType<MainMenu>().PushMenuUp("HuaLunHUD");
        yield return WaitFor(() => Object.FindObjectOfType<HuaLunManager>() != null, "the original HuaLun shell opens");
        var hud = Object.FindObjectOfType<HuaLunManager>();
        // The safe-area adapter and camera raycaster settle on following frames.
        yield return null;
        yield return null;
        int slots = hud.GetComponentsInChildren<TheCard>(true).Length;
        Require(slots == 14, $"E29 the authored shell has its fourteen display slots (actual {slots}).");
        int status = GameAPP.theGameStatus;
        float speed = Time.timeScale;
        foreach (string label in new[] { "普攻", "战技" })
        {
            var button = FindHuaLunButton(hud, label);
            Require(button != null && button.Interactable, $"E29 real authored control {label} is reachable.");
            var oldEvent = button.theEvent;
            button.theEvent ??= new UnityEvent();
            int calls = 0;
            UnityAction observer = () => calls++;
            button.theEvent.AddListener(observer);
            try
            {
                yield return Tap(input, camera, button.HitGraphic);
                Require(calls == 1 && Board.Instance == null && GameAPP.theGameStatus == status
                    && Mathf.Approximately(Time.timeScale, speed) && UIModalInput.CanReceive(hud.HomeButton),
                    $"E29 {label} accepts a real touch without launching combat or trapping the menu.");
            }
            finally
            {
                button.theEvent.RemoveListener(observer);
                button.theEvent = oldEvent;
            }
        }
        capture("r26-hualun-actions-safe");
        yield return Tap(input, camera, hud.HomeButton.HitGraphic);
        yield return WaitFor(() => Object.FindObjectOfType<HuaLunManager>() == null
            && Object.FindObjectOfType<MainMenu>() != null, "the real HuaLun Home button returns to the title");
        Debug.Log("[E29 HUALUN PASS] Both placeholder actions release touch input and the real Home action returns to title.");
    }

    private static TheButton FindHuaLunButton(HuaLunManager hud, string label) =>
        hud.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(text => text.text.Trim() == label)
            ?.GetComponentInParent<TheButton>(true);
}
