using System;
using System.Collections;
using System.IO;
using System.Reflection;
using GameLevel.Abyss;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ZenGarden;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;

public static class Port41Round105GlobalUxTests
{
    public static void RunAllEditChecks()
    {
        try
        {
            Port41Round104BlindSpotTests.RunEditMode();
            RunEditMode();
            Debug.Log("[R105 COMBINED EDIT PASS] R104 and R105 EditMode checks passed.");
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            EditorApplication.Exit(1);
        }
    }

    public static void RunEditMode()
    {
        Require(EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS, "R105 requires iOS build target.");
        typeof(GameAPP).GetMethod("LoadResources", BindingFlags.Static | BindingFlags.NonPublic)?.Invoke(null, null);
        MixData.InitMixData();
        Port41ContentBootstrap.ForceRegisterInEditorOrTests();

        // 1. IZBottomMenu MoneyBank & LevelName stay anchored to the bottom strip, never floating on the lawn
        var prevBoard = (Board.Instance, GameAPP.theBoardType, GameAPP.theBoardLevel);
        var host = new GameObject("R105 Edit Host", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var hostRect = (RectTransform)host.transform;
        hostRect.sizeDelta = new Vector2(1920f, 1080f);
        try
        {
            var izPrefab = Resources.Load<GameObject>("ui/prefabs/IZBottomMenu");
            Require(izPrefab != null, "R105 IZBottomMenu prefab loads.");
            var izGo = Object.Instantiate(izPrefab, host.transform, false);
            var iz = izGo.GetComponent<IZBottomMenu>();
            Require(iz != null, "R105 IZBottomMenu component present.");
            typeof(IZBottomMenu).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(iz, null);
            var moneyRect = iz.transform.Find("MoneyBank") as RectTransform;
            var levelRect = iz.transform.Find("LevelName") as RectTransform;
            Require(moneyRect != null && levelRect != null, "R105 IZBottomMenu exposes MoneyBank and LevelName.");
            Require(moneyRect.anchorMin == Vector2.zero && moneyRect.anchorMax == Vector2.zero && moneyRect.anchoredPosition.y < 80f,
                $"R105 IZBottomMenu MoneyBank anchored to bottom strip (pos={moneyRect.anchoredPosition}, min={moneyRect.anchorMin}).");
            Require(levelRect.anchorMin == Vector2.zero && levelRect.anchorMax == Vector2.zero && levelRect.anchoredPosition.y < 80f,
                $"R105 IZBottomMenu LevelName anchored to bottom strip (pos={levelRect.anchoredPosition}, min={levelRect.anchorMin}).");

            // 2. PlantDamageMenu resolves Board.damageReporter automatically when opened from Pause
            var boardGo = new GameObject("R105 Board", typeof(Board));
            boardGo.transform.SetParent(host.transform, false);
            var board = boardGo.GetComponent<Board>();
            Board.Instance = board;
            board.damageReporter = new DamageReporter();
            board.damageReporter.ReportDic[MixData.PlantType.Peashooter] = 300;
            board.damageReporter.totalDamage = 300;

            var dmgPrefab = Resources.Load<GameObject>("ui/prefabs/PlantDamageMenu");
            if (dmgPrefab != null)
            {
                var dmgGo = Object.Instantiate(dmgPrefab, host.transform, false);
                var dmgMenu = dmgGo.GetComponent<PlantDamageMenu>();
                Require(dmgMenu != null && dmgMenu.damageReporter == null, "R105 PlantDamageMenu starts with null explicit damageReporter.");
                typeof(PlantDamageMenu).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(dmgMenu, null);
                Require(ReferenceEquals(dmgMenu.damageReporter, board.damageReporter),
                    "R105 PlantDamageMenu Start resolves active Board.damageReporter.");
            }

            // 3. AbyssStorageMenu mutually excludes removeMode and ReinforceMode
            var abyssPrefab = Resources.Load<GameObject>("ui/prefabs/AbyssStorageMenu");
            Require(abyssPrefab != null, "R105 AbyssStorageMenu prefab loads.");
            var abyssGo = Object.Instantiate(abyssPrefab, host.transform, false);
            var abyss = abyssGo.GetComponent<AbyssStorageMenu>();
            Require(abyss != null, "R105 AbyssStorageMenu component present.");
            typeof(AbyssStorageMenu).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(abyss, null);
            abyss.InitReinforceButtons();
            if (abyss.removeToggle != null) abyss.removeToggle.isOn = true;
            abyss.removeMode = true;
            abyss.SwitchReinforceMode();
            Require(!abyss.removeMode && (abyss.removeToggle == null || !abyss.removeToggle.isOn),
                "R105 AbyssStorageMenu SwitchReinforceMode clears removeMode.");
            if (abyss.removeToggle != null && abyss.reinforceTitle != null)
            {
                abyss.reinforceTitle.SetActive(true);
                abyss.removeToggle.isOn = true;
                Require(!abyss.reinforceTitle.activeSelf,
                    "R105 AbyssStorageMenu enabling removeToggle closes reinforceTitle.");
            }

            // 4. OptionMenu v4.2 config fields + AutoChess countdown property present
            var prevCfg = GameAPP.config;
            try
            {
                GameAPP.config = new GameConfig { realEndless = true };
                board.boardTag.isEndless = true;
                board.theSurvivalMaxRound = 5;
                Require(board.theSurvivalMaxRound == int.MaxValue,
                    "R105 realEndless makes survival max round uncapped.");
            }
            finally
            {
                GameAPP.config = prevCfg;
            }
            var prepProp = typeof(AutoChess.RoundManager).GetProperty("PreparationSecondsRemaining",
                BindingFlags.Instance | BindingFlags.Public);
            Require(prepProp != null, "R105 AutoChess RoundManager exposes PreparationSecondsRemaining.");
        }
        finally
        {
            Object.DestroyImmediate(host);
            (Board.Instance, GameAPP.theBoardType, GameAPP.theBoardLevel) = prevBoard;
        }

        Debug.Log("[R105 EDIT PASS] Verified IZBottomMenu anchors, PlantDamageMenu reporter fallback, AbyssStorageMenu mode exclusion, and realEndless/AutoChess contracts.");
    }

    private static string ScreenshotDirectory =>
        Path.GetFullPath(Path.Combine(Application.dataPath, "../../Codex_Runs/R105_Screenshots"));

    public static IEnumerator RunLive() =>
        Port41Round22ModeTests.Flatten(Port41Round23FullParityTests.RunGallery(
            105, ScreenshotDirectory, RunCampaign, includeParityScreens: false));

    private static IEnumerator RunCampaign(Camera camera, Port41Round20TouchInput input, Action<string> capture) =>
        Port41Round4PlayRunner.RunSuites(105,
            ("ExploreMenu renders unshrunk without offscreen SampleLevel pull", Port41Round22ModeTests.Flatten(VerifyExploreMenuScale(capture))),
            ("ZenGarden world initializes synchronously without 1-frame black flash", Port41Round22ModeTests.Flatten(VerifyGardenFirstFrame(capture))),
            ("IOSDisplayAdapter preserves menu CameraSize setting", Port41Round22ModeTests.Flatten(VerifyMenuCameraSizePreserved())));

    private static IEnumerator VerifyExploreMenuScale(Action<string> capture)
    {
        yield return ReturnToTitle();
        var main = Object.FindObjectOfType<MainMenu>();
        main.EnterExploreMenu();
        yield return Port41Round23FullParityTests.WaitFor(() => Object.FindObjectOfType<ExploreMenu>() != null, "R105 ExploreMenu opens");
        yield return null;
        yield return null;
        var explore = Object.FindObjectOfType<ExploreMenu>();
        Require(explore.sampleWindow == null || !explore.sampleWindow.gameObject.activeSelf,
            "R105 ExploreMenu keeps sampleWindow inactive.");
        float scale = explore.transform.localScale.x;
        Require(scale >= 0.95f,
            $"R105 ExploreMenu renders at full scale instead of shrinking (scale={scale:F3}).");
        capture?.Invoke("r105-explore-menu");
        explore.PopMenu();
        yield return null;
        Debug.Log($"[R105 EXPLORE LIVE PASS] ExploreMenu settled cleanly at scale={scale:F3}.");
    }

    private static IEnumerator VerifyGardenFirstFrame(Action<string> capture)
    {
        yield return ReturnToTitle();
        var main = Object.FindObjectOfType<MainMenu>();
        main.EnterGarden();
        yield return Port41Round23FullParityTests.WaitFor(() => Object.FindObjectOfType<GardenUI>() != null, "R105 GardenUI opens");
        Require(GardenTouchSession.Current != null && GardenTouchSession.Current.WorldRoot != null,
            "R105 GardenUI attaches GardenTouchSession world synchronously in Awake without 1-frame black flash.");
        yield return null;
        capture?.Invoke("r105-zen-garden");
        Object.FindObjectOfType<GardenUI>()?.PopMenu();
        yield return null;
        Debug.Log("[R105 GARDEN LIVE PASS] GardenUI attaches WorldRoot immediately in Awake.");
    }

    private static IEnumerator VerifyMenuCameraSizePreserved()
    {
        yield return ReturnToTitle();
        float prevCfgSize = GameAPP.config != null ? GameAPP.config.cameraSize : 0f;
        float prevCamSize = Camera.main != null ? Camera.main.orthographicSize : 5f;
        try
        {
            if (GameAPP.config != null) GameAPP.config.cameraSize = 6f;
            var adapter = Object.FindObjectOfType<IOSDisplayAdapter>();
            if (adapter != null)
            {
                typeof(IOSDisplayAdapter).GetMethod("ApplyAdaptation", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.Invoke(adapter, new object[] { Camera.main });
            }
            yield return null;
            Require(Camera.main != null && Mathf.Approximately(Camera.main.orthographicSize, 6f),
                $"R105 IOSDisplayAdapter preserves configured menu cameraSize 6f (got {Camera.main?.orthographicSize:F2}).");
        }
        finally
        {
            if (GameAPP.config != null) GameAPP.config.cameraSize = prevCfgSize;
            if (Camera.main != null) Camera.main.orthographicSize = prevCamSize;
        }
        Debug.Log("[R105 CAMERA LIVE PASS] Menu CameraSize preserved across IOSDisplayAdapter re-adaptation.");
    }

    private static IEnumerator ReturnToTitle()
    {
        Time.timeScale = 1f;
        UIMgr.EnterMainMenu();
        yield return null;
        yield return Port41Round23FullParityTests.WaitFor(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null,
            "R105 return to title");
    }
}
