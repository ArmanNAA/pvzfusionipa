using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using PlantType = MixData.PlantType;

public static class Port42Batch1VerificationTests
{
    private const string LegacyScene = "Assets/Scenes/level0.unity";
    private const string NewScene = "Assets/Scenes/level1.unity";

    private static void Require(bool cond, string msg)
    {
        if (!cond) throw new InvalidOperationException("[Batch1 FAIL] " + msg);
    }

    private static IEnumerator Wait(Func<bool> pred, string desc, float timeoutSec = 18f)
    {
        float deadline = Time.realtimeSinceStartup + timeoutSec;
        while (!pred())
        {
            if (Time.realtimeSinceStartup > deadline)
                throw new TimeoutException($"[Batch1 TIMEOUT] Waiting for: {desc}");
            yield return null;
        }
    }

    public static IEnumerator RunLive()
    {
        yield return VerifyGlobalCombatAndMixData();
        yield return VerifyNewPvzParallelUniverse();
        Debug.Log("[BATCH1 LIVE PASS] Global zombie stats, armor, MixData, bullets, mower, dolphin, and NewPVZ end-to-end passed.");
    }

    private static IEnumerator VerifyGlobalCombatAndMixData()
    {
        UIMgr.EnterGame((int)LevelType.Explore, 1);
        yield return Wait(() => Board.Instance != null && CreateZombie.Instance != null && CreateBullet.Instance != null, "legacy board ready");
        var board = Board.Instance;
        GameAPP.theGameStatus = 0;

        // 1. Verify MixData fixes (4 conflicts + 12 removed reverse/stale keys)
        Require(MixData.data[2, 4] == 1162 && MixData.data[4, 2] == 1162, "Cherry+PotatoMine must produce CherryPotatoMine (1162).");
        Require(MixData.data[6, 7] == 1396, "(6,7) must produce 1396.");
        Require(MixData.data[6, 9] == 1397, "(6,9) must produce 1397.");
        int[,] removedPairs = {
            {1034, 6}, {10, 1027}, {1070, 1037}, {10, 1067}, {16, 1067}, {16, 1027},
            {16, 1060}, {10, 1060}, {1059, 1054}, {1054, 1059}, {1046, 1026}, {1026, 1046}
        };
        for (int i = 0; i < removedPairs.GetLength(0); i++)
        {
            int a = removedPairs[i, 0], b = removedPairs[i, 1];
            Require(MixData.data[a, b] == 0, $"MixData[{a},{b}] should be 0 (got {MixData.data[a, b]}).");
        }

        // 2. Verify registered land zombies spawn with exact ZombieData stats
        var spotChecks = new Dictionary<int, int>
        {
            [15] = 3000,   // Gargantuar
            [16] = 6000,   // RedGargantuar
            [212] = 32000, // UltimateGargantuar
            [220] = 64000, // UltimateSnowZombie
            [205] = 12000, // JacksonDriver
            [229] = 48000, // UltimateJacksonDriver
            [302] = 12000, // Submarine_c
            [216] = 15000, // UltimateKirovZombie
            [44] = 45000,  // ZombieBoss
            [222] = 90000, // HorseBoss
            [234] = 90000, // FootballBoss
        };
        int checkedZombies = 0;
        foreach (int zId in GameAPP.zombiePrefab.GetRegisteredIds())
        {
            if (zId == 11 || zId == 12 || zId == 13 || zId == 14 || zId == 17 || zId == 19 || zId == 200 || TypeMgr.WaterZombie((ZombieType)zId))
                continue;
            var expected = ZombieDataManager.GetZombieData((ZombieType)zId);
            Require(expected != null, $"ZombieData missing for {zId}.");
            var zGo = CreateZombie.Instance.SetZombie(0, zId, 7f, false);
            Zombie z = zGo != null ? zGo.GetComponent<Zombie>() : null;
            Require(z != null, $"SetZombie failed for {zId}.");
            Require(z.theMaxHealth == expected.theMaxHealth, $"Zombie {zId} MaxHealth {z.theMaxHealth} != {expected.theMaxHealth}.");
            Require(z.theAttackDamage == expected.theAttackDamage, $"Zombie {zId} AttackDamage {z.theAttackDamage} != {expected.theAttackDamage}.");
            Require(z.theFirstArmorMaxHealth == expected.theFirstArmorMaxHealth, $"Zombie {zId} Armor1 {z.theFirstArmorMaxHealth} != {expected.theFirstArmorMaxHealth}.");
            Require(z.theSecondArmorMaxHealth == expected.theSecondArmorMaxHealth, $"Zombie {zId} Armor2 {z.theSecondArmorMaxHealth} != {expected.theSecondArmorMaxHealth}.");
            if (spotChecks.TryGetValue(zId, out int hp))
                Require(z.theMaxHealth == hp, $"SpotCheck Zombie {zId} HP {z.theMaxHealth} != {hp}.");
            z.Die(2);
            if (zGo != null) UnityEngine.Object.Destroy(zGo);
            checkedZombies++;
        }
        Require(checkedZombies >= 150, $"Checked too few land zombies: {checkedZombies}");
        yield return null;

        // 3. DolphinGargantuar land spawn + PoolCleanerPrefab Mower
        Require(!TypeMgr.WaterZombie(ZombieType.DolphinGargantuar), "DolphinGargantuar must not carry WaterZombie tag.");
        var dgGo = CreateZombie.Instance.SetZombie(0, (int)ZombieType.DolphinGargantuar, 7f, false);
        Require(dgGo != null, "DolphinGargantuar must spawn cleanly on land.");
        dgGo.GetComponent<Zombie>().Die(2);
        if (dgGo != null) UnityEngine.Object.Destroy(dgGo);

        var poolCleaner = Resources.Load<GameObject>("mower/pool/PoolCleanerPrefab");
        Require(poolCleaner != null && poolCleaner.GetComponent<Mower>() != null, "PoolCleanerPrefab must carry Mower component.");

        // 4. Armor multiplier & UltimateGargantuar aura (no 500x bug!)
        var bucketGo = CreateZombie.Instance.SetZombie(1, 4, 6f, false);
        var bucket = bucketGo.GetComponent<Zombie>();
        int origArmor1 = bucket.theFirstArmorMaxHealth;
        var ugGo = CreateZombie.Instance.SetZombie(1, 212, 7.5f, false);
        var ug = ugGo.GetComponent<Zombie>();
        yield return null;
        Require(bucket.theFirstArmorMaxHealth == origArmor1, $"UltimateGargantuar must NOT multiply firstArmor ({bucket.theFirstArmorMaxHealth} vs {origArmor1}).");
        Require(Mathf.Approximately(bucket.theArmor, 500f), $"UltimateGargantuar must grant 500 armor (got {bucket.theArmor}).");
        long beforeTotal = bucket.CurrentAllHealth;
        bucket.TakeDamage(0, 600);
        long dealtWith500Armor = beforeTotal - bucket.CurrentAllHealth;
        Require(dealtWith500Armor >= 80 && dealtWith500Armor <= 120, $"DamageMultiplier with 500 armor should deal ~100 from 600 (dealt {dealtWith500Armor}).");
        bucket.ModifyArmor(ArmorBonus.UlimatePumpkin, -200f);
        Require(Mathf.Approximately(bucket.theArmor, 300f), $"Armor shred -200 from 500 must yield 300 (got {bucket.theArmor}).");
        ug.Die(2);
        yield return null;
        Require(Mathf.Approximately(bucket.theArmor, 0f), $"When UltimateGargantuar dies, remaining -200 armor clamps cleanly at 0 (got {bucket.theArmor}).");
        bucket.Die(2);

        // 5. Bullet manifest default damage via CreateBullet.SetBullet
        var doomPea = CreateBullet.Instance.SetBullet(0f, 0f, 0, 123, 0);
        Require(doomPea != null && doomPea.GetComponent<Bullet>().theBulletDamage == 40, "Bullet 123 must default to 40 damage.");
        UnityEngine.Object.Destroy(doomPea);
        var fireCherry = CreateBullet.Instance.SetBullet(0f, 0f, 0, 105, 0);
        Require(fireCherry != null && fireCherry.GetComponent<Bullet>().theBulletDamage == 80, "Bullet 105 must default to 80 damage.");
        UnityEngine.Object.Destroy(fireCherry);

        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && UnityEngine.Object.FindObjectOfType<MainMenu>() != null, "back to level0 MainMenu");
    }

    private static IEnumerator VerifyNewPvzParallelUniverse()
    {
        var main = UnityEngine.Object.FindObjectOfType<MainMenu>();
        Require(main != null && main.toNewPvz != null, "level0 MainMenu must expose toNewPvz.");
        main.toNewPvz.clickEvent.Invoke();
        yield return Wait(() => SceneManager.GetActiveScene().path == NewScene && NewPVZ.GameAPP.UIManager?.Current is NewPVZ.MainMenu, "NewPVZ MainMenu");

        var newTitle = (NewPVZ.MainMenu)NewPVZ.GameAPP.UIManager.Current;
        newTitle.adventure.OnPointerClick(null);
        yield return Wait(() => NewPVZ.GameAPP.UIManager.Current is NewPVZ.AdventureMenu, "NewPVZ AdventureMenu");

        // Launch Day 1 via LevelManager
        NewPVZ.GameAPP.levelManager.EnterLevelFromMenu(NewPVZ.GameLevel.Level.Day1).Forget();
        yield return Wait(() => NewPVZ.Board.Instance != null && NewPVZ.GameAPP.UIManager?.Current is NewPVZ.InGameUI, "NewPVZ Day 1 InGameUI");

        var board = NewPVZ.Board.Instance;
        var ui = (NewPVZ.InGameUI)NewPVZ.GameAPP.UIManager.Current;
        if (board.theStatus == NewPVZ.BoardStatus.Selecting)
        {
            yield return Wait(() => ui.seedChooserCards.Any(s => s != null && s.cards != null && s.cards.Count > 0), "seed chooser cards ready");
            var firstCard = ui.seedChooserCards.SelectMany(s => s.cards).FirstOrDefault(c => c != null);
            Require(firstCard != null, "Day 1 should provide selectable seed cards.");
            ui.MoveCardToSeedBank(firstCard);
            if (ui.startGame != null && ui.startGame.onClick != null)
                ui.startGame.onClick.Invoke();
        }
        yield return Wait(() => board.theStatus == NewPVZ.BoardStatus.InGame, "NewPVZ Day 1 transitions past ReadySetPlant to InGame", 15f);
        int mowerCount = UnityEngine.Object.FindObjectsOfType<NewPVZ.LawnMower>().Length;
        Require(mowerCount == board.RowNum, $"Day 1 mowers must spawn for all {board.RowNum} rows (got {mowerCount}).");

        // Verify pause/resume does not stick
        board.Pause();
        yield return Wait(() => NewPVZ.GameAPP.UIManager?.Current is NewPVZ.PauseMenu, "NewPVZ PauseMenu open");
        var pauseMenu = (NewPVZ.PauseMenu)NewPVZ.GameAPP.UIManager.Current;
        Require(pauseMenu.board == board, "PauseMenu must bind active Board.");
        pauseMenu.backToGame.onClick.Invoke();
        yield return Wait(() => Time.timeScale > 0.5f && board.theStatus == NewPVZ.BoardStatus.InGame && !(NewPVZ.GameAPP.UIManager?.Current is NewPVZ.PauseMenu), "NewPVZ PauseMenu resume restores Time.timeScale & InGame");

        // Leave Day 1 cleanly via PauseMenu -> SecondCheckMenu UI flow
        board.Pause();
        yield return Wait(() => NewPVZ.GameAPP.UIManager?.Current is NewPVZ.PauseMenu, "NewPVZ PauseMenu for exit");
        ((NewPVZ.PauseMenu)NewPVZ.GameAPP.UIManager.Current).mainMenu.onClick.Invoke();
        yield return Wait(() => NewPVZ.GameAPP.UIManager?.Current is NewPVZ.SecondCheckMenu, "NewPVZ SecondCheckMenu confirm");
        ((NewPVZ.SecondCheckMenu)NewPVZ.GameAPP.UIManager.Current).confirm.onClick.Invoke();
        yield return Wait(() => NewPVZ.Board.Instance == null && (NewPVZ.GameAPP.UIManager?.Current is NewPVZ.AdventureMenu || NewPVZ.GameAPP.UIManager?.Current is NewPVZ.MainMenu), "NewPVZ back to menu");

        // Verify DaytimeProgress keeps unlocked/restored plants even when a reward is pending (via serialized save reload)
        string tmpSaveDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pvz_b1_daytime_" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(tmpSaveDir);
        try
        {
            string saveJson = @"{
  ""daytime"": {
    ""completedLevels"": [""Day1""],
    ""rewardedLevels"": [],
    ""unlockedPlants"": [""Peashooter"", ""Sunflower""],
    ""unlockedRecipes"": [""Repeater"", ""GatlingPea""],
    ""pendingReward"": {
      ""level"": ""Day1"",
      ""pickCount"": 1,
      ""options"": [""Peashooter""],
      ""newPlant"": ""Sunflower""
    }
  }
}";
            System.IO.File.WriteAllText(System.IO.Path.Combine(tmpSaveDir, "newSaveData.json"), saveJson);
            var progress = (NewPVZ.GameLevel.DaytimeProgress)Activator.CreateInstance(
                typeof(NewPVZ.GameLevel.DaytimeProgress),
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public,
                null,
                new object[] { tmpSaveDir },
                null);
            Require(progress != null && progress.IsLevelCompleted(NewPVZ.GameLevel.Level.Day1), "DaytimeProgress must restore completed Day1 alongside pendingReward.");
            Require(progress.IsBaseUnlocked(NewPVZ.PlantType.Sunflower), "DaytimeProgress must restore unlocked Sunflower alongside pendingReward.");
            Require(progress.PendingReward != null && progress.PendingReward.Level == NewPVZ.GameLevel.Level.Day1, "DaytimeProgress must preserve PendingReward without failing Restore().");
        }
        finally
        {
            if (System.IO.Directory.Exists(tmpSaveDir))
                System.IO.Directory.Delete(tmpSaveDir, true);
        }

        // Enter Day 5 briefly to verify conveyor cards spawn with 0 sun cost and UI exit returns cleanly
        NewPVZ.GameAPP.levelManager.EnterLevelFromMenu(NewPVZ.GameLevel.Level.Day5).Forget();
        yield return Wait(() => NewPVZ.Board.Instance != null && NewPVZ.Board.Instance.theStatus == NewPVZ.BoardStatus.InGame, "NewPVZ Day 5 InGame", 15f);
        var day5Board = NewPVZ.Board.Instance;
        yield return Wait(() => UnityEngine.Object.FindObjectsOfType<NewPVZ.Card>().Any(c => c != null && c.isActiveAndEnabled), "NewPVZ Day 5 conveyor card spawns", 12f);
        var conveyorCards = UnityEngine.Object.FindObjectsOfType<NewPVZ.Card>().Where(c => c != null && c.isActiveAndEnabled).ToArray();
        Require(conveyorCards.Length > 0 && conveyorCards.All(c => c.cost == 0), "Day 5 conveyor cards must cost 0 sun.");
        day5Board.Pause();
        yield return Wait(() => NewPVZ.GameAPP.UIManager?.Current is NewPVZ.PauseMenu, "NewPVZ Day 5 PauseMenu for exit");
        ((NewPVZ.PauseMenu)NewPVZ.GameAPP.UIManager.Current).mainMenu.onClick.Invoke();
        yield return Wait(() => NewPVZ.GameAPP.UIManager?.Current is NewPVZ.SecondCheckMenu, "NewPVZ Day 5 SecondCheckMenu confirm");
        ((NewPVZ.SecondCheckMenu)NewPVZ.GameAPP.UIManager.Current).confirm.onClick.Invoke();
        yield return Wait(() => NewPVZ.Board.Instance == null && (NewPVZ.GameAPP.UIManager?.Current is NewPVZ.AdventureMenu || NewPVZ.GameAPP.UIManager?.Current is NewPVZ.MainMenu), "NewPVZ Day 5 back to menu");

        if (NewPVZ.GameAPP.UIManager?.Current is NewPVZ.AdventureMenu)
            NewPVZ.GameAPP.UIManager.Pop();
        yield return Wait(() => NewPVZ.GameAPP.UIManager?.Current is NewPVZ.MainMenu, "NewPVZ MainMenu before exit");
        ((NewPVZ.MainMenu)NewPVZ.GameAPP.UIManager.Current).toNormalPvz.OnPointerClick(null);
        yield return Wait(() => SceneManager.GetActiveScene().path == LegacyScene && GameAPP.gameAPP != null, "back to level0");
    }
}
