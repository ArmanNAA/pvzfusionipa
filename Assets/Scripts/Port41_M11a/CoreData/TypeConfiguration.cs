using System;
using System.Collections.Generic;
using System.Linq;
using PlaceRule;
using Port41.M11a;
using UnityEngine;

public static class TypeConfiguration
{
    private static Dictionary<PlantCategory, HashSet<int>> plantGroups;
    private static Dictionary<ZombieCategory, HashSet<int>> zombieGroups;
    private static Dictionary<int, Layer> plantLayers;
    private static Dictionary<int, PlantDataAsset> plantAssetsById;
    private static Dictionary<int, ZombieDataAsset> zombieAssetsById;
    private static HashSet<int> zombieTypes;
    private static HashSet<int> snowPlants;
    private static Dictionary<int, int> toWater;
    private static Dictionary<int, int> toLand;

    private static IEnumerable<PlantDataAsset> externalPlants;
    private static IEnumerable<ZombieDataAsset> externalZombies;

    public static Dictionary<int, int> ToWater
    {
        get
        {
            EnsureZombiesLoaded();
            return toWater;
        }
    }

    public static Dictionary<int, int> ToLand
    {
        get
        {
            EnsureZombiesLoaded();
            return toLand;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset()
    {
        plantGroups = null;
        zombieGroups = null;
        plantLayers = null;
        plantAssetsById = null;
        zombieAssetsById = null;
        zombieTypes = null;
        snowPlants = null;
        toWater = null;
        toLand = null;
        externalPlants = null;
        externalZombies = null;
        PlaceManager.Reset();
    }

    /// <summary>Allows headless / standalone test suites to supply parsed PlantDataAsset / ZombieDataAsset sets.</summary>
    public static void RegisterExternalAssets(IEnumerable<PlantDataAsset> plants, IEnumerable<ZombieDataAsset> zombies)
    {
        Reset();
        externalPlants = plants;
        externalZombies = zombies;
    }

    public static HashSet<int> GetPlants(PlantCategory category)
    {
        EnsurePlantsLoaded();
        return plantGroups.TryGetValue(category, out var set) ? set : new HashSet<int>();
    }

    public static HashSet<int> GetZombies(ZombieCategory category)
    {
        EnsureZombiesLoaded();
        return zombieGroups.TryGetValue(category, out var set) ? set : new HashSet<int>();
    }

    public static bool HasPlantCategory(int plantType, PlantCategory category)
    {
        EnsurePlantsLoaded();
        return plantGroups.TryGetValue(category, out var set) && set.Contains(plantType);
    }

    public static bool HasZombieCategory(int zombieType, ZombieCategory category)
    {
        EnsureZombiesLoaded();
        return zombieGroups.TryGetValue(category, out var set) && set.Contains(zombieType);
    }

    public static bool IsBossZombie(int zombieType) => HasZombieCategory(zombieType, ZombieCategory.BossZombies);
    public static bool HasZombieType(int type)
    {
        EnsureZombiesLoaded();
        return zombieTypes.Contains(type);
    }

    public static Layer GetLayer(int plantType)
    {
        EnsurePlantsLoaded();
        return plantLayers.TryGetValue(plantType, out var l) ? l : Layer.Default;
    }

    public static bool TryGetPlantAsset(int plantType, out PlantDataAsset asset)
    {
        EnsurePlantsLoaded();
        return plantAssetsById.TryGetValue(plantType, out asset);
    }

    public static bool TryGetZombieAsset(int zombieType, out ZombieDataAsset asset)
    {
        EnsureZombiesLoaded();
        return zombieAssetsById.TryGetValue(zombieType, out asset);
    }

    public static HashSet<int> GetSnowPlants()
    {
        EnsurePlantsLoaded();
        if (snowPlants != null)
        {
            return snowPlants;
        }
        var set = new HashSet<int>(GetPlants(PlantCategory.SnowSources));
        foreach (int id in GetPlants(PlantCategory.SnowExtras))
        {
            set.Add(id);
        }
        snowPlants = set;
        return snowPlants;
    }

    public static T ParseEnum<T>(string value, string assetName, string field) where T : struct, Enum
    {
        if (string.IsNullOrEmpty(value))
        {
            throw new InvalidOperationException($"Asset '{assetName}' has empty enum field '{field}' for {typeof(T).Name}.");
        }
        if (Enum.TryParse<T>(value, false, out var result) && Enum.IsDefined(typeof(T), result))
        {
            return result;
        }
        throw new InvalidOperationException($"Asset '{assetName}' has invalid {typeof(T).Name} value '{value}' in '{field}'.");
    }

    public static int ParsePlantTypeId(string value, string assetName, string field)
    {
        if (Port41CatalogIds.TryGetPlantId(value, out int id))
        {
            return id;
        }
        throw new InvalidOperationException($"Asset '{assetName}' has unknown PlantType '{value}' in '{field}'.");
    }

    public static int ParseZombieTypeId(string value, string assetName, string field)
    {
        if (Port41CatalogIds.TryGetZombieId(value, out int id))
        {
            return id;
        }
        throw new InvalidOperationException($"Asset '{assetName}' has unknown ZombieType '{value}' in '{field}'.");
    }

    private static void EnsurePlantsLoaded()
    {
        if (plantGroups != null)
        {
            return;
        }
        var groups = new Dictionary<PlantCategory, HashSet<int>>();
        foreach (PlantCategory cat in Enum.GetValues(typeof(PlantCategory)))
        {
            groups[cat] = new HashSet<int>();
        }
        var layers = new Dictionary<int, Layer>();
        var assetsById = new Dictionary<int, PlantDataAsset>();

        var loaded = externalPlants != null
            ? externalPlants.Where(a => a != null).OrderBy(a => a.PlantTypeId).ToArray()
            : Resources.LoadAll<PlantDataAsset>("data/plants").OrderBy(a => a.PlantTypeId).ToArray();

        foreach (PlantDataAsset asset in loaded)
        {
            int id = asset.PlantTypeId;
            assetsById[id] = asset;
            layers[id] = asset.Layer;
            if (asset.Categories != null)
            {
                foreach (string catName in asset.Categories)
                {
                    if (string.IsNullOrEmpty(catName)) continue;
                    var cat = ParseEnum<PlantCategory>(catName, asset.name, "categories");
                    groups[cat].Add(id);
                }
            }
        }

        plantLayers = layers;
        plantAssetsById = assetsById;
        plantGroups = groups;
    }

    private static void EnsureZombiesLoaded()
    {
        if (zombieGroups != null)
        {
            return;
        }
        var groups = new Dictionary<ZombieCategory, HashSet<int>>();
        foreach (ZombieCategory cat in Enum.GetValues(typeof(ZombieCategory)))
        {
            groups[cat] = new HashSet<int>();
        }
        var types = new HashSet<int>();
        var assetsById = new Dictionary<int, ZombieDataAsset>();
        var waterForms = new Dictionary<int, int>();
        var landForms = new Dictionary<int, int>();

        var loaded = externalZombies != null
            ? externalZombies.Where(a => a != null).OrderBy(a => a.ZombieTypeId).ToArray()
            : Resources.LoadAll<ZombieDataAsset>("data/zombies").OrderBy(a => a.ZombieTypeId).ToArray();

        foreach (ZombieDataAsset asset in loaded)
        {
            int id = asset.ZombieTypeId;
            assetsById[id] = asset;
            types.Add(id);
            if (asset.Categories != null)
            {
                foreach (string catName in asset.Categories)
                {
                    if (string.IsNullOrEmpty(catName)) continue;
                    var cat = ParseEnum<ZombieCategory>(catName, asset.name, "categories");
                    groups[cat].Add(id);
                }
            }
            int wf = asset.WaterFormId;
            if (wf >= 0)
            {
                waterForms[id] = wf;
                if (!landForms.ContainsKey(wf))
                {
                    landForms[wf] = id;
                }
            }
        }

        zombieTypes = types;
        zombieAssetsById = assetsById;
        toWater = waterForms;
        toLand = landForms;
        zombieGroups = groups;
    }
}
