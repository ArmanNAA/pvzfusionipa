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
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine.U2D;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using AutoChess;
using RhythmGame;
using RhythmGameEditor;
using VarietyFX;
using PVPScaryPot;
using HuaLun;
using UI;

public static class MapData_cs
{
    public static readonly List<SceneType> SnowMaps = new List<SceneType>
    {
        (SceneType)40, (SceneType)18, (SceneType)26, (SceneType)32, (SceneType)20
    };

    public static readonly Dictionary<SceneType, string> SceneName = new Dictionary<SceneType, string>
    {
        { (SceneType)0, "白天" },
        { (SceneType)6, "6路白天" },
        { (SceneType)1, "黑夜" },
        { (SceneType)7, "6路黑夜" },
        { (SceneType)2, "泳池" },
        { (SceneType)3, "浓雾" },
        { (SceneType)4, "屋顶" },
        { (SceneType)10, "6路屋顶" },
        { (SceneType)12, "6路黄昏屋顶" },
        { (SceneType)13, "6路黑夜屋顶" },
        { (SceneType)22, "大泳池" },
        { (SceneType)21, "反转泳池" },
        { (SceneType)30, "熔岩之地" },
        { (SceneType)18, "雪地" },
        { (SceneType)40, "雪原黑夜" },
        { (SceneType)23, "屋顶泳池" },
        { (SceneType)26, "雪原泳池" },
        { (SceneType)32, "黑夜雪原泳池" },
        { (SceneType)28, "宝藏沙滩" },
        { (SceneType)34, "平顶山泳池黑夜" },
        { (SceneType)37, "火山" },
        { (SceneType)24, "大河奔流" },
        { (SceneType)8, "超级白天" },
        { (SceneType)9, "超级泳池" },
        { (SceneType)41, "诸神白天" },
        { (SceneType)43, "沙漠" },
        { (SceneType)46, "沼泽" }
    };

    public static readonly Dictionary<SceneType, SceneType> OldToNewMap = new Dictionary<SceneType, SceneType>
    {
        { (SceneType)6, (SceneType)2 },
        { (SceneType)7, (SceneType)3 },
        { (SceneType)2, (SceneType)26 },
        { (SceneType)3, (SceneType)32 },
        { (SceneType)10, (SceneType)23 },
        { (SceneType)12, (SceneType)33 },
        { (SceneType)13, (SceneType)34 }
    };

    static MapData_cs()
    {
        if (SceneManager.scenes != null)
        {
            foreach (var kv in SceneManager.scenes)
            {
                if (kv.Value != null && !string.IsNullOrEmpty(kv.Value.Name))
                    SceneName[kv.Key] = kv.Value.Name;
            }
        }
    }

    public static GameObject GetMap(SceneType sceneType, Board board)
    {
        if (board == null) return null;
        if (GameAPP.resourcesManager != null && GameAPP.resourcesManager.backgroundPrefabs.TryGetValue(sceneType, out var prefab) && prefab != null)
            return UnityEngine.Object.Instantiate(prefab, board.transform);
        return null;
    }

    public static SceneType GetNewSceneTypeFromOld(SceneType oldScene)
    {
        return OldToNewMap.TryGetValue(oldScene, out var next) ? next : oldScene;
    }

    public static SceneType GetRandomTravelSceneType()
    {
        var choices = new[] { 6, 7, 2, 3, 10, 13, 20, 21, 22, 23 };
        return (SceneType)choices[UnityEngine.Random.Range(0, choices.Length)];
    }

    public static string GetSceneName(SceneType sceneType)
    {
        return SceneName.TryGetValue(sceneType, out var n) ? n : sceneType.ToString();
    }

    public static SceneType GetTravelSceneType(int round)
    {
        if (round <= 3) return (SceneType)6;
        if (round <= 6) return (SceneType)7;
        if (round <= 9) return (SceneType)2;
        if (round <= 12) return (SceneType)3;
        if (round <= 15) return (SceneType)10;
        return round <= 18 ? (SceneType)12 : (SceneType)13;
    }

    public static void SceneSettings(Board board, SceneType sceneType)
    {
        if (board == null) return;
        if (SceneManager.scenes != null && SceneManager.scenes.TryGetValue(sceneType, out var scene) && scene != null)
        {
            scene.SceneSetting(board);
        }
        if (SnowMaps.Contains(sceneType))
        {
            board.boardTag.isNight |= sceneType == (SceneType)40 || sceneType == (SceneType)32;
        }
    }
}
