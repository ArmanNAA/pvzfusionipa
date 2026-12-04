using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using GameLevel.Abyss;
using UnityEngine;
using PlantType = MixData.PlantType;
using static Port41EngineeringTests;

internal static class Port41Round14SaveTests
{
    internal static void Run()
    {
        string sandbox = Port41VerificationPaths.Scratch("E17SaveTest-" + Guid.NewGuid().ToString("N"));
        var warnings = new List<string>();
        try
        {
            var saves = new EvolutionModeSaves(sandbox, warnings.Add);
            TestRoundTrips(saves);
            TestRecovery(saves, sandbox, warnings);
            TestProfileFolders(sandbox, warnings);
            TestAuthoredSlotMenu(sandbox, warnings);
        }
        finally
        {
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }
        Debug.Log("[E17 SAVE PASS] Mode JSON, atomic replacement, backup recovery, legacy paths and profile isolation.");
    }

    private static void TestRoundTrips(EvolutionModeSaves saves)
    {
        var stats = new BoardStatistics(null) { finalSun = 900 };
        stats.zombiesKilledByType[(ZombieType)339] = 3;
        stats.plantDetails[(PlantType)5000] = new PlantStatisticsDetail { plantType = (PlantType)5000, plantedCount = 2 };
        var board = new SaveBoardData
        {
            isBoardSaved = true,
            theBoardSun = 900,
            theCurrentSurvivalRound = 4,
            sceneType = SceneType.ClassicTowerLawn,
            boardStatistics = stats
        };
        board.plants.Add(new SavePlantData { thePlantType = (PlantType)5000, thePlantColumn = 2, thePlantHealth = 300 });
        Require(saves.SaveBoard(1, board), "E17 save board data.");
        var reloaded = saves.LoadBoard(1, out var source);
        Require(source == JsonSaveSource.Primary && reloaded.isBoardSaved && reloaded.theBoardSun == 900
            && reloaded.sceneType == SceneType.ClassicTowerLawn && reloaded.plants.Count == 1
            && reloaded.plants[0].thePlantType == (PlantType)5000 && reloaded.plants[0].thePlantColumn == 2
            && reloaded.boardStatistics?.zombiesKilledByType[(ZombieType)339] == 3
            && reloaded.boardStatistics.plantDetails[(PlantType)5000].plantedCount == 2,
            "E17 round-trip board, high ID plant and statistics.");

        var route = new TravelPackage2();
        route.Debuffs.Add((TravelDebuff)3);
        Require(saves.SaveTravel(route) && saves.LoadTravelPackage() is TravelPackage2 restoredRoute
            && restoredRoute.RouteBossType == route.RouteBossType
            && restoredRoute.Debuffs.SequenceEqual(route.Debuffs)
            && restoredRoute.Debuffs.Last() == (TravelDebuff)3, "E17 round-trip the authored route defaults and newly selected debuffs.");

        var abyss = new AbyssData { arrivedLevel = 8, woodenTicket = 3 };
        abyss.currentPlants.Add((PlantType)5005);
        abyss.reinforceDatas.Add(new ReinforceData { thePlantType = (PlantType)5005, damageLevel = 2 });
        Require(saves.SaveAbyss(abyss), "E17 save abyss.");
        var restoredAbyss = saves.LoadAbyss();
        Require(restoredAbyss.arrivedLevel == 8 && restoredAbyss.woodenTicket == 3
            && restoredAbyss.currentPlants.SequenceEqual(abyss.currentPlants)
            && restoredAbyss.currentPlants.Last() == (PlantType)5005
            && restoredAbyss.reinforceDatas.Count == 1 && restoredAbyss.reinforceDatas[0].damageLevel == 2,
            "E17 round-trip abyss roster, reinforcement and tickets.");

        var tower = new TowerData { towerLevel = 6, currentWave = 12 };
        tower.unlockedPlants.Add((PlantType)5008);
        tower.activeBuffs.Add((TowerBuff)1);
        Require(saves.SaveTower(tower), "E17 save tower.");
        var restoredTower = saves.LoadTower();
        Require(restoredTower.towerLevel == 6 && restoredTower.currentWave == 12
            && restoredTower.unlockedPlants.SequenceEqual(tower.unlockedPlants)
            && restoredTower.unlockedPlants.Last() == (PlantType)5008
            && restoredTower.activeBuffs.SequenceEqual(tower.activeBuffs), "E17 round-trip tower progress and active buffs.");

        var treasure = new TreasureSaveData { treasureMoney = 32 };
        treasure.treasureCards.Add(new TreasureCardData((PlantType)5004, 17, 40)
            { thePlantType = (PlantType)5004, durability = 17, maxDurability = 40 });
        treasure.equipmentData.Add(new EquipmentData { level = 2 });
        Require(saves.SaveTreasure(treasure), "E17 save treasure.");
        var restoredTreasure = saves.LoadTreasure();
        Require(restoredTreasure.treasureMoney == 32 && restoredTreasure.treasureCards.Count == 1
            && restoredTreasure.treasureCards[0].thePlantType == (PlantType)5004
            && restoredTreasure.treasureCards[0].durability == 17
            && restoredTreasure.equipmentData[0].level == 2, "E17 round-trip treasure card and equipment.");

        var custom = new SavedCustomPlantData();
        custom.customPlants.Add(new CustomPlant { thePlantType = (PlantType)4000, theSun = 120, theHealth = 900 });
        Require(saves.SaveCustomPlants(custom), "E17 save a custom plant.");
        var restoredCustom = saves.LoadCustomPlants();
        Require(restoredCustom.customPlants.Count == 1 && restoredCustom.customPlants[0].thePlantType == (PlantType)4000
            && restoredCustom.customPlants[0].theHealth == 900, "E17 round-trip a high-ID custom plant.");
    }

