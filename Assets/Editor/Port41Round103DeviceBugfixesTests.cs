using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using GameLevel;
using GodFruitNinja;
using PvZ_Fusion_Evolution.MaLiang;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static class Port41Round103DeviceBugfixesTests
{
    private static readonly int[] V42SamplePlants =
    {
        314, 1504, 1505, 1506, 1507, 1508, 1509, 1510, 1511, 1512,
        1513, 1514, 1515, 1516, 1517, 1518, 1519, 1520, 5009, 5010,
    };

    public static void RunAllEditChecks()
    {
        try
        {
            Port41Round21VisionLetterboxTests.Run();
            Port41Round22CoreMLTests.Run();
            Port41Round23FullParityTests.Run();
            Port41Round25MaLiangTests.Run();
            Port41Round29MenuTests.Run();
            Port41Round98V42ParityTests.RunEditMode();
            RunEditMode();
            Debug.Log("[R103 COMBINED EDIT PASS] E24, E25, E26, E28, E32, R98 EditMode, and R103 EditMode all passed.");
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
        Require(EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS, "R103 requires iOS build target.");
        typeof(GameAPP).GetMethod("LoadResources", BindingFlags.Static | BindingFlags.NonPublic)?.Invoke(null, null);
        MixData.InitMixData();
        Port41ContentBootstrap.ForceRegisterInEditorOrTests();

        // Issue 5: NoticePauseMenu prefab carries full v4.2 changelog with preserved TMP font asset
        var noticePrefab = Resources.Load<GameObject>("ui/prefabs/NoticePauseMenu");
        Require(noticePrefab != null, "R103 NoticePauseMenu prefab loads.");
        TMP_Text noticeText = noticePrefab.GetComponentsInChildren<TMP_Text>(true)
            .FirstOrDefault(t => t != null && !string.IsNullOrEmpty(t.text) && t.text.Contains("融合版"));
        Require(noticeText != null && noticeText.font != null
            && noticeText.text.Contains("【融合版4.2版本更新】")
            && noticeText.text.Contains("全新冒险：平行时空")
            && noticeText.text.Contains("泰坦毁灭地刺")
            && noticeText.text.Contains("修复了僵尸方爆炸樱桃隔山打牛的bug")
            && !noticeText.text.Contains("【融合版4.1版本更新】"),
            "R103 NoticePauseMenu contains full v4.2 update announcement and preserves TMP font.");

        // Issue 1: Plant portrait resolver returns valid sprites for standard, EndoFlame 254, and v4.2 plants
        foreach (int id in new[] { (int)PlantType.Peashooter, (int)PlantType.SunFlower, (int)PlantType.EndoFlame, 314, 1504, 1505, 1510, 1515, 1520, 5009, 5010 })
        {
            Sprite portrait = GetPlantPortraitReflect(id);
            Require(portrait != null && portrait.rect.width >= 16f && portrait.rect.height >= 16f,
                $"R103 plant {id} resolves a non-null portrait sprite.");
        }

        // Issue 2: Expanded CoreML CLIP index covers all v4.2 plants and supports targeted scoring
        MaLiangLocalRequest.ReleaseCoreML();
        try
        {
            MaLiangLocalRequest.WarmUpCoreML();
            Require(MaLiangLocalRequest.TryGetCoreMLIndexInfo(out int rev, out int refs, out int plants, out int negs)
                && rev == 3 && refs >= 788 && plants >= 761 && negs >= 256,
                $"R103 CoreML index expanded to full 4.2 roster (rev={rev}, refs={refs}, plants={plants}, negs={negs}).");

            using var req = new MaLiangLocalRequest();
            Color32[] sample = Port41Round21RecognitionTests.DrawSunflower();
            foreach (int v42Id in V42SamplePlants)
            {
                req.Begin(sample, MaLiangCanvasData.resolution, MaLiangCanvasData.resolution, targetPlantType: (PlantType)v42Id, topDown: true);
                var res = req.Read();
                Require(req.UsedCoreML && res != null && res.recognized && res.Type == v42Id,
                    $"R103 CoreML CLIP index contains and scores v4.2 plant {v42Id}.");
            }
        }
        finally
        {
            MaLiangLocalRequest.ReleaseCoreML();
        }

        Debug.Log("[R103 EDIT PASS] Verified 4.2 Notice prefab, non-null plant portraits, and expanded 761-plant CoreML CLIP index.");
    }

    public static IEnumerator RunLive() =>
        Port41Round22ModeTests.Flatten(Port41Round4PlayRunner.RunSuites(103,
            ("Notice 4.2 live modal", Port41Round22ModeTests.Flatten(VerifyLiveNotice())),
            ("Travel 16:9 viewport scaling on iPad letterbox", Port41Round22ModeTests.Flatten(VerifyTravelFullViewport())),
            ("MaLiang candidate cards, EndoFlame 254, and DroppedCard portraits", Port41Round22ModeTests.Flatten(VerifyMaLiangCardsAndDrop())),
            ("GodFruitNinja (Lv202) no floating HUD bar & populated evolution cards", Port41Round22ModeTests.Flatten(VerifyGodFruitNinja())),
            ("FruitNinja2 (Lv143) no top black bar & immediate populated buff cards", Port41Round22ModeTests.Flatten(VerifyFruitNinja2()))));

    private static IEnumerator VerifyLiveNotice()
    {
        yield return ReturnToTitle();
        var main = Object.FindObjectOfType<MainMenu>();
        main.EnterNormalMenu("NoticePauseMenu");
        yield return Port41Round23FullParityTests.WaitFor(() => Object.FindObjectsOfType<BaseMenu>().Any(m => m.name == "NoticePauseMenu" && m.isActiveAndEnabled),
            "R103 NoticePauseMenu opens from MainMenu");
        var notice = Object.FindObjectsOfType<BaseMenu>().Single(m => m.name == "NoticePauseMenu");
        TMP_Text body = notice.GetComponentsInChildren<TMP_Text>(true)
            .FirstOrDefault(t => t != null && t.text.Contains("【融合版4.2版本更新】"));
        Require(body != null && body.font != null && body.text.Contains("平行时空") && body.text.Contains("泰坦毁灭地刺"),
            "R103 live NoticePauseMenu renders the v4.2 changelog.");
        Canvas.ForceUpdateCanvases();
        RectTransform content = body.transform.parent as RectTransform;
        Require(content != null && content.rect.height > 200f,
            $"R103 NoticePauseMenu scroll content expands to fit full text (height={content?.rect.height}).");
        notice.PopMenu();
        yield return null;
        Debug.Log("[R103 NOTICE LIVE PASS] NoticePauseMenu displays v4.2 changelog cleanly.");
    }

    private static IEnumerator VerifyTravelFullViewport()
    {
        yield return ReturnToTitle();
        var camera = Camera.main;
        Require(camera != null, "R103 MainCamera active.");
        using var viewport = IOSDisplayAdapter.UseEditorViewport(new Rect(0f, 30f, 2048f, 1476f), 2048, 1536, dpi: 264f, letterbox: true);
        yield return null;
        yield return null;

        var main = Object.FindObjectOfType<MainMenu>();
        main.SwitchTravelMode();
        yield return null; // Frame 1 during entrance animation!
        var travel = Object.FindObjectsOfType<MainMenu>().FirstOrDefault(m => m.name == "MainMenu_travel" && m.isActiveAndEnabled);
        Require(travel != null, "R103 MainMenu_travel opened.");
        Require(travel.transform.localScale.x >= 1.78f && travel.transform.localScale.y >= 1.78f,
            $"R103 MainMenu_travel does NOT shrink during frame-1 entrance animation (scale={travel.transform.localScale}).");

        yield return Port41Round23FullParityTests.WaitFor(() => Port41Round29MenuTests.TitleIsIdle(travel), "R103 MainMenu_travel reaches idle");
        yield return null;
        Vector3 travelScale = travel.transform.localScale;
        Require(travelScale.x >= 1.70f && travelScale.y >= 1.70f,
            $"R103 MainMenu_travel keeps full authored scale after idle (scale={travelScale}).");

        Rect bgFraction = ViewportFractionOf(camera, travel.transform.Find("Background") as RectTransform);
        Require(bgFraction.width >= 0.98f && bgFraction.height >= 0.84f,
            $"R103 MainMenu_travel Background fills the 16:9 viewport ({bgFraction}).");

        travel.EnterClassicTravel();
        yield return Port41Round23FullParityTests.WaitFor(() => Object.FindObjectOfType<TravelMenu>() != null, "R103 TravelMenu opens");
        yield return null;
        yield return null;
        var travelMenu = Object.FindObjectOfType<TravelMenu>();
        Rect tmBg = ViewportFractionOf(camera, travelMenu.transform.Find("Background") as RectTransform);
        Require(tmBg.width >= 0.98f && tmBg.height >= 0.98f,
            $"R103 TravelMenu Background fills 16:9 viewport without 0.75x inner shrink ({tmBg}).");

        travelMenu.ChangePage();
        yield return null;
        Rect tmBgPage2 = ViewportFractionOf(camera, travelMenu.transform.Find("Background") as RectTransform);
        Require(tmBgPage2.width >= 0.98f && tmBgPage2.height >= 0.98f,
            $"R103 TravelMenu remains full 16:9 after ChangePage ({tmBgPage2}).");

        travelMenu.PopMenu();
        yield return null;
        travel.SwitchTravelMode();
        yield return null;
        Debug.Log($"[R103 TRAVEL UI LIVE PASS] MainMenu_travel scale={travelScale.x:F2}, bg={bgFraction.width:F3}x{bgFraction.height:F3}, TravelMenu bg={tmBg.width:F3}x{tmBg.height:F3}.");
    }

    private static IEnumerator VerifyMaLiangCardsAndDrop()
    {
        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.MaLiang);
        yield return Port41Round23FullParityTests.WaitFor(() => Board.Instance != null && Object.FindObjectOfType<MultipleChoiceMenu>() != null,
            "R103 Challenge 197 MaLiang mode chooser");
        var modeMenu = Object.FindObjectOfType<MultipleChoiceMenu>();
        modeMenu.optionDatas.First(o => o.title == "标准模式").call();
        if (modeMenu != null && modeMenu.isActiveAndEnabled) modeMenu.PopMenu();
        yield return null;

        var board = Board.Instance;
        Require(UIResourcesLoader.Push<MultipleChoiceMenu>(UIType.MultipleChoiceMenu, out var picker) != null && picker != null,
            "R103 open candidate card MultipleChoiceMenu");
        picker.RegisterWindow(3);
        int[] testIds = { (int)PlantType.Peashooter, (int)PlantType.EndoFlame, 1510 };
        foreach (int id in testIds)
        {
            Sprite p = GetPlantPortraitReflect(id);
            picker.RegisterOption(Lawnf.GetName(id), $"ID {id}", () => { }, (PlantType)id, (ZombieType)(-1), Quality.Default, true, p);
        }
        picker.CenterWindows();
        yield return null;

        var windows = picker.GetComponentsInChildren<BaseWindow>(false);
        Require(windows.Length == 3, $"R103 expected 3 candidate windows, got {windows.Length}.");
        foreach (var w in windows)
        {
            VerifyWindowPreviewInFront(w, "R103 MaLiang candidate card");
        }
        picker.PopMenu();
        yield return null;

        var droppedPrefab = Resources.Load<GameObject>("items/DroppedCard");
        Require(droppedPrefab != null, "R103 items/DroppedCard prefab loads.");
        foreach (int id in testIds)
        {
            var go = Object.Instantiate(droppedPrefab, board.transform, false);
            var dropped = go.GetComponent<DroppedCard>();
            Require(dropped != null, "R103 DroppedCard component present on prefab.");
            var cfgMethod = typeof(DroppedCard).GetMethod("ConfigureWorldPickup", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Require(cfgMethod != null, "R103 DroppedCard.ConfigureWorldPickup method present.");
            cfgMethod.Invoke(dropped, new object[] { id, 0 });
            yield return null;
            var icon = dropped.transform.Find("Icon")?.GetComponent<Image>();
            Require(icon != null && icon.enabled && icon.sprite != null,
                $"R103 DroppedCard for plant {id} has a visible non-null Icon.sprite.");
            Object.DestroyImmediate(go);
        }
        Debug.Log("[R103 MALIANG CARDS LIVE PASS] MultipleChoiceMenu (including EndoFlame 254 & v4.2) and DroppedCard render visible portraits.");
    }

    private static IEnumerator VerifyGodFruitNinja()
    {
        yield return ReturnToTitle();
        bool prevDev = GameAPP.developerMode;
        GameAPP.developerMode = false;
        try
        {
            UIMgr.EnterGame((int)LevelType.Challenge, GodFruitNinjaLevel.Id);
            yield return Port41Round23FullParityTests.WaitFor(() => Board.Instance != null && Object.FindObjectOfType<MultipleChoiceMenu>() != null,
                "R103 GodFruitNinja progress selection opens");
            yield return null;

            Canvas overlayCanvas = Object.FindObjectsOfType<Canvas>(true)
                .FirstOrDefault(c => c.name == "FruitNinjaHudCanvas");
            Require(overlayCanvas == null, "R103 GodFruitNinja must NOT spawn an unparented ScreenSpaceOverlay FruitNinjaHudCanvas.");

            var progressMenu = Object.FindObjectOfType<MultipleChoiceMenu>();
            var progressWindows = progressMenu.GetComponentsInChildren<BaseWindow>(false);
            Require(progressWindows.Length == 3 && progressMenu.optionDatas.All(o => o.interactable),
                "R103 GodFruitNinja 1轮/2轮/3轮 options are interactable.");
            foreach (var w in progressWindows)
                VerifyWindowPreviewInFront(w, "R103 GodFruitNinja start card");

            progressMenu.optionDatas[0].call();
            if (progressMenu != null && progressMenu.isActiveAndEnabled) progressMenu.PopMenu();

            var controller = Board.Instance.GetComponent<GodFruitNinjaController>();
            yield return Port41Round23FullParityTests.WaitFor(() => controller != null && controller.Running, "R103 GodFruitNinja enters active play");
            yield return null;

            GameObject debugBtn = Object.FindObjectsOfType<Transform>(true)
                .FirstOrDefault(t => t.name == "词条控制台按钮")?.gameObject;
            Require(debugBtn == null || !debugBtn.activeInHierarchy,
                "R103 词条控制台按钮 stays hidden when developerMode is false.");

            typeof(GodFruitNinjaController).GetMethod("ShowUpgrades", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(controller, null);
            yield return Port41Round23FullParityTests.WaitFor(() => Object.FindObjectOfType<MultipleChoiceMenu>() != null,
                "R103 GodFruitNinja wave upgrade MultipleChoiceMenu opens");
            yield return null;
            var upgMenu = Object.FindObjectOfType<MultipleChoiceMenu>();
            var upgWindows = upgMenu.GetComponentsInChildren<BaseWindow>(false);
            Require(upgWindows.Length >= 1, "R103 GodFruitNinja upgrade menu shows upgrade cards.");
            foreach (var w in upgWindows)
                VerifyWindowPreviewInFront(w, "R103 GodFruitNinja upgrade card");
            upgMenu.PopMenu();
            yield return null;
            Debug.Log("[R103 GOD FRUIT NINJA LIVE PASS] No ScreenSpaceOverlay/console bar; start and upgrade cards render portraits cleanly.");
        }
        finally
        {
            GameAPP.developerMode = prevDev;
        }
    }

    private static IEnumerator VerifyFruitNinja2()
    {
        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.FruitNinjia2);
        yield return Port41Round23FullParityTests.WaitFor(() => Board.Instance != null && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
            "R103 Challenge 143 FruitNinja2 reaches InGame");
        yield return null;
        yield return null;

        if (InGameText.Instance != null && InGameText.Instance.gameObject.activeInHierarchy)
        {
            var rt = InGameText.Instance.transform as RectTransform;
            Require(rt == null || rt.anchoredPosition.y < -150f,
                $"R103 FruitNinja2 intro toast must not stay pinned at top of screen (y={rt?.anchoredPosition.y}).");
        }

        var mgr = FruitNinjaManager.Instance;
        Require(mgr != null, "R103 FruitNinjaManager active.");
        mgr.rogue = true;
        mgr.ShowBuff();
        yield return null; // Should be populated IMMEDIATELY without waiting 1s while Time.timeScale == 0!
        var buffMenu = Object.FindObjectOfType<FruitNinjaMenu>();
        Require(buffMenu != null && buffMenu.isActiveAndEnabled, "R103 FruitNinjaMenu opens on ShowBuff.");
        var anims = buffMenu.GetComponentsInChildren<Animator>(true);
        Require(anims.All(a => a == null || a.updateMode == AnimatorUpdateMode.UnscaledTime),
            "R103 FruitNinjaMenu animators use UnscaledTime while game is paused.");
        var opts = buffMenu.options.Where(o => o != null && o.gameObject.activeInHierarchy).ToArray();
        Require(opts.Length == 4, $"R103 FruitNinjaMenu populates 4 active option cards immediately (got {opts.Length}).");
        foreach (var opt in opts)
        {
            VerifyWindowPreviewInFront(opt, "R103 FruitNinja2 buff card");
            Require(opt.introduce != null && !string.IsNullOrWhiteSpace(opt.introduce.text),
                $"R103 FruitNinja2 card {opt.name} has non-empty description.");
        }
        buffMenu.PopMenu();
        yield return null;
        Debug.Log("[R103 FRUIT NINJA 2 LIVE PASS] No top black toast bar; FruitNinjaMenu cards populate immediately with portraits.");
    }

    private static void VerifyWindowPreviewInFront(BaseWindow window, string context)
    {
        Require(window != null && window.axis != null, $"{context}: window and Images/Axis present.");
        Transform previewTr = window.axis.Find("PreviewImage") ?? window.axis.Find("Almanac portrait");
        Require(previewTr != null, $"{context}: PreviewImage exists under Images/Axis (not occluded under Background).");
        Image img = previewTr.GetComponent<Image>();
        Require(img != null && img.enabled && img.sprite != null && img.gameObject.activeInHierarchy,
            $"{context}: PreviewImage has non-null enabled sprite (sprite={img?.sprite?.name}).");
        Transform imagesRoot = window.axis.parent;
        Transform frameTr = imagesRoot != null ? imagesRoot.Find("Frame") : null;
        if (frameTr != null && frameTr.parent == window.axis.parent)
        {
            Require(window.axis.GetSiblingIndex() > frameTr.GetSiblingIndex(),
                $"{context}: Axis renders in front of Frame.");
        }
    }

    private static Rect ViewportFractionOf(Camera camera, RectTransform rect)
    {
        Require(camera != null && rect != null, "R103 camera and background RectTransform exist.");
        Vector3[] wc = new Vector3[4];
        rect.GetWorldCorners(wc);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, wc[0]);
        Vector2 max = min;
        for (int i = 1; i < 4; i++)
        {
            Vector2 p = RectTransformUtility.WorldToScreenPoint(camera, wc[i]);
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }
        Rect px = camera.pixelRect;
        return new Rect(
            (min.x - px.xMin) / Mathf.Max(1f, px.width),
            (min.y - px.yMin) / Mathf.Max(1f, px.height),
            (max.x - min.x) / Mathf.Max(1f, px.width),
            (max.y - min.y) / Mathf.Max(1f, px.height));
    }

    private static Sprite GetPlantPortraitReflect(int plantId)
    {
        var bindingsType = typeof(BaseMenu).Assembly.GetType("Round17MenuBindings");
        var method = bindingsType?.GetMethod("GetPlantPortrait",
            BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public,
            null, new[] { typeof(int) }, null);
        Require(method != null, "R103 Round17MenuBindings.GetPlantPortrait(int) method present.");
        return method.Invoke(null, new object[] { plantId }) as Sprite;
    }

    private static IEnumerator ReturnToTitle()
    {
        UIMgr.EnterMainMenu();
        yield return null;
        yield return Port41Round23FullParityTests.WaitFor(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null,
            "R103 return to title");
    }
}
