using System;
using System.Collections.Generic;
using System.IO;
using GameLevel.Abyss;
using UnityEngine;
using ZenGarden;
using PlantType = MixData.PlantType;

/// <summary>Stable, independent JSON files for one local player's mode progress.</summary>
public sealed class EvolutionModeSaves
{
    private const string BoardFilePrefix = "board-";
    private const string TravelFile = "travel-package.json";
    private const string TravelRogueFile = "travel-rogue.json";
    private const string StarAdventureFile = "star-adventure.json";
    private const string AbyssFile = "abyss.json";
    private const string TowerFile = "tower.json";
    private const string TreasureFile = "treasure.json";
    private const string CustomPlantsFile = "custom-plants.json";
    private const string ZenGardenFile = "zen-garden.json";
    private const string BigGardenFile = "big-garden.json";
    private const string HoverGardenFile = "hover-garden.json";

    private readonly AtomicJsonSaveStore store;

    public EvolutionModeSaves(string directory, Action<string> warning = null)
    {
        store = new AtomicJsonSaveStore(directory, warning);
    }

    public static EvolutionModeSaves Current => EvolutionSaveProfiles.Current.ModeSaves;

    public SaveBoardData LoadBoard(int slot) => LoadBoard(slot, out _);
    public SaveBoardData LoadBoard(int slot, out JsonSaveSource source)
    {
        var data = store.Load<SaveBoardData>(BoardFile(slot), out source);
        data.jigSawDatas ??= new List<JigSawData>();
        data.plants ??= new List<SavePlantData>();
        return data;
    }
    public bool SaveBoard(int slot, SaveBoardData data) =>
        store.TrySave(BoardFile(slot), data, preservePrevious: data?.isBoardSaved == true);

