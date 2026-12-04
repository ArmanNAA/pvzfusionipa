using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GameLevel;
using GameLevel.RogueShooting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Port41EngineeringTests;
using static Port41Round23FullParityTests;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static class Port41Round27LiveMenuPlayModeTests
{
    private static string ScreenshotDirectory => Environment.GetEnvironmentVariable("PORT41_E30_CAPTURE_ROOT")
        ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../Codex_Runs/R27_Screenshots"));

    public static IEnumerator RunLive() =>
        Port41Round22ModeTests.Flatten(RunGallery(27, ScreenshotDirectory, RunCampaign, includeParityScreens: false));

    private static IEnumerator RunCampaign(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        IEnumerator Steps(IEnumerator run) => Port41Round22ModeTests.Flatten(run);
        yield return Port41Round4PlayRunner.RunSuites(27,
            ("ExploreMenu, fusion & ExploreMakeMenu", Steps(VerifyExploreMenuFlow(camera, input, capture))),
            ("HotLevelMenu HoverGarden & RogueShooting_hellMode", Steps(VerifyHotLevelMenu(camera, input, capture))),
            ("TravelAdvanture strong Ultis, SkinLevel, Snow & TravelSurvival", Steps(VerifyCatalogAndTravelMenus(camera, input))),
            ("TowerMenu Lv19 & Tower Endless", Steps(VerifyTowerMenu(camera, input, capture))),
            ("EndlessShooting 14-card bank & NextRound", Steps(VerifyEndlessShootingFlow(camera, input, capture))),
            ("Challenge Mini-Games (Zuma, Bubble, Fruit, Grid, Brick, Chess, Loon)", Steps(VerifyChallengeMiniGames(camera, input, capture))),
            ("SurvivalMenu ReversalPool", Steps(VerifySurvivalReversalPool(camera, input, capture))),
            ("SeedLibrary SaveCardGroup & disk persistence", Steps(VerifySeedLibrarySaveCardGroup(camera, input, capture))),
            ("Colored Jigsaw pieces", Steps(VerifyColoredJigsaw(camera, capture))));
    }

    private static IEnumerator VerifyExploreMenuFlow(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        bool prevAdv45 = GameAPP.advLevelCompleted[45];
        GameAPP.advLevelCompleted[45] = true;
        try
        {
            yield return ReturnToTitle();
            var title = Object.FindObjectOfType<MainMenu>();
            yield return WaitFor(() => Port41Round29MenuTests.TitleIsIdle(title), "R27 title settles");
            var recipeBtn = title.transform.Find("Grave/RecipeLevel/Enter")?.GetComponent<Graphic>()
                ?? FindControlGraphic(title.gameObject, "Enter");
        Require(recipeBtn != null, "R27 MainMenu exposes Grave/RecipeLevel/Enter for ExploreMenu.");
        yield return Tap(input, camera, recipeBtn);
        yield return WaitFor(() => Object.FindObjectOfType<ExploreMenu>() != null, "RecipeLevel opens ExploreMenu");
        yield return null;
        Require(Object.FindObjectOfType<M12LevelBrowser>() == null, "R27 RecipeLevel opens ExploreMenu instead of M12LevelBrowser.");

        var explore = Object.FindObjectOfType<ExploreMenu>();
        yield return null;
        Require(explore.UpperScene == SceneType.Day && explore.LowerScene == SceneType.Night,
            "R27 ExploreMenu initializes on Day / Night.");
        Require(explore.upperWindows.Count == 6 && explore.lowerWindows.Count == 6,
            $"R27 ExploreMenu populates 6 Day & 6 Night slots ({explore.upperWindows.Count}/{explore.lowerWindows.Count}).");

        yield return Tap(input, camera, explore.upperWindows[0].HitGraphic);
        var fusedWin = explore.lowerWindows[0];
        Require(!fusedWin.basicPlant && fusedWin.selfType == 6 && fusedWin.targetType == (PlantType)1018 && !fusedWin.disabled,
            $"R27 Peashooter + SmallPuff displays target 1018 cleanly (target={fusedWin.targetType}, basic={fusedWin.basicPlant}, disabled={fusedWin.disabled}).");
        capture("r27-explore-menu-fusion");

        // Test EditMode -> ExploreMakeMenu -> AlmanacPlantMenu selection stays open & returns selection
        var editBtn = FindControlGraphic(explore.gameObject, "EditMode");
        Require(editBtn != null, "R27 ExploreMenu exposes EditMode toggle.");
        yield return Tap(input, camera, editBtn);
        yield return Tap(input, camera, fusedWin.HitGraphic);
        yield return WaitFor(() => Object.FindObjectOfType<ExploreMakeMenu>() != null, "EditMode opens ExploreMakeMenu");
        yield return null;
        var make = Object.FindObjectOfType<ExploreMakeMenu>();
        Require(make.thePlantType == (PlantType)1018, $"R27 ExploreMakeMenu tracks fused plant 1018 (got {make.thePlantType}).");
        var sceneTab = FindControlGraphic(make.gameObject, "SecneSetting");
        Require(sceneTab != null, "R27 ExploreMakeMenu exposes SecneSetting tab.");
        yield return Tap(input, camera, sceneTab);
        yield return null;
        var selectPlant = FindControlGraphic(make.gameObject, "SelectPlant");
        Require(selectPlant != null, "R27 ExploreMakeMenu exposes SelectPlant.");
        yield return Tap(input, camera, selectPlant);
        yield return WaitFor(() => Object.FindObjectOfType<AlmanacPlantMenu>() != null, "ExploreMakeMenu pushes AlmanacPlantMenu");
        var almanac = Object.FindObjectOfType<AlmanacPlantMenu>();
        yield return null;
        Require(almanac != null && almanac.isActiveAndEnabled && UIModalInput.CanReceive(almanac),
            "R27 AlmanacPlantMenu stays open for plant selection instead of popping immediately.");
        var cherryTile = almanac.GetComponentsInChildren<AlmanacCardUI>(true)
            .FirstOrDefault(card => card != null && card.gameObject.activeInHierarchy && card.PlantType == PlantType.CherryBomb);
        var cherryGraphic = cherryTile != null ? cherryTile.GetComponent<Graphic>() : null;
        Require(cherryTile != null && cherryGraphic != null,
            "R27 AlmanacPlantMenu exposes playable 樱桃炸弹 card.");
        yield return Tap(input, camera, cherryGraphic);
        yield return WaitFor(() => Object.FindObjectOfType<AlmanacPlantMenu>() == null,
            "AlmanacPlantMenu closes after returning selected plant");
        Require(make.selectedPlantType == PlantType.CherryBomb,
            $"R27 Almanac selection updates ExploreMakeMenu.selectedPlantType (got {make.selectedPlantType}).");
        yield return null;
        make.PopMenu();
        yield return null;

        // Turn EditMode back off, cycle & ResetWindows
        yield return Tap(input, camera, FindControlGraphic(explore.gameObject, "EditMode"));
        explore.SwitchUpperScene();
        Require(explore.UpperScene == SceneType.Night, "R27 SwitchUpperScene advances scene.");
        explore.ResetWindows();
        yield return null;
        Require(explore.UpperScene == SceneType.Day && explore.LowerScene == SceneType.Night,
            "R27 ResetWindows restores Day / Night.");

        // Check bottom hint captions do not clip or overlap parent buttons
        var randHint = explore.transform.Find("RandomLevel/Text (TMP)") as RectTransform;
        var editHint = explore.transform.Find("EditMode/Text (TMP)") as RectTransform;
        var randBtnRt = explore.transform.Find("RandomLevel") as RectTransform;
        var editBtnRt = explore.transform.Find("EditMode") as RectTransform;
        Require(randHint != null && editHint != null && randBtnRt != null && editBtnRt != null
            && randHint.rect.height >= 30f && editHint.rect.height >= 30f,
            "R27 ExploreMenu bottom subcaptions have >= 30px height and valid rects.");
        Rect randBtnBounds = WorldScreenRect(randBtnRt, camera);
        Rect editBtnBounds = WorldScreenRect(editBtnRt, camera);
        Rect randHintBounds = WorldScreenRect(randHint, camera);
        Rect editHintBounds = WorldScreenRect(editHint, camera);
        Rect camRect = camera.pixelRect;
        Require(randHintBounds.yMin >= camRect.yMin && editHintBounds.yMin >= camRect.yMin,
            $"R27 ExploreMenu bottom captions must stay inside camera viewport (cam={camRect}, rand={randHintBounds}, edit={editHintBounds}).");
        Require(!randBtnBounds.Overlaps(randHintBounds) && !editBtnBounds.Overlaps(editHintBounds)
            && !randHintBounds.Overlaps(editHintBounds),
            $"R27 ExploreMenu bottom captions do not overlap buttons or each other (randHint={randHintBounds}, editHint={editHintBounds}).");

        yield return Tap(input, camera, explore.upperWindows[0].HitGraphic);
        yield return Tap(input, camera, explore.lowerWindows[0].HitGraphic);
        yield return FinishSelectionOrWaitInGame(LevelType.Explore, 1018, camera, input);
        Require(Board.Instance != null && LevelManager.TryGetLevelData(LevelType.Explore, 1018, out _),
            "R27 clicking fused Explore slot launches Explore level 1018 battle.");
        string exHudTitle = GetActiveLevelName(InGameUIMgr.Instance);
        Require(exHudTitle.StartsWith("探索模式：") && !exHudTitle.Contains("冒险模式"),
            $"R27 Explore 1018 HUD displays 探索模式：..., got '{exHudTitle}'.");
            capture("r27-explore-level-battle");
            yield return ReturnToTitle();
        }
        finally
        {
            GameAPP.advLevelCompleted[45] = prevAdv45;
        }
    }

    private static IEnumerator VerifyHotLevelMenu(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        bool prevAdv45 = GameAPP.advLevelCompleted[45];
        GameAPP.advLevelCompleted[45] = true;
        try
        {
            yield return ReturnToTitle();
            var title = Object.FindObjectOfType<MainMenu>();
            yield return WaitFor(() => Port41Round29MenuTests.TitleIsIdle(title), "R27 title settles before HotLevel");
            var hotBtn = FindControlGraphic(title.gameObject, "HotLevel");
            Require(hotBtn != null, "R27 MainMenu exposes HotLevel button.");
            yield return Tap(input, camera, hotBtn);
            yield return WaitFor(() => GameObject.Find("HotLevelMenu") != null, "HotLevelMenu opens");
            var hot = GameObject.Find("HotLevelMenu");
            var hoverBtn = FindLevelButtonGraphic(hot.transform, (int)LevelType.Survival, (int)SurvivalLevel.HoverGarden);
            Require(hoverBtn != null, "R27 HotLevelMenu exposes HoverGarden (3,41).");
            yield return Tap(input, camera, hoverBtn);
            yield return FinishSelectionOrWaitInGame(LevelType.Survival, 41, camera, input);
            Require(Board.Instance != null && GameAPP.theBoardType == 3 && GameAPP.theBoardLevel == 41,
                "R27 HoverGarden (3,41) launches real board from HotLevelMenu.");
            string hoverTitle = GetActiveLevelName(InGameUIMgr.Instance);
            Require(hoverTitle == "生存模式：超级叠叠乐",
                $"R27 HoverGarden HUD displays 生存模式：超级叠叠乐, got '{hoverTitle}'.");
            capture("r27-hotlevel-hovergarden");
            yield return ReturnToTitle();

            title = Object.FindObjectOfType<MainMenu>();
            yield return WaitFor(() => Port41Round29MenuTests.TitleIsIdle(title), "R27 title settles before RogueShooting_hellMode");
            yield return Tap(input, camera, FindControlGraphic(title.gameObject, "HotLevel"));
            yield return WaitFor(() => GameObject.Find("HotLevelMenu") != null, "HotLevelMenu opens for RogueShooting_hellMode");
            hot = GameObject.Find("HotLevelMenu");
            var hellBtn = FindLevelButtonGraphic(hot.transform, (int)LevelType.Challenge, 194);
            Require(hellBtn != null, "R27 HotLevelMenu exposes RogueShooting_hellMode (1,194).");
            yield return Tap(input, camera, hellBtn);
            yield return FinishSelectionOrWaitInGame(LevelType.Challenge, 194, camera, input);
            Require(Board.Instance != null && ShootingManager.Instance != null
                && ShootingManager.Instance.hellMode && ShootingManager.Instance.difficulty == 3,
                $"R27 RogueShooting_hellMode enables hellMode & difficulty=3 (hell={ShootingManager.Instance?.hellMode}, diff={ShootingManager.Instance?.difficulty}).");
            yield return ReturnToTitle();
        }
        finally
        {
            GameAPP.advLevelCompleted[45] = prevAdv45;
        }
    }

    private static IEnumerator VerifyCatalogAndTravelMenus(Camera camera, Port41Round20TouchInput input)
    {
        // 1. TravelAdvanture Strong Ultis (5, 1000)
        yield return ReturnToTitle();
        Object.FindObjectOfType<MainMenu>().PushMenuUp("TravelAdvantureMenu");
        yield return WaitFor(() => Object.FindObjectOfType<TravelAdvantureMenu>() != null, "TravelAdvantureMenu opens");
        var taMenu = Object.FindObjectOfType<TravelAdvantureMenu>();
        taMenu.LookUlti();
        yield return null;
        string strong1000Name = ((TravelAdvanture)1000).ToString();
        var strongBtn = FindCustomEnterGraphic(taMenu.transform, strong1000Name);
        Require(strongBtn != null, "R27 TravelAdvantureMenu generates Strong Ulti (5,1000).");
        yield return Tap(input, camera, strongBtn);
        yield return FinishSelectionOrWaitInGame(LevelType.TravelAdvanture, 1000, camera, input);
        Require(Board.Instance != null && GameAPP.theBoardType == 5 && GameAPP.theBoardLevel == 1000,
            "R27 TravelAdvanture (5,1000) enters live battle.");
        yield return ReturnToTitle();

        // 2. SkinLevel (6, 1) on TravelChallengeMenu
        Object.FindObjectOfType<MainMenu>().PushMenuUp("TravelChallengeMenu");
        yield return WaitFor(() => GameObject.Find("TravelChallengeMenu") != null, "TravelChallengeMenu opens");
        yield return null;
        var skinMenu = GameObject.Find("TravelChallengeMenu");
        var skin1Btn = FindLevelButtonGraphic(skinMenu.transform, (int)LevelType.SkinLevel, 1);
        Require(skin1Btn != null, "R27 TravelChallengeMenu exposes SkinLevel (6,1).");
        yield return Tap(input, camera, skin1Btn);
        yield return FinishSelectionOrWaitInGame(LevelType.SkinLevel, 1, camera, input);
        Require(Board.Instance != null && GameAPP.theBoardType == 6 && GameAPP.theBoardLevel == 1,
            "R27 SkinLevel (6,1) UltimateGatling launches cleanly.");
        yield return ReturnToTitle();

        // 3. ChallengeMenu Snow (8, 1) -> NewAdvanture Snow
        Object.FindObjectOfType<MainMenu>().PushMenuUp("ChallengeMenu");
        yield return WaitFor(() => GameObject.Find("ChallengeMenu") != null, "ChallengeMenu opens for Snow 8,1");
        yield return null;
        var chMenu = GameObject.Find("ChallengeMenu");
        var newAdvCat = chMenu.GetComponentsInChildren<FirstBtns>(true)
            .FirstOrDefault(fb => fb != null && fb.gameObject.activeInHierarchy
                && fb.pageToOpen != null && fb.pageToOpen.name == "PageNewAdvantureLevel");
        UIButton newAdvUi = null;
        Require(newAdvCat != null && newAdvCat.TryGetComponent(out newAdvUi) && newAdvUi.HitGraphic != null,
            "R27 ChallengeMenu exposes PageNewAdvantureLevel category button.");
        yield return Tap(input, camera, newAdvUi.HitGraphic);
        yield return null;
        var snow1Btn = FindLevelButtonGraphic(chMenu.transform, (int)LevelType.NewAdvanture, 1);
        Require(snow1Btn != null, "R27 ChallengeMenu exposes SnowAdvanture (8,1).");
        yield return Tap(input, camera, snow1Btn);
        yield return FinishSelectionOrWaitInGame(LevelType.NewAdvanture, 1, camera, input);
        Require(Board.Instance != null && GameAPP.theBoardType == 8 && GameAPP.theBoardLevel == 1
            && Board.Instance.SceneLayout.Type == SceneType.Snow,
            $"R27 NewAdvanture (8,1) launches real Snow level (scene={Board.Instance?.SceneLayout?.Type}).");
        yield return ReturnToTitle();

        // 4. Travel Survival round >= 10 + randomTravel (3, 25)
        UIMgr.EnterTravelGame((int)LevelType.Survival, 8, 10);
        yield return FinishSelectionOrWaitInGame(LevelType.Survival, 8, camera, input);
        Require(Board.Instance != null && Board.Instance.isTravel && Board.Instance.boardTag.enableTravelBuff
            && Board.Instance.theCurrentSurvivalRound == 10,
            "R27 Travel Survival round >= 10 resolves cleanly without out-of-range failure.");
        yield return ReturnToTitle();

        UIMgr.EnterGame((int)LevelType.Survival, 25);
        yield return FinishSelectionOrWaitInGame(LevelType.Survival, 25, camera, input);
        Require(Board.Instance != null && Board.Instance.isTravel && Board.Instance.boardTag.randomTravel,
            "R27 Travel Survival (3,25) randomTravel launches cleanly.");
        yield return ReturnToTitle();

        // 5. Classic Adventure (0,30) Fog/NightPool and (0,40) Roof + LightShadow (1,141)
        UIMgr.EnterGame((int)LevelType.Advanture, 30);
        yield return FinishSelectionOrWaitInGame(LevelType.Advanture, 30, camera, input);
        Require(Board.Instance != null && Board.Instance.SceneLayout != null
            && Board.Instance.SceneLayout.Type == SceneType.NightPool,
            $"R27 Adventure (0,30) routes to NightPool (got {Board.Instance?.SceneLayout?.Type}).");
        yield return ReturnToTitle();

        UIMgr.EnterGame((int)LevelType.Advanture, 40);
        yield return FinishSelectionOrWaitInGame(LevelType.Advanture, 40, camera, input);
        Require(Board.Instance != null && Board.Instance.SceneLayout != null
            && Board.Instance.SceneLayout.Type == SceneType.Roof,
            $"R27 Adventure (0,40) routes to Roof (got {Board.Instance?.SceneLayout?.Type}).");
        yield return ReturnToTitle();

        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.LightShadow);
        yield return FinishSelectionOrWaitInGame(LevelType.Challenge, (int)ChallengeLevel.LightShadow, camera, input);
        Require(Board.Instance != null && Board.Instance.boardTag.lightShadow
            && Board.Instance.GetComponent<LightShadowManager>() != null
            && GetActiveLevelName(InGameUIMgr.Instance) == "光影交错",
            "R27 LightShadow (1,141) sets lightShadow flag, attaches LightShadowManager, and displays 光影交错.");
        yield return ReturnToTitle();
    }

    private static IEnumerator VerifyTowerMenu(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        string directory = Port41VerificationPaths.Scratch("port41-r27-tower-" + Guid.NewGuid().ToString("N"));
        using var profile = EvolutionSaveProfiles.UseTestDirectory(directory);
        try
        {
            Require(EvolutionModeSaves.Current.SaveTower(new TowerData { towerLevel = 19 }),
                "R27 the isolated Tower profile has reached level 19.");
            yield return VerifyTowerCampaignAndEndless(camera, input, capture);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    private static IEnumerator VerifyTowerCampaignAndEndless(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        Object.FindObjectOfType<MainMenu>().PushMenuUp("TowerMenu");
        yield return WaitFor(() => GameObject.Find("TowerMenu") != null, "TowerMenu opens");
        var tower = GameObject.Find("TowerMenu");
        yield return null;
        var advEnter = FindControlGraphic(tower, "Advanture");
        if (advEnter != null && GameObject.Find("PageAdvantureLevel")?.activeInHierarchy != true)
            yield return Tap(input, camera, advEnter);
        var nextBtn = FindControlGraphic(tower, "Nextpage") ?? FindControlGraphic(tower, "NextPage");
        Require(nextBtn != null, "R27 TowerMenu exposes Nextpage.");
        yield return Tap(input, camera, nextBtn);
        yield return null;
        var lv19Btn = FindLevelButtonGraphic(tower.transform, (int)LevelType.TowerLevel, 19);
        Require(lv19Btn != null, "R27 TowerMenu Page 2 exposes Lv19 (9,19).");
        capture("r27-tower-menu-level19");

        yield return Tap(input, camera, lv19Btn);
        yield return FinishSelectionOrWaitInGame(LevelType.TowerLevel, 19, camera, input);
        Require(Board.Instance != null && GameAPP.theBoardType == 9 && GameAPP.theBoardLevel == 19
            && Board.Instance.isTowerDefense && Board.Instance.boardTag.isTowerDefence
            && TowerManager.Instance != null && !Board.Instance.isNight && Board.Instance.roadNum == 7
            && Board.Instance.roadType.Length == 7 && Board.Instance.roadType[3] == 1,
            "R27 TowerLevel 19 launches 7-row Pool tower map with resized roadType[3]=1 and boardTag.isTowerDefence.");
        string t19HudTitle = GetActiveLevelName(InGameUIMgr.Instance);
        Require(t19HudTitle == "塔防模式：第19关", $"R27 Tower 19 HUD displays 塔防模式：第19关, got '{t19HudTitle}'.");
        Board.Instance.newZombieWaveCountDown = 0f;
        yield return WaitFor(() => Board.Instance != null && Board.Instance.theWave >= 1
            && Board.Instance.zombieArray.Any(z => z != null),
            "R27 TowerLevel 19 Wave 1 spawns live zombies cleanly without IndexOutOfRangeException");
        var spawnedZ = Board.Instance.zombieArray.FirstOrDefault(z => z != null)?.GetComponent<Zombie>();
        Require(spawnedZ != null && (spawnedZ.theZombieRow == 1 || spawnedZ.theZombieRow == 3),
            $"R27 TowerLevel 19 zombie spawns on valid Tower 19 path row (1 or 3), got {spawnedZ?.theZombieRow}.");
        yield return ReturnToTitle();

        // Tower Endless 31 (Day) & 32 (Night)
        UIMgr.EnterGame((int)LevelType.Survival, 31);
        yield return FinishSelectionOrWaitInGame(LevelType.Survival, 31, camera, input);
        Require(Board.Instance != null && Board.Instance.isTowerDefense && Board.Instance.isEndless && !Board.Instance.isNight
            && TowerManager.Instance != null && TowerManager.Instance.musicType == (MusicType)2,
            $"R27 Tower Endless (3,31) enters Day Tower Endless with musicType=2 (got {TowerManager.Instance?.musicType}).");
        yield return ReturnToTitle();

        UIMgr.EnterGame((int)LevelType.Survival, 32);
        yield return FinishSelectionOrWaitInGame(LevelType.Survival, 32, camera, input);
        Require(Board.Instance != null && Board.Instance.isTowerDefense && Board.Instance.isEndless && Board.Instance.isNight,
            "R27 Tower Endless (3,32) enters Night Tower Endless.");
        yield return ReturnToTitle();
    }

    private static IEnumerator VerifyEndlessShootingFlow(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.EndlessShooting);
        yield return WaitFor(() => Board.Instance != null && InGameUIMgr.Instance != null
            && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
            "EndlessShooting (1,149) skips manual card picker into battle");
        yield return null;
        var es = EndlessShooting.Instance;
        var hud = InGameUIMgr.Instance;
        Require(es != null && es.cardOnBank.Count == 14
            && es.cardOnBank[12] == PlantType.Present && es.cardOnBank[13] == PlantType.LilyPad,
            $"R27 EndlessShooting prepares 14 cards ending with Present & LilyPad (count={es?.cardOnBank?.Count}).");
        int bankCount = hud.cardOnBank.Count(go => go != null && go.GetComponent<CardUI>() != null);
        Require(bankCount == 14, $"R27 EndlessShooting populates all 14 seed bank slots (got {bankCount}).");
        capture("r27-endless-shooting-bank");

        // Trigger StartNextRound() -> reroll cards, persist SurvivalData, increment round, auto-enter InGame again
        typeof(Board).GetMethod("StartNextRound", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.Invoke(Board.Instance, null);
        yield return WaitFor(() => Board.Instance != null && Board.Instance.theCurrentSurvivalRound == 2
            && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
            "EndlessShooting StartNextRound advances to round 2 and re-enters battle");
        yield return null;
        Require(EndlessShooting.Instance != null && EndlessShooting.Instance.cardOnBank.Count == 14,
            "R27 EndlessShooting rerolls 14 cards on StartNextRound.");
        var saved = SaveInfo.Instance?.GetSurvivalData(149);
        Require(saved != null && saved.cardOnBank != null && saved.cardOnBank.Count == 14,
            "R27 EndlessShooting persists cardOnBank via SaveInfo on StartNextRound.");
        yield return ReturnToTitle();

        // Also check Survival UltimateEndless (3,22)
        UIMgr.EnterGame((int)LevelType.Survival, (int)SurvivalLevel.UltimateEndless);
        yield return WaitFor(() => Board.Instance != null && InGameUIMgr.Instance != null
            && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
            "UltimateEndless (3,22) skips manual card picker into battle");
        Require(Board.Instance.isEndless && Board.Instance.boardTag.ultimateEndless
            && EndlessShooting.Instance != null && EndlessShooting.Instance.cardOnBank.Count == 14,
            "R27 Survival UltimateEndless (3,22) uses EndlessShooting 14-card deck.");
        yield return ReturnToTitle();
    }

    private static IEnumerator VerifyChallengeMiniGames(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        // ZumaGame (1, 63)
        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.ZumaGame);
        yield return WaitFor(() => Object.FindObjectOfType<ZumaShooter>() != null, "ZumaGame (1,63) opens Zuma shooter");
        yield return null;
        Require(GameAPP.theBoardType == 1 && GameAPP.theBoardLevel == 63,
            $"R27 ZumaGame preserves (1,63) (got {GameAPP.theBoardType},{GameAPP.theBoardLevel}).");
        capture("r27-challenge-zuma");
        yield return ReturnToTitle();

        // BubbleGame (1, 166)
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.BubbleGame);
        yield return WaitFor(() => Board.Instance != null && Board.Instance.SceneLayout.Type == SceneType.Day_bubble
            && Object.FindObjectOfType<BubbleGameManager>() != null, "BubbleGame (1,166) opens Day_bubble board");
        yield return null;
        Require(Board.Instance.boardTag.isBubbleGame && GameAPP.theBoardType == 1 && GameAPP.theBoardLevel == 166,
            "R27 BubbleGame sets isBubbleGame and preserves (1,166).");
        capture("r27-challenge-bubble");
        yield return ReturnToTitle();

        // FruitNinjia (1, 139) & FruitNinjia2 (1, 143)
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.FruitNinjia);
        yield return WaitFor(() => Board.Instance != null && Object.FindObjectOfType<FruitBlade>() != null, "FruitNinjia (1,139) opens blade");
        yield return ReturnToTitle();

        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.FruitNinjia2);
        yield return WaitFor(() => Board.Instance != null && Board.Instance.boardTag.isFruitNinjia2 && Object.FindObjectOfType<FruitBlade>() != null,
            "FruitNinjia2 (1,143) opens blade with isFruitNinjia2");
        yield return ReturnToTitle();

        // Grid Mini-Games (100, 165, 135, 127)
        foreach (var level in new[]
        {
            ChallengeLevel.Bejeweled,
            ChallengeLevel.Bejeweled2,
            ChallengeLevel.Game2048,
            ChallengeLevel.Snake
        })
        {
            UIMgr.EnterGame((int)LevelType.Challenge, (int)level);
            yield return WaitFor(() => Board.Instance != null && (
                Object.FindObjectOfType<BejeweledManager>() != null ||
                Object.FindObjectOfType<Game2048Manager>() != null ||
                Object.FindObjectOfType<SnakeManager>() != null),
                $"Challenge {(int)level} launches native grid board");
            Require(GameAPP.theBoardType == 1 && GameAPP.theBoardLevel == (int)level,
                $"R27 Grid {(int)level} preserves board level.");
            yield return ReturnToTitle();
        }

        // BrickBall (1, 156)
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.BrickBall);
        yield return WaitFor(() => Board.Instance?.GetComponent<BrickManager>() != null
            && Object.FindObjectOfType<BallLauncher>() != null, "BrickBall (1,156) opens BrickManager & BallLauncher");
        yield return ReturnToTitle();

        // Chess (1, 131)
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.Chess);
        yield return WaitFor(() => Board.Instance?.GetComponent<ChessManager>() != null
            && Board.Instance.SceneLayout.Type == SceneType.Chess, "Chess (1,131) opens Chess board");
        yield return ReturnToTitle();

        // LoonGame (1, 142)
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.LoonGame);
        yield return FinishSelectionOrWaitInGame(LevelType.Challenge, (int)ChallengeLevel.LoonGame, camera, input);
        Require(Board.Instance != null && Board.Instance.boardTag.isLoonGame && LoonManager.Instance != null,
            "R27 LoonGame (1,142) launches Loon board with launch line.");
        yield return ReturnToTitle();
    }

    private static IEnumerator VerifySurvivalReversalPool(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        Object.FindObjectOfType<MainMenu>().PushMenuUp("SurvivalMenu");
        yield return WaitFor(() => GameObject.Find("SurvivalMenu") != null, "SurvivalMenu opens");
        yield return null;
        var surv = GameObject.Find("SurvivalMenu");
        var revBtn = FindLevelButtonGraphic(surv.transform, (int)LevelType.Survival, 27);
        Require(revBtn != null, "R27 SurvivalMenu exposes EndlessReversePool (3,27).");
        yield return Tap(input, camera, revBtn);
        yield return FinishSelectionOrWaitInGame(LevelType.Survival, 27, camera, input);
        Require(Board.Instance != null && Board.Instance.isEndless
            && Board.Instance.SceneLayout.Type == SceneType.ReversalPool,
            $"R27 EndlessReversePool (3,27) launches endless ReversalPool (scene={Board.Instance?.SceneLayout?.Type}).");
        string revHudTitle = GetActiveLevelName(InGameUIMgr.Instance);
        Require(revHudTitle == "生存模式：反转泳池（无尽）",
            $"R27 EndlessReversePool HUD displays 生存模式：反转泳池（无尽）, got '{revHudTitle}'.");
        capture("r27-survival-reversal-pool");
        yield return ReturnToTitle();
    }

    private static IEnumerator VerifySeedLibrarySaveCardGroup(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        GameAPP.config ??= new GameConfig();
        GameAPP.config.EnsureDefaults();
        GameAPP.config.savedCardGroups.Clear();
        SaveInfo.Instance?.SavePlayerData();

        try
        {
            UIMgr.EnterGame((int)LevelType.Advanture, 1);
            yield return WaitFor(() => Board.Instance != null && InGameUIMgr.Instance != null
                && GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting,
                "Advanture 1 reaches card Selecting phase");
            var hud = InGameUIMgr.Instance;
            yield return null;
            var saveGraphic = FindControlGraphic(hud.gameObject, "SaveCardGroup");
            Require(saveGraphic != null && saveGraphic.isActiveAndEnabled,
                "R27 InGameUIMgr exposes active CustomCards/SaveCardGroup.");

            // 0-card guard
            yield return Tap(input, camera, saveGraphic);
            Require(GameAPP.config.savedCardGroups.Count == 0,
                "R27 SaveCardGroup with 0 selected cards does not create empty group.");

            // Select 3 distinct cards and save via live tap
            Require(hud.CreateAndAddCard((int)PlantType.Peashooter, quick: true) != null
                && hud.CreateAndAddCard((int)PlantType.SunFlower, quick: true) != null
                && hud.CreateAndAddCard((int)PlantType.CherryBomb, quick: true) != null,
                "R27 selects 3 starter packets onto bank.");
            yield return null;
            yield return Tap(input, camera, saveGraphic);
            Require(GameAPP.config.savedCardGroups.Count == 1
                && GameAPP.config.savedCardGroups[0].name == "卡组1"
                && GameAPP.config.savedCardGroups[0].savedCards.Count == 3,
                "R27 tapping SaveCardGroup saves 3-card 卡组1.");
            yield return null;

            var layout = InGameUI.Instance?.selectCardGroupLayout;
            Require(layout != null, "R27 InGameUI exposes selectCardGroupLayout.");
            var groupBtn = layout.GetComponentsInChildren<UIButton>(true)
                .FirstOrDefault(btn => btn != null && btn.name == "卡组1");
            Require(groupBtn != null && groupBtn.isActiveAndEnabled && groupBtn.transform.Find("Remove")?.gameObject.activeInHierarchy == true,
                "R27 saved group creates authored 卡组1 button with Remove child.");
            if (InGameText.Instance != null && InGameText.Instance.transform is RectTransform textRt
                && layout.transform is RectTransform customRt
                && groupBtn.transform is RectTransform groupRt)
            {
                Rect textBounds = WorldScreenRect(textRt, camera);
                Rect customBounds = WorldScreenRect(customRt, camera);
                Rect groupBounds = WorldScreenRect(groupRt, camera);
                Require(!textBounds.Overlaps(customBounds) && !textBounds.Overlaps(groupBounds),
                    $"R27 InGameText confirmation toast does not overlap CustomCards or 卡组1 (text={textBounds}, custom={customBounds}, group={groupBounds}).");
            }
            capture("r27-seedlibrary-saved-group");

            // Clear bank, tap 卡组1 to restore 3 cards
            foreach (var go in hud.cardOnBank.ToArray())
                if (go != null) hud.RemoveCardFromBank(go);
            Require(hud.cardOnBank.Count(go => go != null) == 0, "R27 cleared bank before deck load.");
            yield return Tap(input, camera, groupBtn.HitGraphic);
            var restored = hud.cardOnBank.Where(go => go != null).Select(go => go.GetComponent<CardUI>()?.theSeedType ?? -1).ToArray();
            Require(restored.Length == 3 && restored[0] == 0 && restored[1] == 1 && restored[2] == 2,
                $"R27 tapping 卡组1 restores 3 cards cleanly (got [{string.Join(",", restored)}]).");

            // Also verify normal + extra pair of the SAME PlantType saves and restores both without clobbering
            foreach (var go in hud.cardOnBank.ToArray())
                if (go != null) hud.RemoveCardFromBank(go);
            var normalPea = hud.CreateAndAddCard((int)PlantType.Peashooter, quick: true, reuseExisting: false);
            normalPea.isExtra = false;
            var extraPea = hud.CreateAndAddCard((int)PlantType.Peashooter, quick: true, reuseExisting: false);
            extraPea.isExtra = true;
            yield return null;
            yield return Tap(input, camera, saveGraphic);
            var group2Btn = layout.GetComponentsInChildren<UIButton>(true)
                .FirstOrDefault(btn => btn != null && btn.name == "卡组2");
            Require(group2Btn != null, "R27 saved 卡组2 with duplicate PlantType normal+extra.");
            foreach (var go in hud.cardOnBank.ToArray())
                if (go != null) hud.RemoveCardFromBank(go);
            yield return Tap(input, camera, group2Btn.HitGraphic);
            var restoredCards = hud.cardOnBank.Where(go => go != null).Select(go => go.GetComponent<CardUI>()).ToArray();
            Require(restoredCards.Length == 2
                && restoredCards[0].theSeedType == (int)PlantType.Peashooter && !restoredCards[0].isExtra
                && restoredCards[1].theSeedType == (int)PlantType.Peashooter && restoredCards[1].isExtra,
                $"R27 restoring normal+extra same PlantType preserves both cards cleanly (count={restoredCards.Length}).");
            var remove2 = group2Btn.transform.Find("Remove")?.GetComponent<UIButton>();
            if (remove2 != null && remove2.HitGraphic != null)
                yield return Tap(input, camera, remove2.HitGraphic);
            foreach (var go in hud.cardOnBank.ToArray())
                if (go != null) hud.RemoveCardFromBank(go);

            // Re-enter Advanture 1 fresh -> verifies disk persistence reloaded automatically into SeedLibrary
            yield return ReturnToTitle();
            UIMgr.EnterGame((int)LevelType.Advanture, 1);
            yield return WaitFor(() => Board.Instance != null && InGameUIMgr.Instance != null
                && GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting,
                "Re-entering Advanture 1 reaches card Selecting phase");
            yield return null;
            layout = InGameUI.Instance?.selectCardGroupLayout;
            var reloadedBtn = layout != null
                ? layout.GetComponentsInChildren<UIButton>(true).FirstOrDefault(btn => btn != null && btn.name == "卡组1")
                : null;
            Require(reloadedBtn != null, "R27 saved 卡组1 persists across scenes and SaveInfo reload.");

            // Test 9-group cap
            hud = InGameUIMgr.Instance;
            hud.CreateAndAddCard((int)PlantType.Peashooter, quick: true);
            while (GameAPP.config.savedCardGroups.Count < 9)
                SeedLibrary.Instance.SaveCardGroup();
            Require(GameAPP.config.savedCardGroups.Count == 9, "R27 allows up to 9 saved card groups.");
            SeedLibrary.Instance.SaveCardGroup();
            Require(GameAPP.config.savedCardGroups.Count == 9, "R27 enforces 9 saved card groups cap.");

            // Test Remove button tap
            var removeUi = reloadedBtn.transform.Find("Remove")?.GetComponent<UIButton>();
            Require(removeUi != null && removeUi.HitGraphic != null, "R27 reloaded group exposes Remove UIButton.");
            yield return Tap(input, camera, removeUi.HitGraphic);
            Require(GameAPP.config.savedCardGroups.Count == 8,
                $"R27 Remove button removes saved group (count={GameAPP.config.savedCardGroups.Count}).");
        }
        finally
        {
            GameAPP.config.savedCardGroups.Clear();
            SaveInfo.Instance?.SavePlayerData();
        }
        yield return ReturnToTitle();
    }

    private static IEnumerator VerifyColoredJigsaw(Camera camera, Action<string> capture)
    {
        yield return ReturnToTitle();
        var title = Object.FindObjectOfType<MainMenu>();
        Require(M16ModeMenuEntry.TryLaunch(title, M16ModeMenuEntry.Mode.Jigsaw, out var close, out var err),
            $"R27 Jigsaw launches cleanly: {err}");
        try
        {
            yield return WaitFor(() => JigsawManager.Instance != null && JigsawManager.Instance.jigsawClips.Count >= 2,
                "JigsawManager spawns JigsawClips");
            yield return null;
            var clips = JigsawManager.Instance.jigsawClips.Where(c => c != null && c.r != null).ToArray();
            Require(clips.Length >= 2, "R27 Jigsaw has live colored SpriteRenderer clips.");
            foreach (var c in clips)
            {
                Color expected = JigsawManager.GetJigColor(c.jigsawType);
                Require(c.r.color == expected && c.r.color != Color.white,
                    $"R27 JigsawClip ({c.jigsawType}) expected tinted color {expected}, got {c.r.color}.");
            }
            capture("r27-jigsaw-colored");
        }
        finally
        {
            close?.Invoke();
        }
        yield return ReturnToTitle();
    }

    private static IEnumerator FinishSelectionOrWaitInGame(LevelType type, int id, Camera camera, Port41Round20TouchInput input)
    {
        yield return WaitFor(() => Board.Instance != null && GameAPP.theBoardType == (int)type
            && GameAPP.theBoardLevel == id && (GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame
                || GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting),
            $"battle {type}/{id} opens board and reaches Selecting or InGame");
        if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting)
        {
            var hud = InGameUIMgr.Instance;
            Require(hud != null, $"R27 {type}/{id} mounts InGameUIMgr during Selecting.");
            hud.CreateAndAddCard((int)PlantType.Peashooter, quick: true);
            yield return null;
            var startBtn = FindControlGraphic(hud.gameObject, "StartGameButton")
                ?? FindControlGraphic(hud.gameObject, "StartBattle");
            if (startBtn != null)
            {
                yield return Tap(input, camera, startBtn);
            }
            else if (InGameUI.Instance != null)
            {
                InGameUI.Instance.OnStartBattleButtonClick();
            }
            yield return WaitFor(() => GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
                $"battle {type}/{id} starts gameplay");
        }
        yield return null;
    }

    private static Graphic FindControlGraphic(GameObject root, string name)
    {
        if (root == null) return null;
        var target = root.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(node => node.name == name && node.gameObject.activeInHierarchy);
        if (target == null) return null;
        if (target.TryGetComponent<Selectable>(out var sel)) return sel.targetGraphic;
        if (target.TryGetComponent<UIButton>(out var ui)) return ui.HitGraphic;
        if (target.TryGetComponent<TheButton>(out var legacy)) return legacy.HitGraphic;
        return target.GetComponent<Graphic>();
    }

    private static Graphic FindLevelButtonGraphic(Transform root, int levelType, int levelNumber)
    {
        if (root == null) return null;
        foreach (var btn in root.GetComponentsInChildren<Advanture_Btn>(true))
        {
            if (btn == null || !btn.gameObject.activeInHierarchy) continue;
            if (btn.levelType == levelType && btn.buttonNumber == levelNumber)
            {
                if (btn.TryGetComponent<UIButton>(out var ui) && ui.HitGraphic != null) return ui.HitGraphic;
                if (btn.TryGetComponent<TheButton>(out var legacy) && legacy.HitGraphic != null) return legacy.HitGraphic;
                return btn.GetComponent<Graphic>();
            }
        }
        return null;
    }

    private static Graphic FindCustomEnterGraphic(Transform root, string objectName)
    {
        if (root == null) return null;
        foreach (var btn in root.GetComponentsInChildren<CustomButton_enterGame>(true))
        {
            if (btn == null || !btn.gameObject.activeInHierarchy) continue;
            if (btn.name == objectName)
            {
                if (btn.HitGraphic != null) return btn.HitGraphic;
                if (btn.TryGetComponent<UIButton>(out var ui) && ui.HitGraphic != null) return ui.HitGraphic;
                return btn.GetComponent<Graphic>();
            }
        }
        return null;
    }

    private static string GetActiveLevelName(InGameUIMgr hud)
    {
        if (hud == null) return string.Empty;
        var levelName2 = hud.LevelName2 != null ? hud.LevelName2.GetComponentInChildren<TMP_Text>(true) : null;
        if (levelName2 != null && !string.IsNullOrEmpty(levelName2.text)) return levelName2.text;
        var authored = hud.GetComponent<InGameUI>();
        if (authored != null && authored.levelNameText != null)
            return authored.levelNameText.FirstOrDefault(t => t != null && !string.IsNullOrEmpty(t.text))?.text ?? string.Empty;
        return string.Empty;
    }

    private static Rect WorldScreenRect(RectTransform rt, Camera camera)
    {
        var corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        var canvas = rt.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? (canvas.worldCamera ?? camera)
            : null;
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        for (int i = 0; i < 4; i++)
        {
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, corners[i]);
            if (sp.x < minX) minX = sp.x;
            if (sp.y < minY) minY = sp.y;
            if (sp.x > maxX) maxX = sp.x;
            if (sp.y > maxY) maxY = sp.y;
        }
        return Rect.MinMaxRect(minX, minY, maxX, maxY);
    }
}
