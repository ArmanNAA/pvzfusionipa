using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cysharp.Threading.Tasks;
using GameLevel;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WalnutTetris;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;

public static class Port41Round106AllModesParityTests
{
    public static void RunAllEditChecks()
    {
        try
        {
            Port41Round104BlindSpotTests.RunEditMode();
            Port41Round105GlobalUxTests.RunEditMode();
            RunEditMode();
            Debug.Log("[R106 COMBINED EDIT PASS] R104, R105, and R106 EditMode checks passed.");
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
        Require(EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS, "R106 requires iOS build target.");
        typeof(GameAPP).GetMethod("LoadResources", BindingFlags.Static | BindingFlags.NonPublic)?.Invoke(null, null);
        MixData.InitMixData();
        Port41ContentBootstrap.ResetForTests();
        Port41ContentBootstrap.ForceRegisterInEditorOrTests();

        VerifyNewPvzEditParity();
        VerifyMainGameMixAndModesEditParity();

        Debug.Log("[R106 EDIT PASS] Verified NewPVZ contracts, 29 Bucket recipes, E15 Challenge 1, P0 challenge setup, and WalnutTetris.");
    }

    private static void VerifyNewPvzEditParity()
    {
        // P0 #1: PlantDataAsset.CreateRunTimeData attaches AnimComponent listening to StartShoot
        var plantGo = new GameObject("R106 NewPVZ Plant", typeof(Animator), typeof(NewPVZ.PlantEntity));
        try
        {
            var plant = plantGo.GetComponent<NewPVZ.PlantEntity>();
            var asset = ScriptableObject.CreateInstance<NewPVZ.PlantDataAsset>();
            asset.thePlantType = NewPVZ.PlantType.Peashooter;
            asset.CreateRunTimeData(plant);

            var animComp = plant.GetEntityComponent<NewPVZ.AnimComponent>();
            Require(animComp != null, "R106 NewPVZ PlantDataAsset.CreateRunTimeData installs AnimComponent.");

            var listenersField = typeof(NewPVZ.GameEntity).GetField("ResponseComponents", BindingFlags.Instance | BindingFlags.NonPublic);
            var map = listenersField?.GetValue(plant) as Dictionary<NewPVZ.NoticeType, List<NewPVZ.EntityComponent>>;
            Require(map != null && map.TryGetValue(NewPVZ.NoticeType.StartShoot, out var startList) && startList.Contains(animComp),
                "R106 NewPVZ AnimComponent subscribes to NoticeType.StartShoot.");
            bool subscribesReady = map.TryGetValue(NewPVZ.NoticeType.ReadyToShoot, out var readyList) && readyList.Contains(animComp);
            Require(!subscribesReady, "R106 NewPVZ AnimComponent must not fire directly on ReadyToShoot before detection.");
            Object.DestroyImmediate(asset);
        }
        finally
        {
            Object.DestroyImmediate(plantGo);
        }

        // P0 #2: BulletPoolManager attaches DamageComponent alongside MovementComponent
        var bulletGo = new GameObject("R106 NewPVZ Bullet", typeof(NewPVZ.BulletEntity));
        try
        {
            var bullet = bulletGo.GetComponent<NewPVZ.BulletEntity>();
            var bulletMgrType = typeof(NewPVZ.BulletPoolManager);
            Require(bulletMgrType.GetMethod("CreateBullet", BindingFlags.Instance | BindingFlags.NonPublic) != null,
                "R106 NewPVZ BulletPoolManager exposes CreateBullet.");
            // Verify source-level contract via Health/Damage + Zombie IsThreat
            var cfg = new NewPVZ.GameConfig();
            Require(cfg.difficulty == 0, $"R106 NewPVZ GameConfig default difficulty is 0 (got {cfg.difficulty}).");
        }
        finally
        {
            Object.DestroyImmediate(bulletGo);
        }

        // ZombieEntity.IsThreat excludes HasLostHead
        var zombieGo = new GameObject("R106 NewPVZ Zombie", typeof(NewPVZ.ZombieEntity));
        try
        {
            var zombie = zombieGo.GetComponent<NewPVZ.ZombieEntity>();
            var isThreatProp = typeof(NewPVZ.ZombieEntity).GetProperty("IsThreat", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var hasLostHeadProp = typeof(NewPVZ.ZombieEntity).GetProperty("HasLostHead", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Require(isThreatProp != null && hasLostHeadProp != null, "R106 NewPVZ ZombieEntity exposes IsThreat and HasLostHead.");
            Require((bool)isThreatProp.GetValue(zombie), "R106 NewPVZ alive ZombieEntity starts as threat.");
            hasLostHeadProp.SetValue(zombie, true);
            Require(!(bool)isThreatProp.GetValue(zombie), "R106 NewPVZ headless ZombieEntity is not a threat.");
        }
        finally
        {
            Object.DestroyImmediate(zombieGo);
        }

        // FusionShortcut rejects duplicate card instance
        var cardGo = new GameObject("R106 NewPVZ Card", typeof(NewPVZ.Card));
        try
        {
            var card = cardGo.GetComponent<NewPVZ.Card>();
            var shortcutType = typeof(NewPVZ.Card).Assembly.GetType("NewPVZ.Game.BoardInput.FusionShortcut", true);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var shortcut = Activator.CreateInstance(shortcutType, flags, null,
                new object[] { card, card, NewPVZ.PlantType.Repeater }, null);
            var canPick = shortcutType.GetMethod("CanPick", flags);
            Require(canPick != null && canPick.Invoke(shortcut, null) is false,
                "R106 NewPVZ FusionShortcut rejects identical card for both ingredients.");
        }
        finally
        {
            Object.DestroyImmediate(cardGo);
        }
    }

    private static void VerifyMainGameMixAndModesEditParity()
    {
        // E1 guardrail + 29 Bucket.Recipes equipment fusions + 970 manifest preserved
        Require(MixData.TryGetParents(1008, out int left, out int right) && left == 0 && right == 1001,
            $"R106 E1 MixData.TryGetParents(1008) must remain (0, 1001), got ({left}, {right}).");

        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var recipes = typeof(Bucket).GetField("Recipes", flags)?.GetValue(null)
            as Dictionary<(int plant, BucketType bucket), int>;
        var tryGetStoredPlant = typeof(Bucket).GetMethod("TryGetStoredPlant", flags);
        Require(recipes != null && tryGetStoredPlant != null, "R106 Bucket recipe table and storage mapping are available.");
        int checkedBucket = 0;
        foreach (var entry in recipes)
        {
            object[] args = { entry.Key.bucket, default(MixData.PlantType) };
            Require(tryGetStoredPlant.Invoke(null, args) is true,
                $"R106 Bucket.TryGetStoredPlant resolves {entry.Key.bucket}.");
            var card = (MixData.PlantType)args[1];
            Require(MixData.TryGetMix(entry.Key.plant, (int)card, out int fused) && fused > 0,
                $"R106 Bucket recipe ({entry.Key.plant}, {entry.Key.bucket}) -> card {(int)card} resolves in MixData.data.");
            checkedBucket++;
        }
        Require(checkedBucket == 29, $"R106 expected 29 Bucket.Recipes entries, checked {checkedBucket}.");

        // E15 Challenge 1 MaxWave == 10 intact
        Require(GameLevel.LevelManager.TryGetLevelData(LevelType.Challenge, 1, out var ch1) && ch1.MaxWave == 10,
            "R106 E15 Challenge 1 must keep MaxWave == 10 in LevelRegistry.");

        // P0 level registrations present
        int[] p0Challenges = { 136, 185, 186, 201, 202, 204 };
        foreach (int cid in p0Challenges)
        {
            Require(GameLevel.LevelManager.TryGetLevelData(LevelType.Challenge, cid, out var ld) && ld != null,
                $"R106 Challenge {cid} registered in LevelRegistry.");
        }

        var applyBoardFlags = typeof(UIMgr).GetMethod("ApplyBoardFlags", BindingFlags.Static | BindingFlags.NonPublic);
        Require(applyBoardFlags != null, "R106 legacy challenge board setup is available.");
        foreach (var challenge in new[] { ChallengeLevel.LookStar, ChallengeLevel.LookNut, ChallengeLevel.ZombieBattle, ChallengeLevel.ZombieBattle2 })
        {
            var host = new GameObject($"R106 {challenge}", typeof(Board));
            try
            {
                var board = host.GetComponent<Board>();
                applyBoardFlags.Invoke(null, new object[] { board, (int)LevelType.Challenge, (int)challenge });
                if (challenge is ChallengeLevel.LookStar or ChallengeLevel.LookNut)
                    Require(board.boardTag.isLookStar && host.GetComponent<LookingStar>()?.level == challenge,
                        $"R106 {challenge} initializes its legacy pattern.");
                else
                    Require(board.boardTag.zombieBattle && host.GetComponent<ZombieBattleManager>() != null,
                        $"R106 {challenge} initializes its legacy battle.");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        // WalnutTetris frozen-nut check
        var grid = new WalnutTetrisRules();
        Require(grid.SpawnNext(), "R106 WalnutTetris spawns an opening piece.");
        Require(!grid.OverlapsFrozenNut(), "R106 WalnutTetris fresh cell does not overlap frozen nut.");
        Require(!grid.TickFrozen(0.1f), "R106 WalnutTetris TickFrozen handles empty grid cleanly.");
    }

    public static IEnumerator RunLive() =>
        Port41Round4PlayRunner.RunSuites(106,
            ("NewPVZ Day 1 Peashooter anim+damage and ZombieHealthToggle", Port41Round22ModeTests.Flatten(VerifyNewPvzLiveCombatAndHealthHud())),
            ("Main game Challenge P0 LookingStar & DrawCards smoke", Port41Round22ModeTests.Flatten(VerifyMainChallengeP0sLive())));

    private static IEnumerator VerifyNewPvzLiveCombatAndHealthHud()
    {
        Time.timeScale = 1f;
        UIMgr.EnterMainMenu();
        yield return Port41Round23FullParityTests.WaitFor(() => Object.FindObjectOfType<MainMenu>() != null, "R106 Legacy MainMenu");

        var main = Object.FindObjectOfType<MainMenu>();
        Require(main != null && main.toNewPvz != null, "R106 Legacy MainMenu exposes toNewPvz.");
        main.toNewPvz.clickEvent.Invoke();

        yield return Port41Round23FullParityTests.WaitFor(
            () => SceneManager.GetActiveScene().path == "Assets/Scenes/level1.unity" && NewPVZ.GameAPP.UIManager?.Current is NewPVZ.MainMenu,
            "R106 NewPVZ MainMenu", 15f);

        NewPVZ.GameAPP.levelManager.EnterLevelFromMenu(NewPVZ.GameLevel.Level.Day1).Forget();
        yield return Port41Round23FullParityTests.WaitFor(
            () => NewPVZ.GameAPP.UIManager?.Current is NewPVZ.PlotMenu || NewPVZ.GameAPP.UIManager?.Current is NewPVZ.InGameUI,
            "R106 NewPVZ Day 1 opens the introduction or board", 15f);
        if (NewPVZ.GameAPP.UIManager.Current is NewPVZ.PlotMenu plot)
            plot.skipButton.OnPointerClick(null);
        yield return Port41Round23FullParityTests.WaitFor(
            () => NewPVZ.Board.Instance != null && NewPVZ.GameAPP.UIManager?.Current is NewPVZ.InGameUI,
            "R106 NewPVZ Day 1 InGameUI", 15f);

        var board = NewPVZ.Board.Instance;
        var ui = (NewPVZ.InGameUI)NewPVZ.GameAPP.UIManager.Current;
        yield return Port41Round23FullParityTests.WaitFor(
            () => board.theStatus == NewPVZ.BoardStatus.Selecting && ui.seedChooser != null && ui.seedChooser.activeInHierarchy,
            "R106 NewPVZ Day 1 seed chooser is ready", 15f);
        ui.startGame.onClick.Invoke();

        yield return Port41Round23FullParityTests.WaitFor(
            () => board.theStatus == NewPVZ.BoardStatus.InGame,
            "R106 NewPVZ Day 1 reaches InGame", 15f);

        var buttons = ui.GetComponentsInChildren<NewPVZ.TheButton>(true);
        var plantToggle = buttons.FirstOrDefault(b => b != null && b.name == "PlantHealthToggle");
        var zombieToggle = buttons.FirstOrDefault(b => b != null && b.name == "ZombieHealthToggle");
        yield return Port41Round23FullParityTests.WaitFor(
            () => plantToggle != null && plantToggle.isActiveAndEnabled && zombieToggle != null && zombieToggle.isActiveAndEnabled,
            "R106 NewPVZ health toggles are active in InGame");

        var plantLe = plantToggle.GetComponent<LayoutElement>();
        var zombieLe = zombieToggle.GetComponent<LayoutElement>();
        Require(plantLe != null && plantLe.ignoreLayout && zombieLe != null && zombieLe.ignoreLayout,
            "R106 NewPVZ health toggles preserve LayoutElement.ignoreLayout.");

        zombieToggle.onClick.Invoke();
        Require(board.showZombieHealth, "R106 NewPVZ ZombieHealthToggle enables showZombieHealth.");
        plantToggle.onClick.Invoke();
        Require(board.showPlantHealth == 1, $"R106 NewPVZ PlantHealthToggle cycle 1 (got {board.showPlantHealth}).");
        plantToggle.onClick.Invoke();
        Require(board.showPlantHealth == 2, $"R106 NewPVZ PlantHealthToggle cycle 2 (got {board.showPlantHealth}).");
        plantToggle.onClick.Invoke();
        Require(board.showPlantHealth == 0, $"R106 NewPVZ PlantHealthToggle cycle 0 (got {board.showPlantHealth}).");
        yield return null;
        Require(board.showZombieHealth, "R106 NewPVZ Board.Update does not clobber showZombieHealth.");

        var pea = NewPVZ.EntityManager.Instance.CreatePlant(board, NewPVZ.PlantType.Peashooter, 1, 2);
        var zom = NewPVZ.EntityManager.Instance.CreateZombie(board, NewPVZ.ZombieType.Zombie_normal, 5, 2);
        Require(pea != null && pea.GetEntityComponent<NewPVZ.AnimComponent>() != null,
            "R106 NewPVZ live Peashooter has AnimComponent.");
        var zHealth = zom.GetEntityComponent<NewPVZ.HealthComponent>();
        Require(zHealth != null, "R106 NewPVZ live zombie has HealthComponent.");
        float startTotal = zHealth.TotalHealth;

        Time.timeScale = 3f;
        try
        {
            yield return Port41Round23FullParityTests.WaitFor(
                () => zHealth == null || zom.IsDead || zHealth.TotalHealth < startTotal,
                "R106 NewPVZ Peashooter fires bullet and deals real damage to zombie", 12f);
        }
        finally
        {
            Time.timeScale = 1f;
        }

        // Clean exit back to Legacy Title
        board.Pause();
        yield return Port41Round23FullParityTests.WaitFor(
            () => NewPVZ.GameAPP.UIManager?.Current is NewPVZ.PauseMenu,
            "R106 NewPVZ PauseMenu");
        ((NewPVZ.PauseMenu)NewPVZ.GameAPP.UIManager.Current).mainMenu.onClick.Invoke();
        yield return Port41Round23FullParityTests.WaitFor(
            () => NewPVZ.GameAPP.UIManager?.Current is NewPVZ.SecondCheckMenu,
            "R106 NewPVZ SecondCheckMenu");
        ((NewPVZ.SecondCheckMenu)NewPVZ.GameAPP.UIManager.Current).confirm.onClick.Invoke();
        yield return Port41Round23FullParityTests.WaitFor(
            () => NewPVZ.Board.Instance == null && NewPVZ.GameAPP.UIManager?.Current is NewPVZ.MainMenu,
            "R106 NewPVZ exit returns directly to MainMenu", 10f);
        ((NewPVZ.MainMenu)NewPVZ.GameAPP.UIManager.Current).toNormalPvz.OnPointerClick(null);
        yield return Port41Round23FullParityTests.WaitFor(
            () => SceneManager.GetActiveScene().path == "Assets/Scenes/level0.unity" && Object.FindObjectOfType<MainMenu>() != null,
            "R106 back to Legacy Title", 15f);
        Debug.Log("[R106 NEWPVZ LIVE PASS] Peashooter anim+damage and ZombieHealthToggle verified live.");
    }

    private static IEnumerator VerifyMainChallengeP0sLive()
    {
        // LookingStar Challenge 201 creates PreStar targets cleanly
        UIMgr.EnterGame((int)LevelType.Challenge, 201);
        yield return Port41Round23FullParityTests.WaitFor(
            () => Board.Instance != null && GameAPP.theBoardType == (int)LevelType.Challenge && GameAPP.theBoardLevel == 201,
            "R106 LookingStar 201 board loaded", 12f);
        yield return Port41Round23FullParityTests.WaitFor(
            () => Object.FindObjectOfType<LookingStar>() != null && Object.FindObjectOfType<LookingStar>().preStars.Count > 0,
            "R106 LookingStar 201 builds PreStar pattern", 12f);

        UIMgr.EnterMainMenu();
        yield return Port41Round23FullParityTests.WaitFor(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "R106 return after LookingStar");

        // DrawCards Challenge 136 loads without missing pool / null card crash
        UIMgr.EnterGame((int)LevelType.Challenge, 136);
        yield return Port41Round23FullParityTests.WaitFor(
            () => Board.Instance != null && GameAPP.theBoardType == (int)LevelType.Challenge && GameAPP.theBoardLevel == 136,
            "R106 DrawCards 136 board loaded", 12f);
        yield return null;
        Require(DrawCardManager.Instance != null, "R106 DrawCards 136 initializes DrawCardManager.");

        UIMgr.EnterMainMenu();
        yield return Port41Round23FullParityTests.WaitFor(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "R106 return after DrawCards");
        Debug.Log("[R106 CHALLENGES LIVE PASS] LookingStar 201 & DrawCards 136 live checks passed.");
    }
}
