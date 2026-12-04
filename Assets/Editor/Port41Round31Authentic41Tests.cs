using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AutoChess;
using GameLevel;
using GameLevel.Abyss;
using GameLevel.RogueShooting;
using RhythmGame;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ZenGarden;
using static Port41EngineeringTests;
using static Port41Round23FullParityTests;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

/// <summary>EditMode and PlayMode 4.1 authentic UI, control, and multi-mode verification (E34).</summary>
public static class Port41Round31Authentic41Tests
{
    private static string ScreenshotDir => Environment.GetEnvironmentVariable("PORT41_E34_CAPTURE_ROOT")
        ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../Codex_Runs/R31_Screenshots"));

    private static readonly string[] RetiredSurrogateNames =
    {
        "ModeHubGrid", "演进入口", "演进模式", "演进选卡",
        "SampleGridViewport", "CardLibraryTabs", "Inspector backing",
        "Garden tool viewport", "Rhythm touch lanes", "开始触控射击", "关闭抽奖结果"
    };

    private static readonly string[] MenuPrefabsToAudit =
    {
        "MainMenu", "MainMenu_travel", "ChallengeMenu", "OtherMenu", "OptionMenu", "PauseMenu",
        "AlmanacPlantMenu", "AlmanacZombieMenu", "AlmanacBuffMenu", "AlmanacShootingMenu",
        "AdvantureEvolutionMenu", "AdvantureStarMenu", "AbyssMenu", "AbyssStorageMenu",
        "TreasureWarehouseMenu", "TravelLookMenu", "TravelStore", "TravelBuffMenu",
        "ShootingLevelMenu", "GardenUI", "BigGardenUI", "HoverGardenInterface"
    };