    private static void TestRecovery(EvolutionModeSaves saves, string sandbox, List<string> warnings)
    {
        string main = Path.Combine(sandbox, "board-1.json");
        string backup = main + ".bak";
        Require(saves.SaveBoard(1, new SaveBoardData { isBoardSaved = true, theBoardSun = 500 }),
            "E17 second primary write.");
        string validBackup = File.ReadAllText(backup, Encoding.UTF8);
        Require(saves.SaveBoard(1, new SaveBoardData { isBoardSaved = true, theBoardSun = 500 })
            && File.ReadAllText(backup, Encoding.UTF8) == validBackup,
            "E17 duplicate lifecycle write preserves the previous distinct backup.");
        foreach (string broken in new[]
        {
            "", "{\"theBoardSun\":", "{\"theBoardSun\":!}", "{\"theBoardSun\":42,}", "{\"theBoardSun\":42}{}"
        })
        {
            File.WriteAllText(main, broken, new UTF8Encoding(false));
            Require(saves.LoadBoard(1, out var source).theBoardSun == 900 && source == JsonSaveSource.Backup,
                "E17 empty, truncated or malformed primary falls back to valid backup.");
        }
        File.WriteAllBytes(main, new byte[] { 123, 34, 255, 34, 125 });
        Require(saves.LoadBoard(1, out var invalidUtf8).theBoardSun == 900 && invalidUtf8 == JsonSaveSource.Backup,
            "E17 invalid UTF-8 falls back to valid backup.");
        File.Delete(main);
        Require(saves.LoadBoard(1, out var missingPrimary).theBoardSun == 900 && missingPrimary == JsonSaveSource.Backup,
            "E17 missing primary falls back to valid backup.");
        Require(saves.SaveBoard(1, new SaveBoardData { isBoardSaved = true, theBoardSun = 700 })
            && File.ReadAllText(backup, Encoding.UTF8) == validBackup
            && !File.Exists(main + ".tmp") && !File.Exists(backup + ".tmp"),
            "E17 recovery write retains the last valid backup and commits staged files.");
        File.WriteAllText(main, "{", new UTF8Encoding(false));
        File.WriteAllText(backup, "[]", new UTF8Encoding(false));
        for (int attempt = 0; attempt < 2; attempt++)
        {
            var empty = saves.LoadBoard(1, out var source);
            Require(source == JsonSaveSource.DefaultAfterCorruption && !empty.isBoardSaved
                && empty.theBoardSun == 0 && empty.plants.Count == 0,
                "E17 dual corruption defaults safely.");
        }
        Require(warnings.Count == 2, "E17 suppresses repeated storage warnings until the next clean write.");
    }

