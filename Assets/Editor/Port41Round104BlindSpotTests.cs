using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GameLevel;
using PvZ_Fusion_Evolution.MaLiang;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using WalnutTetris;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static class Port41Round104BlindSpotTests
{
    public static void RunAllEditChecks()
    {
        try
        {
            Port41Round103DeviceBugfixesTests.RunEditMode();
            RunEditMode();
            Debug.Log("[R104 COMBINED EDIT PASS] R103 and R104 EditMode checks passed.");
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
        Require(EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS, "R104 requires iOS build target.");
        typeof(GameAPP).GetMethod("LoadResources", BindingFlags.Static | BindingFlags.NonPublic)?.Invoke(null, null);
        MixData.InitMixData();
        Port41ContentBootstrap.ForceRegisterInEditorOrTests();

        // 1. Default near-black ink RGB(32, 28, 22) must yield 0 fallback ChromaConfidence
        const int side = MaLiangCanvasData.resolution;
        var darkSketch = new Color32[side * side];
        for (int i = 0; i < darkSketch.Length; i++) darkSketch[i] = new Color32(255, 255, 255, 255);
        for (int y = 60; y < 196; y++)
        for (int x = 112; x < 144; x++)
            darkSketch[y * side + x] = new Color32(32, 28, 22, 255);

        var sketchType = typeof(BaseMenu).Assembly.GetType("MaLiangSketchFeatures");
        var extractMethod = sketchType?.GetMethod("Extract", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        var chromaProp = sketchType?.GetProperty("ChromaConfidence", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Require(extractMethod != null && chromaProp != null, "R104 MaLiangSketchFeatures.Extract & ChromaConfidence present.");
        object extracted = extractMethod.Invoke(null, new object[] { darkSketch, side, side, true });
        float chroma = (float)chromaProp.GetValue(extracted);
        Require(chroma <= 0.001f,
            $"R104 default dark pen (32,28,22) yields 0 fallback ChromaConfidence (got {chroma:F4}).");

        // 2. Non-playable placeholders 3000 & 217 must be excluded from MaLiang candidates & CoreML
        var isPlayable = typeof(MaLiangCoreMLEngine).GetMethod("IsPlayablePlant",
            BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        Require(isPlayable != null
            && !(bool)isPlayable.Invoke(null, new object[] { 3000 })
            && !(bool)isPlayable.Invoke(null, new object[] { 217 }),
            "R104 MaLiangCoreMLEngine.IsPlayablePlant excludes non-playable IDs 3000 and 217.");
        MaLiangLocalRequest.ReleaseCoreML();
        try
        {
            MaLiangLocalRequest.WarmUpCoreML();
            using var req = new MaLiangLocalRequest();
            req.Begin(Port41Round21RecognitionTests.DrawSunflower(), side, side, topDown: true);
            var res = req.Read();
            var candidates = res?.GetTopCandidates(10);
            Require(res != null && res.recognized && candidates != null && candidates.Length > 0
                && candidates.All(c => c.isZombie || (c.type != 3000 && c.type != 217)),
                "R104 MaLiang candidate list never includes placeholder 3000 or 217.");
        }
        finally
        {
            MaLiangLocalRequest.ReleaseCoreML();
        }

        // 3. BaseWindow SetPlant(EndoFlame=254) and SetZombie(NormalZombie) create Canvas PreviewImage in front
        var choicePrefab = Resources.Load<GameObject>("ui/prefabs/MultipleChoiceMenu");
        Require(choicePrefab != null, "R104 MultipleChoiceMenu prefab loads.");
        var host = new GameObject("R104 BaseWindow Host", typeof(Canvas));
        var menuGo = Object.Instantiate(choicePrefab, host.transform, false);
        try
        {
            var menu = menuGo.GetComponent<MultipleChoiceMenu>();
            var sampleWindows = menu != null ? menu.GetComponentsInChildren<BaseWindow>(true) : Array.Empty<BaseWindow>();
            Require(sampleWindows.Length >= 1, $"R104 MultipleChoiceMenu exposes sample window (got {sampleWindows.Length}).");
            var w0 = sampleWindows[0];
            var plantObj = w0.SetPlant(PlantType.EndoFlame);
            Require(plantObj != null && plantObj.name == "PreviewImage" && plantObj.GetComponent<Image>()?.sprite != null,
                "R104 BaseWindow.SetPlant(EndoFlame 254) renders Canvas PreviewImage sprite.");

            w0.SetZombie(ZombieType.NormalZombie);
            var zombiePreview = w0.axis?.Find("PreviewImage")?.GetComponent<Image>();
            Require(zombiePreview != null && zombiePreview.enabled && zombiePreview.sprite != null,
                "R104 BaseWindow.SetZombie(NormalZombie) renders Canvas PreviewImage sprite cleanly after SetPlant.");
        }
        finally
        {
            Object.DestroyImmediate(host);
        }

        // 4. Conveyor fallback BigWallNut (255) portrait resolves non-null
        var bindingsType = typeof(BaseMenu).Assembly.GetType("Round17MenuBindings");
        var getPlant = bindingsType?.GetMethod("GetPlantPortrait",
            BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public,
            null, new[] { typeof(int) }, null);
        Require(getPlant != null, "R104 Round17MenuBindings.GetPlantPortrait(int) present.");
        var bigNutSprite = getPlant.Invoke(null, new object[] { 255 }) as Sprite;
        Require(bigNutSprite != null, "R104 Round17MenuBindings resolves BigWallNut (255) battle fallback portrait.");

        Debug.Log("[R104 EDIT PASS] Verified default ink ChromaConfidence=0, placeholder 3000 exclusion, BaseWindow Canvas EndoFlame/Zombie portraits, and BigWallNut 255.");
    }

    private static string ScreenshotDirectory =>
        Path.GetFullPath(Path.Combine(Application.dataPath, "../../Codex_Runs/R104_Screenshots"));

    public static IEnumerator RunLive() =>
        Port41Round22ModeTests.Flatten(Port41Round23FullParityTests.RunGallery(
            104, ScreenshotDirectory, RunCampaign, includeParityScreens: false));

    private static IEnumerator RunCampaign(Camera camera, Port41Round20TouchInput input, Action<string> capture) =>
        Port41Round4PlayRunner.RunSuites(104,
            ("Almanac entrance anim settles at full viewport scale", Port41Round22ModeTests.Flatten(VerifyAlmanacScale())),
            ("GodShootingMenu TheCard, TravelBuffMenu, and IZECard portraits", Port41Round22ModeTests.Flatten(VerifyPortraitsInLiveMenus(camera, input))),
            ("InGameText gameplay banner auto-clears on freeze/modal", Port41Round22ModeTests.Flatten(VerifyBannerDismissOnPause(camera, input))),
            ("WalnutTetris HUD & TryPurchaseVictory blocked while paused", Port41Round22ModeTests.Flatten(VerifyWalnutTetrisPauseGuard())));

    private static IEnumerator VerifyAlmanacScale()
    {
        yield return ReturnToTitle();
        var main = Object.FindObjectOfType<MainMenu>();
        main.EnterNormalMenu("AlmanacMenu");
        yield return Port41Round23FullParityTests.WaitFor(() => Object.FindObjectOfType<Almanac>() != null, "R104 AlmanacMenu opens");
        var almanac = Object.FindObjectOfType<Almanac>();
        almanac.PushMenuUp("AlmanacPlantMenu");
        yield return Port41Round23FullParityTests.WaitFor(() => Object.FindObjectOfType<AlmanacPlantMenu>() != null, "R104 AlmanacPlantMenu opens");
        var plantMenu = Object.FindObjectOfType<AlmanacPlantMenu>();
        float deadline = Time.realtimeSinceStartup + 2f;
        while (Time.realtimeSinceStartup < deadline && plantMenu.transform.localScale.x < 0.96f)
            yield return null;
        float settledScale = plantMenu.transform.localScale.x;
        Require(settledScale >= 0.96f,
            $"R104 AlmanacPlantMenu settles near 1.00x scale instead of shrinking on enter frame 0 (got {settledScale:F3}).");
        plantMenu.PopMenu();
        yield return null;
        almanac.PopMenu();
        yield return null;
        Debug.Log($"[R104 ALMANAC SCALE LIVE PASS] AlmanacPlantMenu settled cleanly at scale={settledScale:F3}.");
    }

    private static IEnumerator VerifyPortraitsInLiveMenus(Camera camera, Port41Round20TouchInput input)
    {
        yield return ReturnToTitle();
        bool prevAdv45 = GameAPP.advLevelCompleted[45];
        GameAPP.advLevelCompleted[45] = true;
        TravelBuffMenu travelMenu = null;
        try
        {
            var main = Object.FindObjectOfType<MainMenu>();
            main.EnterNormalMenu("GodShootingMenu");
            yield return Port41Round23FullParityTests.WaitFor(() => GameObject.Find("GodShootingMenu") != null,
                "R104 GodShootingMenu host opens");
            yield return null;
            var godHost = GameObject.Find("GodShootingMenu");
            var almanacBtn = godHost.transform.Find("GodAlmanac")?.GetComponent<UIButton>()?.HitGraphic
                ?? godHost.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GodAlmanac")?.GetComponent<Graphic>();
            Require(almanacBtn != null, "R104 GodShootingMenu exposes GodAlmanac button.");
            yield return Port41Round23FullParityTests.Tap(input, camera, almanacBtn);
            yield return Port41Round23FullParityTests.WaitFor(() =>
                Object.FindObjectOfType<GodShootingMenu>() != null
                && Object.FindObjectOfType<GodShootingMenu>().basePlantsContainer != null
                && Object.FindObjectOfType<GodShootingMenu>().basePlantsContainer.childCount > 1,
                "R104 GodShootingMenu populates base plants");
            var godMenu = Object.FindObjectOfType<GodShootingMenu>();
            var theCards = godMenu.basePlantsContainer.GetComponentsInChildren<TheCard>(true)
                .Where(c => c != null && c.gameObject.activeInHierarchy && c.icon != null && c.icon.enabled && c.icon.sprite != null)
                .ToArray();
            var distinctSprites = theCards.Select(c => c.icon.sprite).Distinct().Count();
            Require(theCards.Length >= 2 && distinctSprites >= 2,
                $"R104 GodShootingMenu binds distinct TheCard icons (count={theCards.Length}, distinct={distinctSprites}).");
            godMenu.PopMenu();
            yield return null;

            yield return ReturnToTitle();
            yield return Port41Round23FullParityTests.EnterBattle(LevelType.Advanture, 1, camera, input);
            UIResourcesLoader.Push<TravelBuffMenu>(UIType.TravelBuffMenu, out travelMenu);
            yield return null;
            Require(travelMenu != null && travelMenu.isActiveAndEnabled, "R104 TravelBuffMenu opens.");
            var optItem = new MultipleChoiceMenu3.Option
            {
                plant = PlantType.UltimateGatling,
                title = "R104 Buff Card",
                text = "R104 Buff Portrait",
                click = () => { }
            };
            typeof(MultipleChoiceMenu3.Option).GetField("buff",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                ?.SetValue(optItem, (AdvBuff)1);
            travelMenu.SetOptions(new[] { optItem });
            yield return null;
            var opts = travelMenu.GetComponentsInChildren<TravelBuffOptionButton>(false);
            Require(opts.Length >= 1, "R104 TravelBuffMenu displays buff option cards.");
            foreach (var opt in opts)
            {
                var imgs = opt.GetComponentsInChildren<Image>(true)
                    .Where(img => img != null && img.gameObject.activeInHierarchy && img.enabled && img.sprite != null
                        && (img.name == "Almanac portrait" || img.name == "PreviewImage" || img.name == "Icon"))
                    .ToArray();
                Require(imgs.Length >= 1, $"R104 TravelBuffOptionButton {opt.name} shows Canvas portrait.");
            }
        }
        finally
        {
            if (travelMenu != null && travelMenu.gameObject != null) travelMenu.PopMenu();
            GameAPP.advLevelCompleted[45] = prevAdv45;
        }
        yield return null;

        // Verify IZECard dynamic assignment refreshes icon
        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.IZ, 1);
        yield return Port41Round23FullParityTests.WaitFor(
            () => Object.FindObjectOfType<InGameUI_IZ>() != null && Board.Instance?.isIZ == true,
            "R104 IZ board enters");
        yield return null;
        var izUi = Object.FindObjectOfType<InGameUI_IZ>();
        var cardPrefab = Resources.Load<GameObject>("items/ZombieCard");
        Require(cardPrefab != null, "R104 items/ZombieCard prefab loads.");
        var coneGo = Object.Instantiate(cardPrefab, izUi.transform, false);
        var normalGo = Object.Instantiate(cardPrefab, izUi.transform, false);
        var coneCard = coneGo.GetComponent<IZECard>() ?? coneGo.AddComponent<IZECard>();
        var normalCard = normalGo.GetComponent<IZECard>() ?? normalGo.AddComponent<IZECard>();
        var setZombieType = typeof(IZECard).GetMethod("SetZombieType",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Require(setZombieType != null, "R104 IZECard.SetZombieType method present.");
        setZombieType.Invoke(coneCard, new object[] { ZombieType.ConeZombie });
        setZombieType.Invoke(normalCard, new object[] { ZombieType.NormalZombie });
        var coneIcon = coneCard.transform.Find("Icon")?.GetComponent<Image>();
        var normalIcon = normalCard.transform.Find("Icon")?.GetComponent<Image>();
        Require(coneIcon != null && coneIcon.sprite != null && normalIcon != null && normalIcon.sprite != null
            && coneIcon.sprite != normalIcon.sprite,
            $"R104 dynamic IZECard ConeZombie uses distinct portrait (cone={coneIcon?.sprite?.name}, normal={normalIcon?.sprite?.name}).");
        Debug.Log("[R104 PORTRAITS LIVE PASS] GodShootingMenu, TravelBuffMenu, and IZECard render real distinct Canvas portraits.");
    }

    private static IEnumerator VerifyBannerDismissOnPause(Camera camera, Port41Round20TouchInput input)
    {
        yield return ReturnToTitle();
        yield return Port41Round23FullParityTests.EnterBattle(LevelType.Advanture, 1, camera, input);
        yield return null;

        Require(InGameText.Instance != null, "R104 InGameText active.");
        InGameText.Instance.ShowText("R104 Gameplay Banner", 5f);
        yield return null;
        var label = InGameText.Instance.GetComponent<TMP_Text>();
        Require(label != null && label.enabled, "R104 gameplay banner initially visible during InGame.");

        Time.timeScale = 0f;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.Pause;
        yield return null;
        yield return null;
        Require(!label.enabled, "R104 gameplay InGameText banner auto-clears when entering Pause / Time.timeScale==0.");

        InGameText.Instance.ShowText("R104 Modal Feedback", 5f);
        yield return null;
        Require(label.enabled, "R104 intentional modal toast remains visible while paused.");
        Time.timeScale = 1f;
        Debug.Log("[R104 BANNER LIVE PASS] Gameplay InGameText clears on frozen/modal transitions without breaking modal toasts.");
    }

    private static IEnumerator VerifyWalnutTetrisPauseGuard()
    {
        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.Challenge, WalnutTetrisLevel.id);
        yield return Port41Round23FullParityTests.WaitFor(() => Board.Instance != null && Board.Instance.GetComponent<WalnutTetrisController>() != null,
            "R104 WalnutTetris opens");
        yield return null;

        var ctrl = Board.Instance.GetComponent<WalnutTetrisController>();
        Board.Instance.theSun = 50000;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.Pause;
        Time.timeScale = 0f;
        yield return null;

        bool bought = ctrl.TryPurchaseVictory();
        Require(!bought && Board.Instance.theSun == 50000 && !ctrl.HasWon,
            $"R104 WalnutTetris.TryPurchaseVictory blocked while paused (bought={bought}, sun={Board.Instance.theSun}).");
        Time.timeScale = 1f;
        Debug.Log("[R104 TETRIS GUARD LIVE PASS] WalnutTetris blocks TryPurchaseVictory while paused.");
    }

    private static IEnumerator ReturnToTitle()
    {
        Time.timeScale = 1f;
        UIMgr.EnterMainMenu();
        yield return null;
        yield return Port41Round23FullParityTests.WaitFor(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null,
            "R104 return to title");
    }
}
