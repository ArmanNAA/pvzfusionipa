using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using ZenGarden;
using PlantType = MixData.PlantType;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

public static class Port41Round15SaveTests
{
    private const string PlantPrefabPath = "plants/peashooter/PeashooterPrefab";
    private const string HoverArenaPath = "background/sprites/GardenBattle";

    public static void Run()
    {
        var config = Resources.Load<HoverGardenConfig>("data/HoverGardenConfig");
        var plantPrefab = Resources.Load<GameObject>(PlantPrefabPath);
        Require(config != null && config.baseHealth > 0 && plantPrefab != null &&
            plantPrefab.GetComponent<Plant>() != null, "E18 garden saves use the real config and plant prefab.");
        var kind = (PlantType)plantPrefab.GetComponent<Plant>().thePlantType;
        string sandbox = NewSandbox();
        try
        {
            var warnings = new List<string>();
            var store = new EvolutionModeSaves(sandbox, warnings.Add);
            TestZenGarden(store, sandbox, kind);
            TestBigGarden(store, sandbox, kind);
            TestHoverGarden(store, sandbox, config, kind);
            Require(warnings.Count >= 3, "E18 atomic store observes recovery of three garden files.");
        }
        finally
        {
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }
        Debug.Log("[E18 SAVE PASS] Actual garden DTOs, nested SavePlantData, UTF-8 files, and three backup recoveries.");
    }

    public static IEnumerator RunLive()
    {
        var scene = Resources.Load<GameObject>(HoverArenaPath);
        var plantPrefab = Resources.Load<GameObject>(PlantPrefabPath);
        Require(scene != null && plantPrefab != null, "E18 real hover scenery and plant actor are present.");
        string sandbox = NewSandbox();
        using var profile = EvolutionSaveProfiles.UseTestDirectory(sandbox, _ => { });
        var store = EvolutionModeSaves.Current;
        string main = Path.Combine(Path.GetDirectoryName(store.ZenGardenPath), "hover-garden.json");
        GameObject arena = null;
        try
        {
            arena = Object.Instantiate(scene);
            var manager = arena.AddComponent<HoverGardenManager>();
            var run = manager.LoadLocalProgress();
            run.runId = "禅境舟";
            run.health = manager.Config.baseHealth;
            run.phase = HoverGardenPhase.Playing;

            var plant = Object.Instantiate(plantPrefab, arena.transform).GetComponent<Plant>();
            plant.gameObject.SetActive(false);
            plant.thePlantColumn = 3;
            plant.thePlantRow = 2;
            plant.thePlantHealth = 213;
            var state = HoverGardenPlant.Apply(plant, new HoverGardenPlantData
            {
                work = 28.5f,
                quality = 2,
                hasPending = true,
                pending = new HoverGardenCardData { id = "育苗", plant = (PlantType)plant.thePlantType }
            });
            run.plants.Add(new SavePlantData(plant));
            state.Data.pending.id = "场景中后来修改";
            Require(run.plants[0].hoverGardenPlant.pending.id == "育苗", "E18 capture isolates nested live plant state.");
            Require(manager.SaveLocalProgress(), "E18 first real hover scene checkpoint is written.");
            run.wave = 3;
            run.plants[0].thePlantHealth = 128;
            Require(manager.SaveLocalProgress(), "E18 second generation rotates the prior complete checkpoint.");
            Object.DestroyImmediate(arena);
            arena = null;
            yield return null;

            File.WriteAllText(main, "{\"runId\":\"截断");
            arena = Object.Instantiate(scene);
            manager = arena.AddComponent<HoverGardenManager>();
            run = manager.LoadLocalProgress();
            var restored = Object.Instantiate(plantPrefab, arena.transform).GetComponent<Plant>();
            restored.gameObject.SetActive(false);
            Require(run.runId == "禅境舟" && run.wave == 0 && run.plants.Count == 1,
                "E18 fresh real hover scenery loads the prior atomic snapshot after truncation.");
            run.plants[0].LoadData(restored);
            Require(restored.thePlantColumn == 3 && restored.thePlantRow == 2 && restored.thePlantHealth == 213 &&
                restored.TryGetComponent<HoverGardenPlant>(out var loaded) && loaded.Data.work == 28.5f &&
                loaded.Data.pending.id == "育苗" && manager.Plants.Contains(loaded),
                "E18 actual plant can rehydrate recovered coordinates, health, and nested hover state.");
            yield return null;
        }
        finally
        {
            if (arena != null) Object.DestroyImmediate(arena);
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }
        Debug.Log("[E18 SAVE LIVE PASS] Real hover scene and plant state recovered across re-entry into the garden.");
    }

    private static void TestZenGarden(EvolutionModeSaves store, string directory, PlantType kind)
    {
        var zen = store.LoadZenGarden(out var first);
        Require(first == JsonSaveSource.Missing && zen.totalPages == 1 && zen.inventory.items.Count == 0,
            "E18 missing zen garden initializes inventory and first page.");
        var plant = zen.CreatePlantData(kind, 4, 2, 5);
        plant.waterLevel = 1;
        plant.love = 8;
        plant.nextTime = 4102444800;
        zen.inventory.items.Add(new ShopItemData { description = "花肥" });
        zen.coinCount = 72;
        zen.Save("E18");
        zen.coinCount = 84;
        Require(store.SaveZenGarden(zen), "E18 zen save rotates previous generation.");
        File.WriteAllText(Path.Combine(directory, "zen-garden.json"), "{\"totalPages\":");
        var loaded = store.LoadZenGarden(out var recovered);
        Require(recovered == JsonSaveSource.Backup && loaded.totalPages == 6 && loaded.coinCount == 72 &&
            loaded.GetPlants(5).Count == 1 && loaded.GetPlants(5)[0].thePlantColumn == 4 &&
            loaded.GetPlants(5)[0].love == 8 && loaded.GetPlants(5)[0].nextTime == 4102444800 &&
            loaded.inventory.items[0].description == "花肥",
            "E18 zen pot position, progress, cooldown, and UTF-8 tool inventory survive corruption.");
    }

