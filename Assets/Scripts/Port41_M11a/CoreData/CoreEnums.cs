using System;
using System.Collections.Generic;
using Port41.M11a;

public static class CoreEnums
{
    public static readonly HashSet<int> baiscPlants = new HashSet<int>(Port41CatalogIds.BasicPlantIds);
    public static readonly HashSet<int> nightSnowPlants = new HashSet<int>(Port41CatalogIds.NightSnowPlantIds);

    public static bool TryConvertTo<T>(this Enum value, out T result) where T : struct, Enum
    {
        if (value == null)
        {
            result = default;
            return false;
        }
        return Enum.TryParse(value.ToString(), true, out result) && Enum.IsDefined(typeof(T), result);
    }

    public static T ConvertTo<T>(this Enum value) where T : struct, Enum
    {
        return TryConvertTo<T>(value, out var res) ? res : default;
    }

    public static MusicType GetMusicType(this SceneType sceneType)
    {
        switch (sceneType)
        {
            case SceneType.Night:
            case SceneType.Night_6:
            case SceneType.Travel_roof_night:
            case SceneType.NightSnow:
            case SceneType.NightWinter:
            case SceneType.RoofPool_night:
            case SceneType.SnowPool_night:
                return MusicType.Night;
            case SceneType.Pool:
            case SceneType.NightPool:
            case SceneType.SuperPool:
            case SceneType.ReversalPool:
            case SceneType.BigPool:
            case SceneType.Roof_Pool:
            case SceneType.SnowPool:
            case SceneType.LavaPool:
            case SceneType.RoofPool_dusk:
                return MusicType.Pool;
            default:
                return MusicType.Day;
        }
    }

    private static void InitPlants()
    {
        if (baiscPlants.Count == 0)
        {
            foreach (int id in Port41CatalogIds.BasicPlantIds) baiscPlants.Add(id);
        }
        if (nightSnowPlants.Count == 0)
        {
            foreach (int id in Port41CatalogIds.NightSnowPlantIds) nightSnowPlants.Add(id);
        }
    }
}