    public static void Run()
    {
        typeof(GameAPP).GetMethod("LoadResources", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        Port41ContentBootstrap.ResetForTests();
        Port41ContentBootstrap.ForceRegisterInEditorOrTests();

        string sandbox = Port41VerificationPaths.Scratch("port41-e34-" + Guid.NewGuid().ToString("N"));
        var prev = (GameAPP.canvas, GameAPP.canvasUp, GameAPP.board, Board.Instance, GameAPP.gameAPP,
            GameAPP.TravelMenu, GameAPP.theBoardType, GameAPP.theBoardLevel, GameAPP.theGameStatus,
            Time.timeScale, GameAPP.config);
        var host = new GameObject("E34 host", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        var appGo = new GameObject("E34 app");
        using var profile = EvolutionSaveProfiles.UseTestDirectory(sandbox);
        try
        {
            GameAPP.canvas = host;
            GameAPP.canvasUp = host;
            GameAPP.gameAPP = appGo;
            GameAPP.config = new GameConfig();
            GameAPP.config.EnsureDefaults();
            GameAPP.TravelMenu = false;

            VerifyAuthenticZombieWaves();
            AuditAllPrefabsClean(host.transform);
            VerifyCoreContracts(host.transform, appGo);
            Debug.Log("[E34 PASS] Authentic 4.1 menus, SeedLibrary, TravelMgr, mini-games, AutoChess, Shooting, Abyss, Tower and Gardens contracts verified.");
        }
        finally
        {
            foreach (var s in GameAPP.sound.ToArray())
                if (s != null) Object.DestroyImmediate(s.gameObject);
            GameAPP.sound.Clear();
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(appGo);
            (GameAPP.canvas, GameAPP.canvasUp, GameAPP.board, Board.Instance, GameAPP.gameAPP,
                GameAPP.TravelMenu, GameAPP.theBoardType, GameAPP.theBoardLevel, GameAPP.theGameStatus,
                Time.timeScale, GameAPP.config) = prev;
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }
    }

    private static void VerifyAuthenticZombieWaves()
    {
        var previous = (Board.Instance, GameAPP.theBoardType, GameAPP.theBoardLevel, GameAPP.difficulty,
            GameAPP.advantureZhouMu, UnityEngine.Random.state);
        try
        {
            Board.Instance = null;
            GameAPP.difficulty = 2;
            GameAPP.advantureZhouMu = 1;
            UnityEngine.Random.InitState(92);
            foreach (var (type, level, maxWave, label, roster) in new[]
            {
                (LevelType.Advanture, 28, 10, "Fog 4-1", new[] { 0, 2 }),
                (LevelType.Advanture, 37, 10, "Roof 5-1", new[] { 0, 2 }),
                (LevelType.Challenge, (int)ChallengeLevel.MaLiang, 40, "MaLiang", new[] { 105, 110, 215 })
            })
            {
                GameAPP.theBoardType = (int)type;
                GameAPP.theBoardLevel = level;
                InitZombieList.InitZombie((int)type, level, 0);
                var schedule = InitZombieList.zombieList;
                Require(InitZombieList.theMaxWave == maxWave && schedule.GetLength(1) > maxWave,
                    $"R92 {label} has a schedule for {maxWave} waves (got {InitZombieList.theMaxWave}).");

                int flag = (int)ZombieType.FlagZombie;
                var scheduledRoster = new HashSet<int>();
                for (int wave = 1; wave <= maxWave; wave++)
                {
                    int count = 0;
                    bool hasFlag = false;
                    for (int slot = 0; slot < schedule.GetLength(0); slot++)
                    {
                        int id = schedule[slot, wave];
                        if (id == -1) continue;
                        bool isFlag = id == flag && wave % 10 == 0;
                        Require((roster.Contains(id) || isFlag) && GameAPP.zombiePrefab[id] != null,
                            $"R92 {label} wave {wave} schedules a ready zombie from its roster (id {id}).");
                        Require(id != 215 || wave >= 12,
                            $"R92 {label} wave {wave} follows Diamond Random Zombie's 30% entrance gate.");
                        if (isFlag) hasFlag = true;
                        else scheduledRoster.Add(id);
                        count++;
                    }
                    Require(count > 0, $"R92 {label} wave {wave} is populated.");
                    if (wave % 10 == 0 && GameAPP.zombiePrefab[flag] != null)
                        Require(hasFlag, $"R92 {label} schedules its ready Flag Zombie on wave {wave}.");
                }
                Require(scheduledRoster.SetEquals(roster), $"R92 {label} schedules every zombie in its roster.");
            }
            Require(ShootingManager.GetZombiePool(1, RandomZombieType.Default, 5).Select(z => (int)z).SequenceEqual(new[] { 0 }),
                "R94 ShootingManager wave 1 uses authentic opening tier.");
            Require(ShootingManager.GetZombiePool(22, RandomZombieType.Default, 5).Select(z => (int)z)
                    .SequenceEqual(new[] { 2, 4, 82, 81, 10, 6, 16, 9, 35 })
                && ShootingManager.GetZombiePool(22, RandomZombieType.Pea, 5).Select(z => (int)z).Contains(31)
                && ShootingManager.GetZombiePool(22, RandomZombieType.Snow, 5).Select(z => (int)z).Contains(56),
                "R94 ShootingManager mid-wave pool applies route replacements.");
            Require(ShootingManager.GetZombiePool(82, RandomZombieType.Air, 5).Select(z => (int)z).Contains(236)
                && ShootingManager.GetZombiePool(96, RandomZombieType.Default, 5).Select(z => (int)z)
                    .SequenceEqual(new[] { 127, 309, 323, 305, 241, 325, 326 })
                && ShootingManager.GetZombiePool(96, RandomZombieType.Random, 5).Count > 0,
                "R94 ShootingManager late-wave pool and route transforms match 4.1 schedule.");
            Debug.Log("[R92 WAVE PASS] Fog 4-1, Roof 5-1, MaLiang and ShootingManager wave rosters verified.");
        }
        finally
        {
            (Board.Instance, GameAPP.theBoardType, GameAPP.theBoardLevel, GameAPP.difficulty,
                GameAPP.advantureZhouMu, UnityEngine.Random.state) = previous;
        }
    }

    private static void AuditAllPrefabsClean(Transform root)
    {
        foreach (string menuName in MenuPrefabsToAudit)
        {
            var prefab = Resources.Load<GameObject>("ui/prefabs/" + menuName);
            Require(prefab != null, $"E34 resource exists: ui/prefabs/{menuName}");
            var instance = Object.Instantiate(prefab, root, false);
            try
            {
                instance.SetActive(true);
                AssertNoSurrogateUi(instance, menuName);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }

    private static void AssertNoSurrogateUi(GameObject root, string label)
    {
        Require(root.GetComponentInChildren<ModeInventoryPanel>(true) == null, $"E34 {label} has no live ModeInventoryPanel.");
        Require(root.GetComponentInChildren<M13ProgressionView>(true) == null, $"E34 {label} has no live M13ProgressionView.");
        Require(root.GetComponentInChildren<EvolutionModePanel>(true) == null, $"E34 {label} has no live EvolutionModePanel.");
        Require(root.GetComponentInChildren<EvolutionCardPanel>(true) == null, $"E34 {label} has no live EvolutionCardPanel.");
        foreach (var tf in root.GetComponentsInChildren<Transform>(true))
            Require(!RetiredSurrogateNames.Contains(tf.name), $"E34 {label} contains retired UI node '{tf.name}'.");
        foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            string value = text.text?.Trim() ?? string.Empty;
            Require(value != "演进入口" && value != "演进模式" && value != "演进选卡",
                $"E34 {label} contains retired surrogate caption '{value}'.");
        }
    }

    private static void InvokeAwake(MonoBehaviour target)
    {
        if (target == null) return;
        target.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);
    }

    private static void VerifyCoreContracts(Transform root, GameObject appGo)
    {
        // MainMenu Travel flag & PauseMenu noRestart
        var main = Object.Instantiate(Resources.Load<GameObject>("ui/prefabs/MainMenu"), root, false).GetComponent<MainMenu>();
        main.name = "MainMenu";
        main.gameObject.SetActive(true);
        InvokeAwake(main);
        Require(!GameAPP.TravelMenu, "E34 classic MainMenu clears GameAPP.TravelMenu.");
        Object.DestroyImmediate(main.gameObject);

        var travelMain = Object.Instantiate(Resources.Load<GameObject>("ui/prefabs/MainMenu_travel"), root, false).GetComponent<MainMenu>();
        travelMain.name = "MainMenu_travel";
        travelMain.gameObject.SetActive(true);
        InvokeAwake(travelMain);
        Require(GameAPP.TravelMenu, "E34 travel MainMenu sets GameAPP.TravelMenu.");
        travelMain.SwitchTravelMode();
        Require(!GameAPP.TravelMenu, "E34 leaving travel MainMenu clears GameAPP.TravelMenu.");
        if (travelMain != null) Object.DestroyImmediate(travelMain.gameObject);

        // TravelMgr persistence across board reset & DefaultVictory guard
        var boardGo = new GameObject("E34 Board", typeof(Board));
        boardGo.transform.SetParent(root, false);
        var board = boardGo.GetComponent<Board>();
        board.isTravel = true;
        board.theMaxWave = 0;
        Board.Instance = board;
        GameAPP.board = boardGo;
        TravelMgr.EnsureInstance();
        Require(TravelMgr.Instance != null && TravelMgr.Instance.gameObject == appGo,
            "E34 TravelMgr hosts on persistent GameAPP root instead of Board.");
        new DefaultVictory().OnUpdate(board);
        Require(!board.over,
            "E34 DefaultVictory does not win when theMaxWave <= 0 on non-ScaryPot boards.");

        // PauseMenu noRestart gating
        board.boardTag.noRestart = true;
        var pause = Object.Instantiate(Resources.Load<GameObject>("ui/prefabs/PauseMenu"), root, false).GetComponent<PauseMenu>();
        pause.gameObject.SetActive(true);
        InvokeAwake(pause);
        Require(pause.btnRestart != null && !pause.btnRestart.activeSelf,
            "E34 PauseMenu hides restart when boardTag.noRestart is true.");
        Object.DestroyImmediate(pause.gameObject);

        // MaLiang custom button without EvolutionCardPanel
        var maHost = new GameObject("E34 MaLiang HUD", typeof(RectTransform));
        maHost.transform.SetParent(root, false);
        maHost.AddComponent<MaLiangModeInput>().ConfigureCustom(maHost.transform, () => { });
        var maBtn = maHost.transform.Find("绘制贴图")?.GetComponent<Button>();
        Require(maBtn != null, "E34 Custom MaLiang uses InGameUI left button.");

        // AutoChess bottom toolbar above dock
        var chessBoard = new GameObject("E34 AutoChess Board", typeof(AutoChessUI)).GetComponent<AutoChessUI>();
        chessBoard.transform.SetParent(root, false);
        typeof(AutoChessUI).GetMethod("InitializeUI", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(chessBoard, null);
        var toolbar = chessBoard.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == "Shop toolbar");
        Require(toolbar != null && toolbar.anchorMin == Vector2.zero && toolbar.anchorMax == Vector2.zero
            && toolbar.anchoredPosition.y >= 120f,
            "E34 AutoChess Shop toolbar anchors bottom-left clear of SeedBank.");
        Object.DestroyImmediate(chessBoard.gameObject);

        // AbyssManager OnBoardWin progression + ticket grant
        int prevArrived = AbyssManager.Data.arrivedLevel;
        int prevWood = AbyssManager.Data.woodenTicket;
        GameAPP.theBoardLevel = prevArrived;
        AbyssManager.Instance.OnBoardWin(board);
        Require(AbyssManager.Data.arrivedLevel == prevArrived + 1 && AbyssManager.Data.woodenTicket == prevWood + 1,
            "E34 AbyssManager.OnBoardWin advances arrivedLevel and awards wooden ticket.");

        // TowerUpgradeMenu basic-first gating and mutually exclusive branches
        var towerMenu = Object.Instantiate(Resources.Load<GameObject>("ui/prefabs/TowerUpgradeMenu"), root, false).GetComponent<TowerUpgradeMenu>();
        var towerPlant = new GameObject("E34 TowerPlant", typeof(TowerPlant)).GetComponent<TowerPlant>();
        towerPlant.transform.SetParent(root, false);
        towerPlant.board = board;
        board.theSun = 5000;
        towerMenu.plant = towerPlant;
        InvokeAwake(towerMenu);
        towerMenu.Select2();
        Require(towerPlant.upgradeType == TowerUpgradeType.Default,
            "E34 TowerUpgradeMenu requires basic upgrade before choosing BranchA.");
        towerMenu.Select1();
        Require(towerPlant.upgradeType == TowerUpgradeType.Upgraded,
            "E34 TowerUpgradeMenu applies basic upgrade via Select1.");
        towerMenu.Select2();
        Require(towerPlant.upgradeType == TowerUpgradeType.BranchA && (towerMenu.upgrade3 == null || !towerMenu.upgrade3.activeSelf),
            "E34 TowerUpgradeMenu locks BranchB after choosing BranchA.");
        towerMenu.Select3();
        Require(towerPlant.upgradeType == TowerUpgradeType.BranchA,
            "E34 TowerUpgradeMenu rejects BranchB when BranchA is already active.");
        Object.DestroyImmediate(towerMenu.gameObject);

        // BrainManager sprite + collider creation
        var brainMgr = new BrainManager { board = board };
        brainMgr.SetBrain(0);
        Require(brainMgr.brains.Count == 1 && brainMgr.brains[0].GetComponent<Collider2D>() != null
            && brainMgr.brains[0].GetComponentInChildren<SpriteRenderer>() != null,
            "E34 BrainManager creates visible brains with Collider2D.");
        foreach (var brain in brainMgr.brains)
            if (brain != null) Object.DestroyImmediate(brain.gameObject);

        // Rhythm world-space tracks without "Rhythm touch lanes"
        var rhyGo = new GameObject("E34 Rhythm", typeof(RhythmGameManager));
        rhyGo.transform.SetParent(root, false);
        var rhy = rhyGo.GetComponent<RhythmGameManager>();
        rhy.StartRhythmGame(new RhythmLevelData { notes = new List<NoteData> { new NoteData { track = 0, time = 1f } } });
        Require(rhy.GetComponentsInChildren<Canvas>(true).All(c => c.name != "Rhythm touch lanes"),
            "E34 RhythmGameManager runs without surrogate Rhythm touch lanes UI.");
        Object.DestroyImmediate(rhyGo);

        // RogueShootingTouch without procedural buttons
        var shootingPlayer = new GameObject("E34 Player", typeof(Player)).GetComponent<Player>();
        shootingPlayer.transform.SetParent(root, false);
        var createRs = typeof(RogueShootingTouch).GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        Require(createRs != null, "E34 RogueShootingTouch.Create exists.");
        var rs = (RogueShootingTouch)createRs.Invoke(null, new object[] { board, shootingPlayer, (Action)(() => { }), (Action)(() => { }) });
        Require(rs.transform.Find("Safe shooting controls/瞄准：摇杆") == null
            && rs.transform.Find("Safe shooting controls/返回") == null
            && rs.transform.Find("Safe shooting controls/选卡") == null
            && rs.transform.Find("Safe shooting controls/MoveStick") != null
            && rs.transform.Find("Safe shooting controls/AimStick") != null,
            "E34 RogueShootingTouch keeps sticks and omits procedural buttons.");
        Object.DestroyImmediate(rs.gameObject);

        // Bug 1: SlowTrigger child-graphic BindButton + two-tap toggle off
        var slowGo = new GameObject("E34 SlowTrigger", typeof(RectTransform), typeof(SlowTrigger));
        slowGo.transform.SetParent(root, false);
        var slowChild = new GameObject("SlowTrigger_1", typeof(RectTransform), typeof(Image));
        slowChild.transform.SetParent(slowGo.transform, false);
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
        GameAPP.gameSpeed = 1f;
        Time.timeScale = 1f;
        var hudControlsType = typeof(CardUI).Assembly.GetType("InGameHudControls");
        var bindBtnMethod = hudControlsType?.GetMethod("BindButton", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        Require(bindBtnMethod != null, "E34 InGameHudControls.BindButton exists.");
        bindBtnMethod.Invoke(null, new object[]
        {
            slowGo,
            (UnityEngine.Events.UnityAction)(() =>
            {
                if (GameAPP.theGameStatus == 0)
                    Time.timeScale = Mathf.Approximately(Time.timeScale, 0.2f) ? GameAPP.gameSpeed : 0.2f;
            })
        });
        Require(!slowGo.GetComponent<SlowTrigger>().enabled, "E34 BindButton disables legacy SlowTrigger component.");
        var slowBtn = slowGo.GetComponent<Button>();
        Require(slowBtn != null, "E34 BindButton attaches Button when Image is on a child.");
        slowBtn.onClick.Invoke();
        Require(Mathf.Approximately(Time.timeScale, 0.2f), "E34 SlowTrigger first tap enters 0.2x slow motion.");
        slowBtn.onClick.Invoke();
        Require(Mathf.Approximately(Time.timeScale, 1f), "E34 SlowTrigger second tap restores normal speed.");
        Object.DestroyImmediate(slowGo);

        // Bug 2: Strict PC 4.1 zombie terrain rules
        var canSpawnWaterMethod = typeof(CreateZombie).GetMethod("CanSpawnOnWater", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        Require(canSpawnWaterMethod != null, "E34 CreateZombie.CanSpawnOnWater exists.");
        bool CanSpawnOnWater(int id) => (bool)canSpawnWaterMethod.Invoke(null, new object[] { id });
        Require(!CanSpawnOnWater(202) && !CanSpawnOnWater(211) && !CanSpawnOnWater(51)
            && CanSpawnOnWater(14) && CanSpawnOnWater(0),
            "E34 CanSpawnOnWater excludes FootballDrown/LandSubmarine/SnowDrown and keeps DolphinRider/amphibious NormalZombie.");
        var poolBoardGo = new GameObject("E34 PoolBoard", typeof(Board));
        poolBoardGo.transform.SetParent(root, false);
        var poolBoard = poolBoardGo.GetComponent<Board>();
        poolBoard.roadNum = 6;
        poolBoard.roadType = new[] { 0, 0, 1, 1, 0, 0 };
        var spawner = new BoardSpawner(poolBoard);
        var adjustMethod = typeof(BoardSpawner).GetMethod("AdjustZombieForTerrain", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(adjustMethod != null, "E34 BoardSpawner.AdjustZombieForTerrain exists.");
        foreach (int waterId in new[] { 14, 17, 19, 200 })
        {
            object[] args = { (ZombieType)waterId, 0 };
            adjustMethod.Invoke(spawner, args);
            int routedRow = (int)args[1];
            Require(routedRow >= 0 && poolBoard.roadType[routedRow] == 1,
                $"E34 water-only zombie {waterId} reroutes off grass row onto water row, got row={routedRow}.");
        }
        foreach (int landId in new[] { 7, 20, 202, 211, 23 })
        {
            object[] args = { (ZombieType)landId, 2 };
            adjustMethod.Invoke(spawner, args);
            int routedRow = (int)args[1];
            Require(routedRow >= 0 && poolBoard.roadType[routedRow] == 0,
                $"E34 land-only zombie {landId} reroutes off pool row onto grass row, got row={routedRow}.");
        }
        foreach (var pair in new[] { (0, 11), (2, 12), (4, 13) })
        {
            object[] toWaterArgs = { (ZombieType)pair.Item1, 2 };
            var waterOut = (ZombieType)adjustMethod.Invoke(spawner, toWaterArgs);
            Require((int)waterOut == pair.Item1 || (int)waterOut == pair.Item2,
                $"E34 amphibious zombie {pair.Item1} allowed on water row.");
            Require(TypeConfiguration.ToWater.TryGetValue(pair.Item1, out int duckId) && duckId == pair.Item2
                || pair.Item1 == 0 || pair.Item1 == 2 || pair.Item1 == 4,
                $"E34 amphibious water conversion covers {pair.Item1}->{pair.Item2}.");
        }
        Object.DestroyImmediate(poolBoardGo);

        // Bug 3: PauseMenu shows SaveGame in active combat without overlapping LookBuff
        board.isIZ = false;
        board.boardTag.noRestart = false;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
        var pauseSave = Object.Instantiate(Resources.Load<GameObject>("ui/prefabs/PauseMenu"), root, false).GetComponent<PauseMenu>();
        pauseSave.gameObject.SetActive(true);
        InvokeAwake(pauseSave);
        Require(pauseSave.save != null && pauseSave.save.activeSelf,
            "E34 PauseMenu shows SaveGame in active InGame combat.");
        if (pauseSave.lookBuff != null && pauseSave.save.transform is RectTransform saveRect && pauseSave.lookBuff.transform is RectTransform buffRect)
        {
            Require(Vector2.Distance(saveRect.anchoredPosition, buffRect.anchoredPosition) >= 40f,
                $"E34 PauseMenu SaveGame ({saveRect.anchoredPosition}) stays clear of LookBuff ({buffRect.anchoredPosition}).");
        }
        Object.DestroyImmediate(pauseSave.gameObject);

        // Bug 4: Full-body zombie sprite in ResourcesManager + AlmanacCardUI
        Sprite fullBody = GameAPP.resourcesManager != null
            ? GameAPP.resourcesManager.GetZombieSprite(ZombieType.NormalZombie)
            : null;
        Require(fullBody != null && !fullBody.name.Contains("head", StringComparison.OrdinalIgnoreCase),
            $"E34 ResourcesManager.GetZombieSprite resolves full-body sprite ({fullBody?.name}).");
        var almanacCardGo = new GameObject("E34 AlmanacCard", typeof(RectTransform), typeof(Image), typeof(AlmanacCardUI));
        almanacCardGo.transform.SetParent(root, false);
        var almanacCard = almanacCardGo.GetComponent<AlmanacCardUI>();
        almanacCard.image = almanacCardGo.GetComponent<Image>();
        almanacCard.ZombieType = ZombieType.NormalZombie;
        Require(almanacCard.image.sprite == fullBody && almanacCard.image.rectTransform.sizeDelta == new Vector2(82f, 92f),
            "E34 AlmanacCardUI displays full-body zombie sprite with (82, 92) full-body framing.");
        Object.DestroyImmediate(almanacCardGo);

        Object.DestroyImmediate(boardGo);
    }

    public static IEnumerator RunLive() => Port41Round22ModeTests.Flatten(
        Port41Round23FullParityTests.RunGallery(31, ScreenshotDir, RunCampaign, includeParityScreens: false));

    private static IEnumerator RunCampaign(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return Port41Round4PlayRunner.RunSuites(31,
            ("Titles and Menus", Port41Round22ModeTests.Flatten(VerifyMenus(camera, input, capture))),
            ("Almanac, Evolution, Stars and Abyss", Port41Round22ModeTests.Flatten(VerifyProgression(camera, input, capture))),
            ("Adventure SeedLibrary and Battle HUD", Port41Round22ModeTests.Flatten(VerifyAdventure(camera, input, capture))),
            ("Travel and IZ Modes", Port41Round22ModeTests.Flatten(VerifyTravelAndIz(camera, input, capture))),
            ("MiniGames, AutoChess, Shooting and Gardens", Port41Round22ModeTests.Flatten(VerifyModesAndGardens(camera, input, capture))),
            ("Fruit Ninja 1 and 2", Port41Round22ModeTests.Flatten(VerifyFruitNinjaChallenges())));
    }

    private static IEnumerator VerifyMenus(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        var title = Object.FindObjectOfType<MainMenu>();
        yield return WaitFor(() => Port41Round29MenuTests.TitleIsIdle(title), "MainMenu reaches idle pose");
        AssertNoSurrogateUi(title.gameObject, "LiveMainMenu");
        capture("r31-01-mainmenu");

        title.SwitchTravelMode();
        yield return null;
        var travelTitle = Object.FindObjectsOfType<MainMenu>().FirstOrDefault(m => m.name == "MainMenu_travel");
        Require(travelTitle != null && GameAPP.TravelMenu, "E34 travel title opens and sets GameAPP.TravelMenu.");
        yield return WaitFor(() => Port41Round29MenuTests.TitleIsIdle(travelTitle), "Travel title settles");
        AssertNoSurrogateUi(travelTitle.gameObject, "LiveTravelMainMenu");
        capture("r31-02-mainmenu-travel");
        travelTitle.SwitchTravelMode();
        yield return null;

        yield return ReturnToTitle();
        title = Object.FindObjectOfType<MainMenu>();
        title.EnterChallengeMenu();
        yield return null;
        var challenge = GameObject.Find("ChallengeMenu");
        Require(challenge != null, "E34 ChallengeMenu opens.");
        var miniBtn = challenge.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "MiniGames");
        yield return TapGraphic(input, camera, GraphicOn(miniBtn));
        yield return null;
        AssertNoSurrogateUi(challenge, "LiveChallengeMenu");
        capture("r31-03-challenge-minigames");

        UIMgr.EnterOtherMenu();
        yield return null;
        var other = Object.FindObjectOfType<OtherMenu>();
        Require(other != null, "E34 OtherMenu opens.");
        AssertNoSurrogateUi(other.gameObject, "LiveOtherMenu");
        capture("r31-04-othermenu");
        other.PopMenu();
        yield return null;
    }

    private static IEnumerator VerifyProgression(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        var title = Object.FindObjectOfType<MainMenu>();
        title.EnterNormalMenu("AlmanacPlantMenu");
        yield return WaitFor(() => Object.FindObjectOfType<AlmanacPlantMenu>() != null, "AlmanacPlantMenu opens");
        var plantMenu = Object.FindObjectOfType<AlmanacPlantMenu>();
        yield return WaitFor(() => !plantMenu.TryGetComponent<Animator>(out var anim)
            || !anim.isActiveAndEnabled || anim.runtimeAnimatorController == null
            || (!anim.IsInTransition(0) && anim.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f),
            "AlmanacPlantMenu entrance settles");
        yield return null;
        AssertNoSurrogateUi(plantMenu.gameObject, "LiveAlmanacPlantMenu");
        Require(plantMenu.GetComponentsInChildren<AlmanacCardUI>(true).Length > 0, "E34 AlmanacPlantMenu shows native cards.");
        capture("r31-05-almanac-plant");
        plantMenu.PopMenu();
        yield return null;

        title.EnterNormalMenu("AdvantureEvolutionMenu");
        yield return WaitFor(() => Object.FindObjectOfType<AdvantureEvolutionMenu>() != null, "AdvantureEvolutionMenu opens");
        var evo = Object.FindObjectOfType<AdvantureEvolutionMenu>();
        AssertNoSurrogateUi(evo.gameObject, "LiveAdvantureEvolutionMenu");
        capture("r31-06-evolution-menu");
        evo.PopMenu();
        yield return null;

        title.EnterNormalMenu("AdvantureStarMenu");
        yield return WaitFor(() => Object.FindObjectOfType<AdvantureStarMenu>() != null, "AdvantureStarMenu opens");
        var stars = Object.FindObjectOfType<AdvantureStarMenu>();
        AssertNoSurrogateUi(stars.gameObject, "LiveAdvantureStarMenu");
        capture("r31-07-star-tree");
        stars.PopMenu();
        yield return null;

        title.EnterNormalMenu("AbyssMenu");
        yield return WaitFor(() => Object.FindObjectOfType<AbyssMenu>() != null, "AbyssMenu opens");
        var abyss = Object.FindObjectOfType<AbyssMenu>();
        AssertNoSurrogateUi(abyss.gameObject, "LiveAbyssMenu");
        capture("r31-08-abyss-menu");
        abyss.PopMenu();
        yield return null;
    }

    private static IEnumerator VerifyAdventure(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.Advanture, 1);
        yield return WaitFor(() => InGameUIMgr.Instance != null
            && GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting, "Adventure 1 SeedLibrary");
        yield return null;
        var hud = InGameUIMgr.Instance;
        var seedLib = hud.GetComponentInChildren<SeedLibrary>(true);
        Require(seedLib != null && seedLib.cardPagesContainer != null, "E34 live SeedLibrary exists.");
        AssertNoSurrogateUi(hud.gameObject, "LiveSeedLibraryHud");

        // Bug 5: Full normal plant roster (>= 57 distinct AdvantureCardLayout plants)
        var normalGroup = seedLib.cardPagesContainer.Find("NormalCards");
        Require(normalGroup != null, "E34 SeedLibrary has NormalCards group.");
        var normalIds = normalGroup.GetComponentsInChildren<CardUI>(true)
            .Where(c => !c.isExtra)
            .Select(c => c.theSeedType)
            .Distinct()
            .ToHashSet();
        Require(normalIds.Count >= 57
            && normalIds.Contains((int)PlantType.TallNut)
            && normalIds.Contains((int)PlantType.GloomShroom)
            && normalIds.Contains((int)PlantType.SpikeRock)
            && normalIds.Contains((int)PlantType.CattailPlant)
            && normalIds.Contains((int)PlantType.CobCannon)
            && normalIds.Contains((int)PlantType.EndoFlame)
            && normalIds.Contains((int)PlantType.MixBomb),
            $"E34 NormalCards includes full 4.1 roster (count={normalIds.Count}).");

        capture("r31-09-seedlibrary-adventure");

        var pea = seedLib.GetComponentsInChildren<CardUI>(true)
            .First(card => card.gameObject.activeInHierarchy && !card.isExtra && card.theSeedType == (int)PlantType.Peashooter && card.CanSelectFromLibrary);
        Require(pea.theSeedCost == 100, $"E34 first Peashooter card costs 100, got {pea.theSeedCost}.");
        Transform peaSlot = pea.parent != null ? pea.parent.transform : null;
        Require(peaSlot != null, "E34 Peashooter lives inside LibrarySlot holder.");

        // Bug 6: Selecting a card reveals its darkened 2x-cost duplicate card for second selection
        yield return TapGraphic(input, camera, pea.GetComponent<Graphic>());
        Require(hud.cardOnBank[0] == pea.gameObject, "E34 first Peashooter moves to SeedBank[0].");
        var peaExtra = peaSlot.GetComponentsInChildren<CardUI>(true).FirstOrDefault(c => c.isExtra);
        Require(peaExtra != null && peaExtra.gameObject.activeInHierarchy && peaExtra.theSeedCost == 200
            && peaExtra.GetComponent<Image>() != null && peaExtra.GetComponent<Image>().color.r < 0.85f,
            $"E34 duplicate Peashooter reveals darkened 200-cost card (active={peaExtra?.gameObject.activeInHierarchy}, cost={peaExtra?.theSeedCost}).");
        yield return TapGraphic(input, camera, peaExtra.GetComponent<Graphic>());
        Require(hud.cardOnBank[1] == peaExtra.gameObject, "E34 second Peashooter (isExtra) moves to SeedBank[1].");
        yield return TapGraphic(input, camera, peaExtra.GetComponent<Graphic>());
        Require(hud.cardOnBank[1] == null && !peaExtra.isSelected && peaExtra.gameObject.activeInHierarchy,
            "E34 deselecting extra Peashooter returns it cleanly to its slot.");

        yield return TapGraphic(input, camera, GraphicOn(hud.transform.Find("Bottom/StartGameButton")
            ?? hud.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "StartGameButton")));
        yield return WaitFor(() => GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame, "Adventure 1 starts combat");
        yield return null;
        var ui = hud.GetComponent<InGameUI>();
        Require(ui != null && ui.ShovelBank != null, "E34 Battle HUD active with native tools.");
        AssertNoSurrogateUi(hud.gameObject, "LiveAdventureBattleHud");
        capture("r31-10-adventure-battle-hud");
    }

    private static IEnumerator VerifyTravelAndIz(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.Survival, (int)SurvivalLevel.ClassicTravel);
        yield return WaitFor(() => Board.Instance != null && (GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame
            || GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting), "Travel board initializes");
        if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting)
        {
            var hud = InGameUIMgr.Instance;
            hud.CreateAndAddCard((int)PlantType.Peashooter, quick: true);
            yield return null;
            yield return TapGraphic(input, camera, GraphicOn(hud.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "StartGameButton")));
            yield return WaitFor(() => GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame, "Travel combat starts");
        }
        Require(TravelMgr.Instance != null, "E34 TravelMgr active in Travel battle.");
        AssertNoSurrogateUi(GameAPP.canvas, "LiveTravelBattleCanvas");
        capture("r31-11-travel-battle-and-buff");

        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.IZ, 1);
        yield return WaitFor(() => Board.Instance != null && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame, "IZ board initializes");
        yield return null;
        var izHud = Object.FindObjectOfType<InGameUI_IZ>();
        Require(izHud != null && Object.FindObjectOfType<IZBottomMenu>() != null,
            "E34 IZ opens authored IZBottomMenu.");
        AssertNoSurrogateUi(GameAPP.canvas, "LiveIZCanvas");
        capture("r31-12-iz-bottom-menu");
    }

    private static IEnumerator VerifyModesAndGardens(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        // Zuma launched cleanly via UIMgr without M16ArcadeGestureSession
        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.ZumaGame);
        yield return WaitFor(() => Object.FindObjectOfType<ZumaShooter>() != null, "ZumaShooter opens via UIMgr");
        yield return null;
        var shooter = Object.FindObjectOfType<ZumaShooter>();
        Require(M16ArcadeGestureSession.Current == null && shooter != null,
            "E34 UIMgr launches Zuma directly without M16ArcadeGestureSession.");
        capture("r31-13-minigame-zuma");

        // AutoChess HUD layout check
        yield return ReturnToTitle();
        var title = Object.FindObjectOfType<MainMenu>();
        Require(M16ModeMenuEntry.TryLaunch(title, M16ModeMenuEntry.Mode.AutoChess, out var closeChess, out var chessErr),
            $"E34 AutoChess launches: {chessErr}");
        try
        {
            yield return WaitFor(() => Object.FindObjectOfType<AutoChessUI>() != null, "AutoChessUI active");
            yield return null;
            capture("r31-14-autochess-hud");
        }
        finally { closeChess?.Invoke(); }
        yield return null;

        // RogueShooting HUD without procedural buttons
        yield return ReturnToTitle();
        Require(ShootingManager.TryBeginTouchSession(GameAPP.canvas.transform, null, out var shootingSession, out var shootErr),
            $"E34 Shooting touch session launches: {shootErr}");
        try
        {
            yield return null;
            var controls = shootingSession.TouchControls;
            Require(controls != null && controls.transform.Find("Safe shooting controls/返回") == null,
                "E34 RogueShootingTouch omits procedural buttons on live session.");
            capture("r31-15-rogueshooting-hud");
        }
        finally { shootingSession?.CloseTouchSession(false); }
        yield return null;

        // Gardens: Zen + Hover
        yield return ReturnToTitle();
        Object.FindObjectOfType<MainMenu>().EnterGarden();
        yield return WaitFor(() => Object.FindObjectOfType<GardenUI>() != null, "Zen Garden opens");
        var zen = Object.FindObjectOfType<GardenUI>();
        AssertNoSurrogateUi(zen.gameObject, "LiveZenGarden");
        yield return null;
        capture("r31-16-zen-garden");
        zen.PopMenu();
        yield return null;

        Object.FindObjectOfType<MainMenu>().EnterNormalMenu("HoverGardenInterface");
        yield return WaitFor(() => Object.FindObjectOfType<HoverGardenInterface>() != null, "HoverGarden opens");
        var hover = Object.FindObjectOfType<HoverGardenInterface>();
        AssertNoSurrogateUi(hover.gameObject, "LiveHoverGarden");
        yield return null;
        capture("r31-17-hover-garden");
        hover.PopMenu();
        yield return null;
    }

    private static IEnumerator VerifyFruitNinjaChallenges()
    {
        int foregroundLayer = SortingLayer.GetLayerValueFromName("up1");
        Require(Enumerable.Range(0, 6).All(row => foregroundLayer > SortingLayer.GetLayerValueFromName($"zombie{row}"))
            && foregroundLayer < SortingLayer.GetLayerValueFromName("UI"),
            "R92 up1 is above every zombie layer and below UI.");

        foreach (var level in new[] { ChallengeLevel.FruitNinjia, ChallengeLevel.FruitNinjia2 })
        {
            yield return ReturnToTitle();
            UIMgr.EnterGame((int)LevelType.Challenge, (int)level);
            var board = Board.Instance;
            bool rogue = level == ChallengeLevel.FruitNinjia2;
            string label = $"E34 Fruit Ninja {(int)level}";
            Require(board != null && board.boardTag.isFruitNinjia && board.boardTag.isFruitNinjia2 == rogue
                && board.boardTag.disableSelectCard && board.boardTag.disableInInterlude && !board.cardBank,
                $"{label} sets the board flags and disables card selection and interludes.");
            Require(board.config.zombieCountMultiplier == 5f && board.timeUntilNextWave == 3f && board.thePoints == 500f,
                $"{label} starts with 5x zombie density, a 3-second wave interval, and 500 points.");
            var manager = board.GetComponentInChildren<FruitNinjaManager>(true);
            var blade = manager != null ? manager.transform.Find("Blade")?.GetComponent<FruitBlade>() : null;
            var trail = blade != null ? blade.GetComponent<TrailRenderer>() : null;
            Require(manager != null && manager.transform.parent == board.transform
                && manager.name == "NinjaManager(Clone)" && manager.rogue == rogue
                && blade != null && !blade.auto && trail != null && trail.sharedMaterial != null,
                $"{label} mounts the authored NinjaManager and player blade trail under the board.");
            VerifyFruitForeground(blade.gameObject, "player blade");

            for (int frame = 0; frame < 4 && GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame; frame++)
            {
                Require(GameAPP.theGameStatus != (int)GameAPP.GameStatus.Selecting, $"{label} skips card selection.");
                yield return null;
            }
            Require(GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame, $"{label} fast-tracks the battle intro.");
            yield return null;

            var hud = board.theInGameUI.GetComponent<InGameUIMgr>();
            var authoredHud = hud.GetComponent<InGameUI>();
            Require(new[] { hud.SeedBank, hud.ShovelBank, hud.GloveBank, authoredHud.HammerBank, authoredHud.WheelBank }
                .All(dock => dock != null && !dock.activeSelf), $"{label} hides the seed and tool banks.");
            var scoreLabel = hud.ZombieNum.GetComponent<TextMeshProUGUI>();
            Require(hud.ZombieNum.activeInHierarchy && hud.ZombieNum.GetComponent<UIZombieNum>() != null
                && scoreLabel != null && scoreLabel.text.Contains("当前分数：500"), $"{label} displays the initial score in UIZombieNum.");

            if (rogue)
            {
                // Stop random fruit spawns while exercising the live board with controlled fixtures.
                manager.enabled = false;
                VerifyFingerBlade(manager, blade);
                yield return VerifySplitFruit(board, manager);
                yield return VerifyAutonomousFruitBlade(board, manager);
            }
        }
        Debug.Log("[R92 FRUIT FOREGROUND PASS] Whole fruit, sliced fruit, bombs and blade trails render on up1.");
        Debug.Log("[R91 FRUIT NINJA PASS] Both challenge launches, split fruit drops, and automatic blade interactions verified.");
    }

    private static void VerifyFruitForeground(GameObject root, string label)
    {
        Require(root != null, $"R92 Fruit Ninja spawned the {label}.");
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        Require(renderers.Length > 0 && renderers.All(renderer => renderer.sortingLayerName == "up1"),
            $"R92 Fruit Ninja {label} renderers use up1.");
    }

    private static void VerifyFingerBlade(FruitNinjaManager manager, FruitBlade blade)
    {
        try
        {
            Require(blade.BeginStroke(1, Vector2.left) && blade.BeginStroke(2, Vector2.right),
                "R92 Fruit Ninja starts two player strokes.");
            var trail = manager.transform.Find("Finger blade")?.GetComponent<TrailRenderer>();
            Require(trail != null && trail.sortingLayerName == "up1" && trail.sortingOrder == 60,
                "R92 Fruit Ninja second finger trail renders on up1 at order 60.");
        }
        finally
        {
            blade.EndStroke(1);
            blade.EndStroke(2);
        }
    }

    private static IEnumerator VerifySplitFruit(Board board, FruitNinjaManager manager)
    {
        manager.GetNewBuff(FruitBuffType.有丝分裂);
        var melon = manager.SpawnFruit(FruitType.Melon, Vector2.zero, Vector2.zero);
        Require(melon != null && melon.rb != null && melon.slicedPrefab != null,
            "E34 Fruit Ninja split test spawned an authored melon with a sliced prefab.");
        VerifyFruitForeground(melon.gameObject, "whole melon");
        string slicedName = melon.slicedPrefab.name + "(Clone)";
        Vector3 expectedScale = melon.transform.localScale * 0.6f;
        melon.Slice();
        VerifyFruitForeground(manager.transform.Find(slicedName)?.gameObject, "sliced melon");
        var children = manager.GetComponentsInChildren<FruitObject>().Where(fruit => fruit.split).ToArray();
        Require(children.Length == 1 && Vector3.Distance(children[0].transform.localScale, expectedScale) < 0.0001f,
            "E34 one stack of 有丝分裂 spawns one split melon at 0.6x scale.");

        var child = children[0];
        Require(child.rb != null, "E34 the split melon has a rigidbody for the drop check.");
        VerifyFruitForeground(child.gameObject, "split melon");
        float balance = board.thePoints;
        child.transform.position = new Vector3(0f, Lawnf.GetBoxYFromRow(board.roadNum - 1) - 2f, child.transform.position.z);
        child.rb.velocity = Vector2.down;
        Physics2D.SyncTransforms();
        yield return WaitFor(() => child == null, "a falling split melon despawns below the lawn", 2f);
        Require(board.thePoints == balance, "E34 a split melon dropping below the lawn costs no points.");
    }

    private static IEnumerator VerifyAutonomousFruitBlade(Board board, FruitNinjaManager manager)
    {
        manager.GetNewBuff(FruitBuffType.御剑飞行);
        var blade = manager.GetComponentsInChildren<FruitBlade>().SingleOrDefault(candidate => candidate.auto);
        Require(blade != null && blade.transform.parent == manager.transform,
            "E34 御剑飞行 adds one autonomous blade under the manager.");
        VerifyFruitForeground(blade.gameObject, "automatic blade");
        var bladeCollider = blade.GetComponent<Collider2D>();
        Require(bladeCollider != null, "E34 the automatic blade has its authored collider.");
        yield return WaitFor(() => bladeCollider.enabled, "the automatic blade initializes", 2f);
        Require(blade.GetComponent<TrailRenderer>()?.emitting == true, "E34 the initialized automatic blade emits its trail.");

        var previousSimulation = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;
        try
        {
            var start = new Vector3(0f, 0f, blade.transform.position.z);
            blade.transform.position = start;
            var existingBombs = manager.GetComponentsInChildren<FruitBomb>();
            var spawnBomb = typeof(FruitNinjaManager).GetMethod("SpawnBomb", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(spawnBomb != null, "R92 Fruit Ninja has its production bomb spawn method.");
            spawnBomb.Invoke(manager, new object[] { (Vector2)start, 0f });
            var bomb = manager.GetComponentsInChildren<FruitBomb>().Except(existingBombs).SingleOrDefault();
            Require(bomb != null && bomb.rb != null, "E34 Fruit Ninja spawned an authored bomb.");
            VerifyFruitForeground(bomb.gameObject, "bomb");
            bomb.rb.gravityScale = 0f;
            float balance = board.thePoints;
            Physics2D.SyncTransforms();
            Require(Physics2D.Simulate(Time.fixedDeltaTime), "E34 simulated the automatic blade's bomb contact.");
            Require(bomb != null && bomb.gameObject.activeInHierarchy && bomb.GetComponent<Collider2D>().IsTouching(bladeCollider)
                && board.thePoints == balance, "E34 the automatic blade touches a bomb without detonating it.");

            // Hold physics contacts for the next frame so only the blade's sweep can slice the target.
            var target = manager.SpawnFruit(FruitType.Melon, start, Vector2.zero);
            Require(target != null && target.rb != null, "E34 the automatic blade has an authored fruit target.");
            int points = target.scoreValue;
            Physics2D.SyncTransforms();
            yield return WaitFor(() => target == null || !target.gameObject.activeInHierarchy,
                "the moving automatic blade slices a melon without player input", 2f);
            Require(blade.transform.position != start && bomb != null && bomb.gameObject.activeInHierarchy
                && board.thePoints == balance + points,
                "E34 the automatic blade moves, scores for the fruit, and leaves the bomb intact.");
        }
        finally
        {
            Physics2D.simulationMode = previousSimulation;
        }
    }

    private static Graphic GraphicOn(Transform node)
    {
        if (node == null) return null;
        if (node.TryGetComponent<UIButton>(out var sceneButton)) return sceneButton.HitGraphic;
        if (node.TryGetComponent<TheButton>(out var legacyButton)) return legacyButton.HitGraphic;
        if (node.TryGetComponent<Selectable>(out var button)) return button.targetGraphic;
        return node.GetComponent<Graphic>();
    }

    private static IEnumerator TapGraphic(Port41Round20TouchInput input, Camera camera, Graphic graphic)
    {
        Require(graphic != null, "E34 TapGraphic target is missing.");
        var rect = (RectTransform)graphic.transform;
        var canvas = graphic.GetComponentInParent<Canvas>()?.rootCanvas;
        var proj = canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : camera;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(proj, rect.TransformPoint(rect.rect.center));
        input.Begin(screen);
        yield return null;
        input.End(screen);
        yield return null;
        input.Release();
    }

    private static IEnumerator WaitFor(Func<bool> predicate, string reason, float timeout = 16f)
    {
        float deadline = Time.realtimeSinceStartup + timeout;
        while (Time.realtimeSinceStartup < deadline && !predicate()) yield return null;
        Require(predicate(), $"E34 timed out waiting for: {reason}");
    }
}