    private static void TestBigGarden(EvolutionModeSaves store, string directory, PlantType kind)
    {
        var big = new BigGardenData { playerPosition = new Vector2(4.25f, -2.5f) };
        big.plants.Add(new SavePlantData { thePlantType = kind, thePlantColumn = 3, thePlantRow = 1, thePlantHealth = 72 });
        Require(store.SaveBigGarden(big), "E18 first big garden generation.");
        big.playerPosition = Vector2.one;
        Require(store.SaveBigGarden(big), "E18 second big garden generation.");
        File.WriteAllText(Path.Combine(directory, "big-garden.json"), "");
        var loaded = store.LoadBigGarden(out var recovered);
        Require(recovered == JsonSaveSource.Backup && loaded.playerPosition == new Vector2(4.25f, -2.5f) &&
            loaded.plants.Count == 1 && loaded.plants[0].thePlantType == kind && loaded.plants[0].thePlantHealth == 72,
            "E18 big garden position and plant snapshot survive a blank primary.");
    }

    private static void TestHoverGarden(EvolutionModeSaves store, string directory, HoverGardenConfig config, PlantType kind)
    {
        var hover = new HoverGardenRunData { runId = "悬浮", health = config.baseHealth, wave = 2 };
        hover.pendingSpawns.Add(new HoverGardenSpawnData { type = config.defaultZombie, row = 1 });
        hover.sunDrops.Add(new HoverGardenSunData { id = "阳光", amount = config.startingSun, position = Vector3.one });
        hover.pots.Add(new HoverGardenPotData { quality = 3, column = 2, row = 1 });
        hover.tools.Add(new HoverGardenToolData { id = "reader-1", tool = HoverGardenTool.Reader, quality = 2 });
        hover.inventory.Add(new HoverGardenCardData { id = "种芽", kind = HoverGardenKind.Nursery, plant = kind });
        hover.plants.Add(new SavePlantData
        {
            attachedFlyJson = "{\"plant\":0}",
            thePlantType = kind,
            thePlantColumn = 2,
            thePlantRow = 1,
            thePlantHealth = 186,
            thePlantStage = 3,
            theLevel = 4,
            uncrashable = true,
            hoverGardenPlant = new HoverGardenPlantData { nurseryProducts = 3, pending = new HoverGardenCardData { id = "幼苗" } },
            travelRoguePlant = new TravelRoguePlantData
            {
                quality = 2,
                combat = new TravelRogueEquipmentPlantState { node = 7 },
                materials = new List<TravelRoguePlantMaterial> { new TravelRoguePlantMaterial { path = new List<PlantType> { kind } } }
            }
        });
        Require(store.SaveHoverGarden(hover), "E18 first hover garden generation.");
        hover.wave = 5;
        Require(store.SaveHoverGarden(hover), "E18 second hover garden generation.");
        string path = Path.Combine(directory, "hover-garden.json");
        File.WriteAllBytes(path, new byte[] { 123, 34, 255, 34 });
        var loaded = store.LoadHoverGarden(out var recovered);
        var saved = loaded.plants.Count > 0 ? loaded.plants[0] : null;
        Require(recovered == JsonSaveSource.Backup && loaded.runId == "悬浮" && loaded.health == config.baseHealth &&
            loaded.wave == 2 && loaded.pendingSpawns[0].type == config.defaultZombie &&
            loaded.sunDrops[0].position == Vector3.one && loaded.pots[0].quality == 3 &&
            loaded.tools[0].tool == HoverGardenTool.Reader && loaded.inventory[0].id == "种芽" &&
            saved != null && saved.thePlantType == kind && saved.thePlantHealth == 186 && saved.thePlantStage == 3 &&
            saved.theLevel == 4 && saved.uncrashable && saved.attachedFlyJson == "{\"plant\":0}" &&
            saved.hoverGardenPlant?.pending?.id == "幼苗" && saved.hoverGardenPlant.nurseryProducts == 3 &&
            saved.travelRoguePlant?.combat?.node == 7 && saved.travelRoguePlant.materials[0].path[0] == kind,
            "E18 hover run and both typed plant payloads recover after invalid UTF-8.");
        File.WriteAllText(path + ".bak", "[]");
        loaded = store.LoadHoverGarden(out var defaults);
        Require(defaults == JsonSaveSource.DefaultAfterCorruption && loaded.plants.Count == 0 &&
            loaded.pots.Count == 0 && loaded.toolCooldowns.Length == 0,
            "E18 two invalid generations yield usable empty defaults.");
    }

    private static string NewSandbox() => Port41VerificationPaths.Scratch("E18Garden-" + Guid.NewGuid().ToString("N"));
}