    private static void TestAuthoredSlotMenu(string sandbox, List<string> warnings)
    {
        using (EvolutionSaveProfiles.UseTestDirectory(Path.Combine(sandbox, "SlotMenu"), warnings.Add))
        {
            var saves = EvolutionModeSaves.Current;
            Require(saves.SaveBoard(4, new SaveBoardData
            {
                isBoardSaved = true, displayName = "雨夜演练", sceneType = SceneType.Night,
                theCurrentSurvivalRound = 6
            }), "E17 put an actual board snapshot in the isolated sandbox.");
            var prefab = Resources.Load<GameObject>("ui/prefabs/LevelSaveMenu");
            Require(prefab != null, "E17 authored level save menu exists.");
            var screen = UnityEngine.Object.Instantiate(prefab);
            try
            {
                var menu = screen.GetComponent<SaveMenu>();
                Require(menu != null && menu.sampleLevel != null, "E17 authored slot template exists.");
                menu.InitLevelSaveEnters();
                Require(menu.selectedLevel != null && menu.selectedLevel.id == 4
                    && menu.selectedLevel.text.text.Contains("雨夜演练")
                    && !menu.SaveAsNewButton.gameObject.activeSelf,
                    "E17 authored row is bound to a real unread snapshot, with no live board to save.");
                menu.OnEnterSelectedButtonClicked();
                Require(menu.LastRead != null && menu.LastRead.theCurrentSurvivalRound == 6
                    && menu.menuTitle.text.Contains("雨夜演练"), "E17 authored menu reads the selected snapshot.");
            }
            finally { UnityEngine.Object.DestroyImmediate(screen); }
        }
    }

    private static void TestProfileFolders(string sandbox, List<string> warnings)
    {
        string root = Path.Combine(sandbox, "Profiles");
        var profiles = new EvolutionSaveProfiles(root, warnings.Add);
        var legacy = profiles.LegacySaves();
        Require(legacy.TrySave("playerData.json", new LevelCompleted { advLevelCompleted = new[] { true }, difficulty = 2 })
            && legacy.TrySave("poolEndless.json", new PoolEndless { boardData = new[] { 1, 250, 9 }, maxRound = 9 }),
            "E17 real legacy documents retain their normal JSON filenames.");
        Require(File.Exists(Path.Combine(root, "playerData.json")) && File.Exists(Path.Combine(root, "poolEndless.json"))
            && legacy.Load<LevelCompleted>("playerData.json").advLevelCompleted[0]
            && legacy.Load<PoolEndless>("poolEndless.json").boardData[2] == 9
            && File.ReadAllText(Path.Combine(root, "playerData.json")).Contains("\"advLevelCompleted\""),
            "E17 original player and endless saves retain their root paths and field shape.");
        Require(profiles.ModeSaves.SaveTower(new TowerData { towerLevel = 4 }), "E17 default profile mode data.");
        var other = profiles.AddProfile();
        Require(other != null && profiles.Rename(other.id, "中文 · Player 2") && profiles.Select(other.id)
            && profiles.ModeSaves.LoadTower().towerLevel == 0
            && profiles.LegacySaves().Load<LevelCompleted>("playerData.json", out var absent).difficulty == 2
            && absent == JsonSaveSource.Missing, "E17 new profile does not inherit another player's state.");
        Require(profiles.ModeSaves.SaveTower(new TowerData { towerLevel = 11 }), "E17 new profile mode data.");
        var reopened = new EvolutionSaveProfiles(root, warnings.Add);
        Require(reopened.SelectedId == other.id && reopened.Profiles[1].name == "中文 · Player 2"
            && reopened.ModeSaves.LoadTower().towerLevel == 11
            && reopened.Select(EvolutionSaveProfiles.DefaultId) && reopened.ModeSaves.LoadTower().towerLevel == 4,
            "E17 profile identity and per-player mode progress persist.");
    }
}
