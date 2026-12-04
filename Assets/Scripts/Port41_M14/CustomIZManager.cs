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

public class CustomIZManager
{
    private const int LocalLevelNumber = 10000;

    public static bool TryRegisterLocalLevel(out GameLevel.LevelData level)
    {
        level = null;
        GameLevel.LevelManager.Active();
        var registry = GameLevel.LevelManager.registry;
        registry.DynamicLevels.Remove((LevelType.IZ, LocalLevelNumber));
        var store = EvolutionSaveProfiles.Current.LegacySaves();
        var data = store.Load<IZData>("CustomIZ.json", out var source);
        if (source != JsonSaveSource.Primary && source != JsonSaveSource.Backup) return false;
        if (data.zombietTypes == null || data.zombietTypes.Count == 0) return false;
        if (!LevelLoader.TryRead(JsonUtility.ToJson(data), LocalLevelNumber + " 自定义我是僵尸",
            LevelSource.IZ, out var entry, out _)) return false;
        level = entry.Data;
        registry.RegisterDynamicLevel(level);
        return true;
    }

    public readonly Dictionary<string, IZData> customIZDatas = new Dictionary<string, IZData>();
    public List<string> levelNames = new List<string>();

    public CustomIZManager(string path)
    {
        customIZDatas = new Dictionary<string, IZData>();
        levelNames = new List<string>();
        LoadLevelData(path);
    }
    private void LoadLevelData(string path)
    {
        if (string.IsNullOrEmpty(path)) return;
        var assets = Resources.LoadAll<TextAsset>(path);
        if (assets == null || assets.Length == 0)
        {
            Debug.LogError("在 Resources/" + path + "中没有文件");
            return;
        }
        for (int i = 0; i < assets.Length; i++)
        {
            var asset = assets[i];
            if (asset == null) continue;
            var match = Regex.Match(asset.name, "CustomIZ(.*)");
            if (match.Success)
            {
                try
                {
                    var data = JsonUtility.FromJson<IZData>(asset.text);
                    if (data != null && !customIZDatas.ContainsKey(match.Groups[1].Value))
                    {
                        customIZDatas.Add(match.Groups[1].Value, data);
                        levelNames.Add(match.Groups[1].Value);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError("加载CustomIZ关卡失败: " + asset.name + " -> " + ex.Message);
                }
            }
        }
    }
}