    public IReadOnlyList<int> GetBoardSlots()
    {
        var slots = new SortedSet<int>();
        if (!Directory.Exists(store.DirectoryPath)) return new List<int>();
        try
        {
            foreach (string path in Directory.EnumerateFiles(store.DirectoryPath, BoardFilePrefix + "*.json*"))
            {
                string file = Path.GetFileName(path);
                if (file.EndsWith(".bak", StringComparison.Ordinal))
                    file = file.Substring(0, file.Length - ".bak".Length);
                if (!file.EndsWith(".json", StringComparison.Ordinal)) continue;
                string id = file.Substring(BoardFilePrefix.Length, file.Length - BoardFilePrefix.Length - ".json".Length);
                if (int.TryParse(id, System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out int slot)
                    && file == BoardFile(slot))
                    slots.Add(slot);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return new List<int>(slots);
    }

    public AdvantureData LoadStarAdventure() => store.Load<AdvantureData>(StarAdventureFile);

    public bool SaveStarAdventure(AdvantureData data) => store.TrySave(StarAdventureFile, data);

    public SurvivalData LoadTravelRogue()
    {
        var data = store.Load<SurvivalData>(TravelRogueFile, out var source);
        if (source != JsonSaveSource.Primary && source != JsonSaveSource.Backup) return null;
        if (data.travelRogueAbandoned) data.boardData = null;
        return data;
    }

    public bool SaveTravelRogue(SurvivalData data) => store.TrySave(TravelRogueFile, data);

    public bool MarkTravelRogueAbandoned() => store.TrySave(TravelRogueFile, new SurvivalData
    {
        savedTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
        travelRogueAbandoned = true,
        travelRogueRun = new TravelRogueRunData { phase = TravelRoguePhase.Finished }
    }, preservePrevious: false);

    public TravelPackageSaveData LoadTravel() => LoadTravel(out _);
    public TravelPackageSaveData LoadTravel(out JsonSaveSource source)
    {
        var data = store.Load<TravelPackageSaveData>(TravelFile, out source);
        data.debuffs ??= new List<TravelDebuff>();
        return data;
    }

    public TravelPackage LoadTravelPackage()
    {
        var data = LoadTravel();
        TravelPackage package;
        switch (data.package)
        {
            case 1: package = new TravelPackage1(); break;
            case 2: package = new TravelPackage2(); break;
            case 3: package = new TravelPackage3(); break;
            case 4: package = new TravelPackage4(); break;
            case 5: package = new TravelPackage5(); break;
            default: return null;
        }
        package.Init();
        package.Debuffs.Clear();
        package.Debuffs.AddRange(data.debuffs);
        return package;
    }

    public bool SaveTravel(TravelPackage package)
    {
        int index;
        switch (package)
        {
            case TravelPackage1 _: index = 1; break;
            case TravelPackage2 _: index = 2; break;
            case TravelPackage3 _: index = 3; break;
            case TravelPackage4 _: index = 4; break;
            case TravelPackage5 _: index = 5; break;
            default: return false;
        }
        return store.TrySave(TravelFile, new TravelPackageSaveData
        {
            package = index,
            debuffs = new List<TravelDebuff>(package.Debuffs)
        });
    }

    public AbyssData LoadAbyss() => LoadAbyss(out _);
    public AbyssData LoadAbyss(out JsonSaveSource source)
    {
        var data = store.Load<AbyssData>(AbyssFile, out source);
        data.currentPlants ??= new List<PlantType>();
        data.zombies ??= new List<ZombieType>();
        data.meetPlants ??= new List<PlantType>();
        data.zombieBuffs ??= new List<ZombieBuff>();
        data.reinforceDatas ??= new List<ReinforceData>();
        return data;
    }
    public bool SaveAbyss(AbyssData data) => store.TrySave(AbyssFile, data);

    public TowerData LoadTower() => LoadTower(out _);
    public TowerData LoadTower(out JsonSaveSource source)
    {
        var data = store.Load<TowerData>(TowerFile, out source);
        data.unlockedPlants ??= new List<PlantType>();
        data.activeBuffs ??= new List<TowerBuff>();
        return data;
    }
    public bool SaveTower(TowerData data) => store.TrySave(TowerFile, data);

    public TreasureSaveData LoadTreasure()
    {
        var data = store.Load<TreasureSaveData>(TreasureFile);
        data.collectedPlants ??= new List<PlantType>();
        data.treasureCards ??= new List<TreasureCardData>();
        data.equipmentData ??= new List<EquipmentData>();
        return data;
    }
    public bool SaveTreasure(TreasureSaveData data) => store.TrySave(TreasureFile, data);

    public SavedCustomPlantData LoadCustomPlants()
    {
        var data = store.Load<SavedCustomPlantData>(CustomPlantsFile);
        data.customPlants ??= new List<CustomPlant>();
        return data;
    }
    public bool SaveCustomPlants(SavedCustomPlantData data) => store.TrySave(CustomPlantsFile, data);

    public GardenUnifiedData LoadZenGarden(out JsonSaveSource source)
    {
        var data = store.Load<GardenUnifiedData>(ZenGardenFile, out source);
        data.Normalize(this);
        return data;
    }

    public bool SaveZenGarden(GardenUnifiedData data) => store.TrySave(ZenGardenFile, data);

    public string ZenGardenPath => store.FilePath(ZenGardenFile);

    public BigGardenData LoadBigGarden(out JsonSaveSource source)
    {
        var data = store.Load<BigGardenData>(BigGardenFile, out source);
        data.plants ??= new List<SavePlantData>();
        return data;
    }

    public bool SaveBigGarden(BigGardenData data) => store.TrySave(BigGardenFile, data);

    public HoverGardenRunData LoadHoverGarden()
    {
        var data = store.Load<HoverGardenRunData>(HoverGardenFile, out var source);
        if (source != JsonSaveSource.Primary && source != JsonSaveSource.Backup) return null;
        data.Normalize();
        return data;
    }

    public HoverGardenRunData LoadHoverGarden(out JsonSaveSource source)
    {
        var data = store.Load<HoverGardenRunData>(HoverGardenFile, out source);
        data.Normalize();
        return data;
    }

    public bool SaveHoverGarden(HoverGardenRunData data) => store.TrySave(HoverGardenFile, data);

    private static string BoardFile(int slot)
    {
        if (slot < 0) throw new ArgumentOutOfRangeException(nameof(slot));
        return BoardFilePrefix + slot.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".json";
    }
}

[Serializable]
public sealed class TravelPackageSaveData
{
    public int package;
    public List<TravelDebuff> debuffs = new List<TravelDebuff>();
}

/// <summary>Maps display names to safe local directory IDs while retaining the default profile's legacy paths.</summary>
public sealed class EvolutionSaveProfiles
{
    public const string DefaultId = "default";

    private const string IndexFile = "profiles.json";
    private static EvolutionSaveProfiles current;

    private readonly string root;
    private readonly AtomicJsonSaveStore indexStore;
    private readonly Action<string> warn;
    private Index index;
    private EvolutionModeSaves modeSaves;

    [Serializable]
    public sealed class Profile
    {
        public string id;
        public string name;
    }

    [Serializable]
    private sealed class Index
    {
        public Index() { }
        public string selected = DefaultId;
        public List<Profile> profiles = new List<Profile>();
    }

    public EvolutionSaveProfiles(string persistentDirectory, Action<string> warning = null)
    {
        root = Path.GetFullPath(persistentDirectory);
        warn = warning;
        indexStore = new AtomicJsonSaveStore(Path.Combine(root, "EvolutionSaves"), warning);
        index = indexStore.Load<Index>(IndexFile);
        index.profiles ??= new List<Profile>();
        var ids = new HashSet<string>();
        index.profiles.RemoveAll(profile => profile == null || !IsProfileId(profile.id)
            || string.IsNullOrWhiteSpace(profile.name) || !ids.Add(profile.id));
        if (!ids.Contains(DefaultId)) index.profiles.Insert(0, new Profile { id = DefaultId, name = PlayerSaveMenu.defaultName });
        if (Find(index.selected) == null) index.selected = DefaultId;
    }

    public static EvolutionSaveProfiles Current => current ??= new EvolutionSaveProfiles(Application.persistentDataPath);
#if UNITY_EDITOR
    public static IDisposable UseTestDirectory(string directory, Action<string> warning = null)
    {
        var scope = new TestScope(current);
        current = new EvolutionSaveProfiles(directory, warning);
        return scope;
    }

    private sealed class TestScope : IDisposable
    {
        private readonly EvolutionSaveProfiles previous;
        public TestScope(EvolutionSaveProfiles previous) { this.previous = previous; }
        public void Dispose() { current = previous; }
    }
#endif

    public string SelectedId => index.selected;
    public IReadOnlyList<Profile> Profiles => index.profiles;
    public EvolutionModeSaves ModeSaves => modeSaves ??= new EvolutionModeSaves(ModeDirectory(SelectedId), warn);

    public AtomicJsonSaveStore LegacySaves()
    {
        string directory = SelectedId == DefaultId ? root : ModeDirectory(SelectedId);
        return new AtomicJsonSaveStore(directory, warn);
    }

    public Profile AddProfile()
    {
        int suffix = 2;
        string name;
        do { name = PlayerSaveMenu.defaultName + " " + suffix++; }
        while (NameInUse(name, null));
        var profile = new Profile { id = Guid.NewGuid().ToString("N"), name = name };
        var next = CopyIndex();
        next.profiles.Add(profile);
        return Commit(next) ? profile : null;
    }

    public bool Rename(string id, string name)
    {
        string trimmed = name?.Trim();
        if (Find(id) == null || string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > 40 || NameInUse(trimmed, id))
            return false;
        var next = CopyIndex();
        next.profiles.Find(profile => profile.id == id).name = trimmed;
        return Commit(next);
    }

    public bool Select(string id)
    {
        if (Find(id) == null) return false;
        if (SelectedId == id) return true;
        var next = CopyIndex();
        next.selected = id;
        if (!Commit(next)) return false;
        modeSaves = null;
        return true;
    }

    public bool Remove(string id)
    {
        if (id == DefaultId || id == SelectedId || Find(id) == null) return false;
        var next = CopyIndex();
        next.profiles.RemoveAll(profile => profile.id == id);
        // Keep the data directory so the previous valid index can still recover its slots.
        return Commit(next);
    }

    private Profile Find(string id) => index.profiles.Find(profile => profile.id == id);
    private bool NameInUse(string name, string exceptId) => index.profiles.Exists(profile => profile.id != exceptId
        && string.Equals(profile.name, name, StringComparison.OrdinalIgnoreCase));

    private string ModeDirectory(string id) => Path.Combine(indexStore.DirectoryPath, id);
    private static bool IsProfileId(string id) => id == DefaultId || Guid.TryParseExact(id, "N", out _);

    private Index CopyIndex()
    {
        var result = new Index { selected = index.selected };
        foreach (Profile profile in index.profiles)
            result.profiles.Add(new Profile { id = profile.id, name = profile.name });
        return result;
    }

    private bool Commit(Index next)
    {
        if (!indexStore.TrySave(IndexFile, next)) return false;
        index = next;
        return true;
    }
}
