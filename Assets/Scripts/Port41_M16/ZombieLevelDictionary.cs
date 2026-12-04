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

public static class ZombieLevelDictionary
{
    public static Dictionary<int, Dictionary<int, int>> ZombieLevelConfigs = new Dictionary<int, Dictionary<int, int>>
    {
        { 0, new Dictionary<int, int> { { 1, 100 } } },
        { 1, new Dictionary<int, int> { { 1, 80 }, { 2, 18 }, { 3, 2 } } },
        { 2, new Dictionary<int, int> { { 1, 55 }, { 2, 35 }, { 3, 9 }, { 4, 1 } } },
        { 3, new Dictionary<int, int> { { 1, 30 }, { 2, 45 }, { 3, 20 }, { 4, 4 }, { 5, 1 } } },
        { 4, new Dictionary<int, int> { { 1, 15 }, { 2, 35 }, { 3, 35 }, { 4, 12 }, { 5, 3 }, { 6, 0 } } },
        { 5, new Dictionary<int, int> { { 1, 5 }, { 2, 25 }, { 3, 40 }, { 4, 22 }, { 5, 6 }, { 6, 2 } } },
        { 6, new Dictionary<int, int> { { 1, 0 }, { 2, 15 }, { 3, 35 }, { 4, 30 }, { 5, 15 }, { 6, 5 } } },
        { 7, new Dictionary<int, int> { { 1, 0 }, { 2, 8 }, { 3, 25 }, { 4, 35 }, { 5, 20 }, { 6, 10 }, { 7, 2 } } },
        { 8, new Dictionary<int, int> { { 1, 0 }, { 2, 3 }, { 3, 15 }, { 4, 40 }, { 5, 25 }, { 6, 12 }, { 7, 4 }, { 8, 1 } } },
        { 9, new Dictionary<int, int> { { 1, 0 }, { 2, 1 }, { 3, 8 }, { 4, 30 }, { 5, 35 }, { 6, 18 }, { 7, 6 }, { 8, 2 } } },
        { 10, new Dictionary<int, int> { { 1, 0 }, { 2, 0 }, { 3, 5 }, { 4, 20 }, { 5, 35 }, { 6, 25 }, { 7, 10 }, { 8, 4 }, { 9, 1 } } },
        { 11, new Dictionary<int, int> { { 1, 0 }, { 2, 0 }, { 3, 3 }, { 4, 15 }, { 5, 30 }, { 6, 30 }, { 7, 15 }, { 8, 5 }, { 9, 2 } } },
        { 12, new Dictionary<int, int> { { 1, 0 }, { 2, 0 }, { 3, 1 }, { 4, 10 }, { 5, 25 }, { 6, 35 }, { 7, 18 }, { 8, 7 }, { 9, 3 }, { 10, 1 } } },
        { 13, new Dictionary<int, int> { { 1, 0 }, { 2, 0 }, { 3, 0 }, { 4, 6 }, { 5, 20 }, { 6, 40 }, { 7, 20 }, { 8, 10 }, { 9, 3 }, { 10, 1 } } },
        { 14, new Dictionary<int, int> { { 1, 0 }, { 2, 0 }, { 3, 0 }, { 4, 3 }, { 5, 15 }, { 6, 35 }, { 7, 30 }, { 8, 12 }, { 9, 4 }, { 10, 1 } } },
        { 15, new Dictionary<int, int> { { 1, 0 }, { 2, 0 }, { 3, 0 }, { 4, 1 }, { 5, 10 }, { 6, 30 }, { 7, 35 }, { 8, 15 }, { 9, 6 }, { 10, 2 }, { 11, 1 } } },
    };

    public static int GetRandomZombieLevel(int gameLevel)
    {
        var prob = GetZombieLevelProbabilitySmart(gameLevel);
        int total = 0;
        foreach (var kv in prob)
            if (kv.Value > 0) total += kv.Value;
        if (total <= 0) return Mathf.Clamp(gameLevel, 1, 5);
        int roll = UnityEngine.Random.Range(0, total);
        int acc = 0;
        foreach (var kv in prob)
        {
            if (kv.Value <= 0) continue;
            acc += kv.Value;
            if (roll < acc) return kv.Key;
        }
        return Mathf.Clamp(gameLevel, 1, 5);
    }

    public static Dictionary<int, int> GetZombieLevelProbability(int level)
    {
        if (ZombieLevelConfigs.TryGetValue(level, out var exact))
            return exact;
        return ZombieLevelConfigs[15];
    }

    public static Dictionary<int, int> GetZombieLevelProbabilitySmart(int level)
    {
        var baseProb = GetZombieLevelProbability(Mathf.Min(level, 15));
        if (level > 15)
        {
            int shift = level - 15;
            var shifted = new Dictionary<int, int>();
            foreach (var kv in baseProb)
            {
                if (kv.Value > 0)
                    shifted[kv.Key + shift] = kv.Value;
            }
            return shifted;
        }
        return new Dictionary<int, int>(baseProb);
    }

    public static bool ValidateProbabilityConfigs()
    {
        if (ZombieLevelConfigs == null || ZombieLevelConfigs.Count == 0) return false;
        foreach (var kv in ZombieLevelConfigs)
        {
            int sum = 0;
            foreach (var w in kv.Value.Values) sum += w;
            if (sum != 100) return false;
        }
        return true;
    }
}
