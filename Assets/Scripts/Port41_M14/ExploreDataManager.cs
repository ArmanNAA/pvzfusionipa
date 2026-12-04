using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;
using System.IO;
using System.Text.RegularExpressions;

public class ExploreDataManager : MonoBehaviour
{
    public static Dictionary<PlantType, LevelData> levelDataDic = new Dictionary<PlantType, LevelData>();

    public ExploreDataManager()
    {
    }
    public static LevelData GetExploreData(int level)
    {
        return GetLevelData((PlantType)level);
    }
    public static LevelData GetLevelData(PlantType thePlantType)
    {
        if (levelDataDic == null || levelDataDic.Count == 0) LoadData();
        if (levelDataDic != null && levelDataDic.TryGetValue(thePlantType, out var data) && data != null)
            return data;
        return new LevelData
        {
            level = thePlantType,
            maxWave = 10,
            gloveCD = 10f,
            zombiesToAppear = new List<ZombieType> { (ZombieType)0 },
        };
    }
    private static string LocalDirectory => Path.Combine(
        EvolutionSaveProfiles.Current.LegacySaves().DirectoryPath, "LevelData", "Explore");

    public static bool SaveData(LevelData data)
    {
        if (data == null || !new AtomicJsonSaveStore(LocalDirectory).TrySave($"{data.level}.json", data)) return false;
        LevelManager.DeleteLevelData(LevelType.Explore, (int)data.level, file: false);
        LoadData();
        return true;
    }

    internal static bool HasLocalData(PlantType plantType) =>
        File.Exists(Path.Combine(LocalDirectory, $"{plantType}.json"));

    internal static bool DeleteLocalData(PlantType plantType)
    {
        try
        {
            File.Delete(Path.Combine(LocalDirectory, $"{plantType}.json"));
        }
        catch (DirectoryNotFoundException)
        {
            // A profile with no local levels has nothing to delete.
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Debug.LogWarning($"Unable to delete the local Explore level: {error.Message}");
            return false;
        }
        LevelManager.DeleteLevelData(LevelType.Explore, (int)plantType, file: false);
        LoadData();
        return true;
    }

    public static void LoadData()
    {
        if (levelDataDic == null) levelDataDic = new Dictionary<PlantType, LevelData>();
        levelDataDic.Clear();
        string dir = LocalDirectory;
        foreach (string file in GetLocalFiles(dir))
        {
            if (!file.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) continue;
            try
            {
                LoadFile(Path.GetFileName(file), File.ReadAllText(file));
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Unable to read Explore level {Path.GetFileName(file)}: {error.Message}");
            }
        }
        var assets = Resources.LoadAll<TextAsset>("LevelData/Explore");
        if (assets == null || assets.Length == 0)
            assets = Resources.LoadAll<TextAsset>("LevelData/explore");
        if (assets != null)
        {
            foreach (var ta in assets)
            {
                if (ta != null) LoadFile(ta.name, ta.text);
            }
        }
    }
    private static string[] GetLocalFiles(string directory)
    {
        try
        {
            return Directory.GetFiles(directory);
        }
        catch (DirectoryNotFoundException)
        {
            return Array.Empty<string>();
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Debug.LogWarning($"Unable to list local Explore levels: {error.Message}");
            return Array.Empty<string>();
        }
    }

    private static void LoadFile(string fileName, string jsonData)
    {
        if (string.IsNullOrEmpty(jsonData)) return;
        try
        {
            var data = JsonUtility.FromJson<LevelData>(jsonData);
            if (data == null) return;
            if (!Enum.IsDefined(typeof(PlantType), data.level))
            {
                Debug.LogWarning("未知植物关卡类型: " + fileName);
            }
            if (!levelDataDic.ContainsKey(data.level))
            {
                levelDataDic.Add(data.level, data);
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("解析Explore关卡失败: " + fileName + " -> " + ex.Message);
        }
    }
}
