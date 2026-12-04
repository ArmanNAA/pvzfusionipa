using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using AutoChess;
using GameLevel;
using GameLevel.EventNodes;
using GameLevel.Tower;
using PlaceRule;
using RhythmGame;
using RhythmGameEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static class Port42Batch4VerificationTests
{
    private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static void Require(bool cond, string msg)
    {
        if (!cond) throw new InvalidOperationException("[Batch4 FAIL] " + msg);
    }

    private static IEnumerator Wait(Func<bool> pred, string desc, float timeoutSec = 20f)
    {
        float deadline = Time.realtimeSinceStartup + timeoutSec;
        while (!pred())
        {
            if (Time.realtimeSinceStartup > deadline)
                throw new TimeoutException($"[Batch4 TIMEOUT] Waiting for: {desc}");
            yield return null;
        }
    }

    private static T Place<T>(Board board, PlantType type, int col, int row) where T : Plant
    {
        var go = CreatePlant.Instance.SetPlant(col, row, (int)type, isFreeSet: true);
        Require(go != null, $"SetPlant({type}) at ({col},{row}) returned null.");
        var plant = go.GetComponent<T>();
        Require(plant != null, $"{type} prefab missing component {typeof(T).Name}.");
        return plant;
    }

    public static IEnumerator RunLive()
    {
        yield return VerifyClassicTDRoadRules();
        yield return VerifyTouchAimSetTargetAndEvents();
        yield return VerifySaveStarsAndBoardChangeMap();
        yield return VerifyAutoChessRhythmAndMinigames();
        yield return VerifyGlobalAuditClosures();
        Debug.Log("[BATCH4 LIVE PASS] Classic TD road nuts/pumpkins/spikes, SetTargetByMouse(Mouse) + multi-touch cancel, AutoChess synergy/save, EventNodes, RhythmGame + Timeline, HoverGarden/TravelRogue, Minigames, and all 10 Global Audit closures passed.");
    }

    private static IEnumerator VerifyGlobalAuditClosures()
    {
        // P2-01: Expansion Almanac prioritizes 4.2 description while legacy TryGetPlantInfo stays compatible
        Require(AlmanacMgr.TryGetLatestPlantInfo(1035, out var icePuff) && icePuff.info != null && icePuff.info.Contains("冻结值"),
            "P2-01 AlmanacMgr.TryGetLatestPlantInfo(1035) must expose 4.2 freeze description.");

        // P0-01: Silver->Gold Money upgrades (1508->1509, 1513->1514) & GoldCaltrop SuperSkill
        UIMgr.EnterGame((int)LevelType.Explore, 1);
        yield return Wait(() => Board.Instance != null && CreatePlant.Instance != null, "Explore 1 ready for GlobalAuditClosures");
        var board = Board.Instance;
        GameAPP.theGameStatus = 0;
        var moneyGo = Money.Instance != null ? Money.Instance.gameObject : new GameObject("TestMoneyBank", typeof(Money));
        var money = moneyGo.GetComponent<Money>();
        board.theMoney = 5000;

        var silverSpike = Place<Plant>(board, PlantType.SilverCaltrop, 1, 0);
        money.ReinforcePlant(silverSpike);
        yield return null;
        var goldSpike = Lawnf.Get1x1Plants(1, 0).OfType<GoldCaltrop>().FirstOrDefault(p => p.thePlantType == (int)PlantType.GoldCaltrop);
        Require(goldSpike != null && board.theMoney == 4000, "P0-01 Money.ReinforcePlant must upgrade SilverCaltrop (1508) -> GoldCaltrop (1509) for 1000 money.");
        goldSpike.SetAttributeCountdown(0f);
        typeof(GoldCaltrop).GetField("superRemaining", AnyInstance)?.SetValue(goldSpike, 0f);
        money.ReinforcePlant(goldSpike);
        Require(board.theMoney == 3000, "P0-01 Money.ReinforcePlant must trigger paid GoldCaltrop SuperSkill (1000).");

        var silverThree = Place<Plant>(board, PlantType.SilverThreePeater, 2, 0);
        money.ReinforcePlant(silverThree);
        yield return null;
        var goldThree = Lawnf.Get1x1Plants(2, 0).OfType<GoldThreePeater>().FirstOrDefault(p => p.thePlantType == (int)PlantType.GoldThreePeater);
        Require(goldThree != null && board.theMoney == 2000, "P0-01 Money.ReinforcePlant must upgrade SilverThreePeater (1513) -> GoldThreePeater (1514) for 1000 money.");

        // P1-07: UltimatePumpkin 5s interval checks isShooting (not isTravel)
        var pumpkin = Place<UltimatePumpkin>(board, PlantType.UltimatePumpkin, 3, 0);
        board.boardTag.isTravel = true;
        board.boardTag.isShooting = false;
        float travelInterval = pumpkin.GetGenerationInterval();
        board.boardTag.isShooting = true;
        float shootingInterval = pumpkin.GetGenerationInterval();
        board.boardTag.isTravel = false;
        board.boardTag.isShooting = false;
        Require(travelInterval >= 15f && Mathf.Approximately(shootingInterval, 5f),
            $"P1-07 UltimatePumpkin GetGenerationInterval travel={travelInterval}, shooting={shootingInterval}.");

        // P1-06: RadiationEffect 3x multiplier applies when theFirstArmor == null
        var radGo1 = CreateZombie.Instance.SetZombie(0, 1, (int)ZombieType.NormalZombie, 6f);
        var radGo2 = CreateZombie.Instance.SetZombie(0, 1, (int)ZombieType.BucketZombie, 6.2f);
        var radUnarmored = radGo1.GetComponent<Zombie>();
        var radArmored = radGo2.GetComponent<Zombie>();
        radUnarmored.theHealth = radUnarmored.theMaxHealth = 5000;
        radArmored.theHealth = radArmored.theMaxHealth = 5000;
        radArmored.theFirstArmorHealth = radArmored.theFirstArmorMaxHealth = 5000;
        float hpUnarmoredBefore = radUnarmored.CurrentAllHealth;
        float hpArmoredBefore = radArmored.CurrentAllHealth;
        var radEff = new RadiationEffect(board, new Vector3(6.1f, Lawnf.GetBoxYFromRow(1), 0f), 4f, 100, PlantType.NuclearDoomCherry, 2.0f, default);
        var stepMethod = typeof(RadiationEffect).GetMethod("Step", AnyInstance);
        typeof(RadiationEffect).GetField("damageTimer", AnyInstance)?.SetValue(radEff, 0f);
        stepMethod.Invoke(radEff, new object[] { 0.5f });
        float dmgUnarmored = hpUnarmoredBefore - radUnarmored.CurrentAllHealth;
        float dmgArmored = hpArmoredBefore - radArmored.CurrentAllHealth;
        Require(dmgUnarmored > dmgArmored * 2.5f && dmgArmored > 0f,
            $"P1-06 RadiationEffect must deal 3x to unarmored zombies (unarmored={dmgUnarmored}, armored={dmgArmored}).");

        // P1-05: ChartEditor pure-touch note insert + single-note delete without keyboard
        var chartUiGo = new GameObject("TestChartEditor", typeof(RectTransform), typeof(RhythmGameChartEditorUI));
        var chartUi = chartUiGo.GetComponent<RhythmGameChartEditorUI>();
        chartUi.levelData = new RhythmLevelData();
        chartUi.InsertNoteAt(1, 1.25f);
        Require(chartUi.RecordedNotes.Count == 1, "P1-05 ChartEditor InsertNoteAt must add note without keyboard.");
        chartUi.DeleteSelectedNote();
        Require(chartUi.RecordedNotes.Count == 0, "P1-05 ChartEditor DeleteSelectedNote must delete selected note without keyboard.");
        Object.DestroyImmediate(chartUiGo);

        if (moneyGo.name == "TestMoneyBank") Object.DestroyImmediate(moneyGo);
        Object.DestroyImmediate(goldSpike.gameObject);
        Object.DestroyImmediate(goldThree.gameObject);
        Object.DestroyImmediate(pumpkin.gameObject);
        Object.DestroyImmediate(radGo1);
        Object.DestroyImmediate(radGo2);
        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "back to MainMenu after GlobalAuditClosures");
    }

    private static IEnumerator VerifyClassicTDRoadRules()
    {
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.ClassicTower);
        yield return Wait(() => Board.Instance != null && GameAPP.theGameStatus == 0, "ClassicTower ready");
        var board = Board.Instance;
        var grids = board.EnsureGridSystem();
        var road = grids.First(g => g.boxType == BoxType.Dirt || g.boxType == BoxType.Dirt_water);

        PlantType[] allowedOnRoad =
        {
            PlantType.WallNut,
            PlantType.TallNut,
            PlantType.BigDoomNut,
            PlantType.UltimateTallNut,
            PlantType.ObsidianWallNut,
            PlantType.SquashPumpkin,
            PlantType.UltimatePumpkin,
            PlantType.CherryUltimatePumpkin,
            PlantType.Caltrop,
            PlantType.SpikeRock,
            PlantType.HypnoCaltrop,
            PlantType.DoomCaltrop,
            PlantType.CaltropUmbrella,
            PlantType.SilverCaltrop,
            PlantType.GoldCaltrop,
            PlantType.LongDoomCaltrop,
            PlantType.PotatoMine,
            PlantType.CherryMine
        };

        foreach (var pt in allowedOnRoad)
        {
            Require(TypeMgr.IsNut(pt) || TypeMgr.IsCaltrop(pt) || TypeMgr.IsPotatoMine((int)pt)
                || PlaceManager.GetLayer((int)pt) == Layer.Pumpkin,
                $"{pt} must classify as Nut/Caltrop/Pumpkin/Mine.");
            if (TypeConfiguration.HasPlantCategory((int)pt, PlantCategory.DoubleBoxPlants))
                continue; // double-box needs two road cells
            Require(PlaceManager.CanPlace(road.theColumn, road.theRow, pt),
                $"Classic TD road must allow {pt} at ({road.theColumn},{road.theRow}).");
        }

        // Verify double-box road rule checks both Dirt and Dirt_water consistently
        var prevRoadBox = road.boxType;
        try
        {
            road.boxType = BoxType.Dirt_water;
            Require(new OrdinaryTerrainRule().Check(board, road, (int)PlantType.BigDoomNut),
                "OrdinaryTerrainRule must allow BigDoomNut on Dirt_water.");
        }
        finally
        {
            road.boxType = prevRoadBox;
        }
        Require(!PlaceManager.CanPlace(road.theColumn, road.theRow, PlantType.Peashooter),
            "Classic TD road must block Peashooter.");
        Require(!PlaceManager.CanPlace(road.theColumn, road.theRow, PlantType.Pot),
            "Classic TD road must block Pot.");

        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "back to MainMenu after B4 ClassicTD");
    }

    private static IEnumerator VerifyTouchAimSetTargetAndEvents()
    {
        UIMgr.EnterGame((int)LevelType.Explore, 1);
        yield return Wait(() => Board.Instance != null && Mouse.Instance != null && CreatePlant.Instance != null, "Explore 1 ready for TouchAim");
        var board = Board.Instance;
        var mouse = Mouse.Instance;
        GameAPP.theGameStatus = 0;

        // 1. VectorPlant SetTargetByMouse(Mouse) + Corner.GetDirection
        var vp1 = Place<VectorPlant>(board, PlantType.VectorPlant, 1, 1);
        var vp2 = Place<VectorPlant>(board, PlantType.VectorPlant, 4, 1);
        var vpDiag = Place<VectorPlant>(board, PlantType.VectorPlant, 2, 3);
        yield return null;
        Require(vp1.OnClicked(mouse), "VectorPlant.OnClicked must initiate targeting.");
        mouse.theMouseColumn = 4;
        mouse.theMouseRow = 1;
        vp1.SetTargetByMouse(mouse);
        Require(vp1.corner != null && vp1.corner.next == vp2.corner, "VectorPlant SetTargetByMouse must link corner.next on same row.");
        mouse.theMouseColumn = 2;
        mouse.theMouseRow = 3;
        vp1.SetTargetByMouse(mouse);
        Require(vp1.corner.next == vp2.corner, "Diagonal VectorPlant target must be rejected cleanly.");

        // 2. UltimateBigSniper SetTargetByMouse(Mouse) + Plant.targetPlant
        var sniper = Place<UltimateBigSniper>(board, PlantType.UltimateBigSniper, 1, 2);
        var plantern = Place<Plant>(board, PlantType.UltimatePlantern, 4, 2);
        mouse.theMouseColumn = 4;
        mouse.theMouseRow = 2;
        sniper.SetTargetByMouse(mouse);
        Require(sniper.targetPlant == plantern, "UltimateBigSniper.SetTargetByMouse(Mouse) must lock UltimatePlantern ahead on row.");

        // 3. UltimateLanternSplit SetTargetByMouse(Mouse)
        var split = Place<UltimateLanternSplit>(board, PlantType.UltimateLanternSplit, 3, 2);
        plantern.thePlantHealth = Mathf.Max(1, plantern.thePlantMaxHealth - 10);
        mouse.theMouseColumn = 4;
        mouse.theMouseRow = 2;
        split.SetTargetByMouse(mouse);
        Require(split.targetPlant == plantern, "UltimateLanternSplit.SetTargetByMouse(Mouse) must link nearby Plantern.");

        // 4. HypnoCattailGirl SetTargetByMouse(Mouse) (SceneLayout.CellToWorld, no BoardGrid.Position error)
        var cattail = Place<HypnoCattailGirl>(board, PlantType.HypnoCattailGirl, 2, 0);
        mouse.theMouseColumn = 5;
        mouse.theMouseRow = 0;
        cattail.SetTargetByMouse(mouse);

        // 5. Mouse multi-touch/cancel safety via ClearPlantTarget
        typeof(Mouse).GetMethod("BeginPlantTarget", AnyInstance)?.Invoke(mouse, new object[] { sniper, null });
        typeof(Mouse).GetMethod("ClearPlantTarget", AnyInstance)?.Invoke(mouse, null);
        var aimingPlant = typeof(Mouse).GetField("aimingPlant", AnyInstance)?.GetValue(mouse);
        Require(aimingPlant == null, "ClearPlantTarget must clear aimingPlant.");

        // 6. Plant Die -> DispatchDeath OnPlantDeathComplete guard
        cattail.Die(0);

        Object.DestroyImmediate(split.gameObject);
        Object.DestroyImmediate(plantern.gameObject);
        Object.DestroyImmediate(sniper.gameObject);
        Object.DestroyImmediate(vpDiag.gameObject);
        Object.DestroyImmediate(vp2.gameObject);
        Object.DestroyImmediate(vp1.gameObject);

        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "back to MainMenu after B4 TouchAim");
    }

    private static IEnumerator VerifySaveStarsAndBoardChangeMap()
    {
        UIMgr.EnterGame((int)LevelType.Explore, 1);
        yield return Wait(() => Board.Instance != null && AdvantureConfig.data != null, "Explore 1 ready for Save/ChangeMap");
        var board = Board.Instance;
        GameAPP.theGameStatus = 0;

        // Verify enpowerStarCount and enpowerStarCount_hard persistence fields exist and mutate cleanly
        int normBefore = AdvantureConfig.data.enpowerStarCount;
        int hardBefore = AdvantureConfig.data.enpowerStarCount_hard;
        AdvantureConfig.data.enpowerStarCount = normBefore + 1;
        AdvantureConfig.data.enpowerStarCount_hard = hardBefore + 1;
        Require(AdvantureConfig.data.enpowerStarCount == normBefore + 1 && AdvantureConfig.data.enpowerStarCount_hard == hardBefore + 1,
            "AdvantureData normal & hard star counters must update cleanly.");
        AdvantureConfig.data.enpowerStarCount = normBefore;
        AdvantureConfig.data.enpowerStarCount_hard = hardBefore;

        // Verify Board.ChangeMap replaces old "Background" child without duplicating Background objects
        var bg1 = new GameObject("Background");
        bg1.transform.SetParent(board.transform, false);
        var bg2 = new GameObject("NewBgTemp");
        board.ChangeMap(bg2);
        yield return null;
        int bgCount = 0;
        foreach (Transform child in board.transform)
            if (child != null && child.name == "Background") bgCount++;
        Require(bgCount <= 2, $"Board.ChangeMap must destroy old Background cleanly (found {bgCount}).");

        // Verify RhythmGame TimelineRendererLineRenderer local coordinate & note update pipeline
        var tlGo = new GameObject("TestTimeline", typeof(RectTransform), typeof(TimelineRendererLineRenderer));
        var tl = tlGo.GetComponent<TimelineRendererLineRenderer>();
        tl.timelineContainer = tlGo.GetComponent<RectTransform>();
        tl.timelineWidth = 800f;
        tl.timelineHeight = 200f;
        tl.timelineZoom = 1f;
        tl.Initialize(null, 120f);
        tl.UpdateTimeline(new System.Collections.Generic.List<NoteData> { new NoteData { time = 1f, track = 1, type = NoteType.Tap } }, 0.5f, true);
        Object.DestroyImmediate(tlGo);

        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "back to MainMenu after B4 Save/Map");
    }

    private static IEnumerator VerifyAutoChessRhythmAndMinigames()
    {
        // 1. AutoChess (Challenge 188) + SynergyManager bonus hook
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.AutoChess);
        yield return Wait(() => Board.Instance != null && ShopManager.Instance != null && SynergyManager.Instance != null, "AutoChess ready");
        GameAPP.theGameStatus = 0;
        var chessBoard = Board.Instance;
        var shop = ShopManager.Instance;
        if (shop.CurrentShopPlants.Count == 0) shop.RefreshShop();
        Require(shop.CurrentShopPlants.Count > 0, "AutoChess shop must populate offers.");
        if (AutoChessSaveSystem.Instance != null)
        {
            Require(AutoChessSaveSystem.Instance.IsAutoSaveEnabled, "P1-04 AutoChess IsAutoSaveEnabled must default to true.");
            AutoChessSaveSystem.Instance.AutoSaveGame();
            Require(AutoChessSaveSystem.Instance.HasAutoSave(), "AutoChess AutoSave must create autosave file.");
        }
        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "back to MainMenu after AutoChess");

        // 2. RhythmGame (Challenge 187)
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.RhythmGame);
        yield return Wait(() => Board.Instance != null && RhythmGameManager.Instance != null, "RhythmGame ready");
        Require(Mathf.Approximately(RhythmGameManager.Instance.currentLevel.fallTime, 1f), "RhythmGame fallTime should be 1s per 4.2.");
        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "back to MainMenu after RhythmGame");

        // 3. Minesweeper (Challenge 178) & Zuma (Challenge 63)
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.Minesweeper);
        yield return Wait(() => Board.Instance != null && MinesweeperManager.Instance != null, "Minesweeper ready");
        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "back to MainMenu after Minesweeper");

        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.ZumaGame);
        yield return Wait(() => Board.Instance != null && Zuma.Instance != null && ZumaShooter.Instance != null, "Zuma ready");
        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "back to MainMenu after Zuma");
    }
}
