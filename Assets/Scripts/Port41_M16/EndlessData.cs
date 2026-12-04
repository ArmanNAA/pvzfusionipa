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

public class EndlessData : MonoBehaviour
{
    public static readonly List<ValueTuple<ZombieType, int>> SandZombiePool = new List<ValueTuple<ZombieType, int>>
    {
        ((ZombieType)0, 1),
        ((ZombieType)2, 2), ((ZombieType)3, 2), ((ZombieType)5, 2), ((ZombieType)8, 2), ((ZombieType)25, 2), ((ZombieType)20, 2),
        ((ZombieType)4, 3), ((ZombieType)6, 3), ((ZombieType)59, 3), ((ZombieType)68, 3), ((ZombieType)28, 3), ((ZombieType)67, 3), ((ZombieType)58, 3), ((ZombieType)33, 3),
        ((ZombieType)106, 4), ((ZombieType)9, 4), ((ZombieType)10, 4), ((ZombieType)16, 4), ((ZombieType)18, 4), ((ZombieType)17, 4), ((ZombieType)19, 4), ((ZombieType)24, 4), ((ZombieType)32, 4), ((ZombieType)35, 4), ((ZombieType)123, 4), ((ZombieType)38, 4), ((ZombieType)31, 4), ((ZombieType)45, 4), ((ZombieType)61, 4), ((ZombieType)66, 4), ((ZombieType)91, 4), ((ZombieType)64, 4), ((ZombieType)114, 4), ((ZombieType)72, 4), ((ZombieType)89, 4),
        ((ZombieType)71, 5), ((ZombieType)14, 5), ((ZombieType)27, 5), ((ZombieType)109, 5), ((ZombieType)21, 5), ((ZombieType)29, 5), ((ZombieType)119, 5), ((ZombieType)112, 5), ((ZombieType)36, 5), ((ZombieType)122, 5), ((ZombieType)124, 5), ((ZombieType)39, 5), ((ZombieType)63, 5), ((ZombieType)30, 5), ((ZombieType)34, 5), ((ZombieType)26, 5), ((ZombieType)76, 5), ((ZombieType)77, 5), ((ZombieType)90, 5), ((ZombieType)88, 5), ((ZombieType)82, 5), ((ZombieType)81, 5), ((ZombieType)87, 5), ((ZombieType)126, 5), ((ZombieType)80, 5), ((ZombieType)52, 5), ((ZombieType)75, 5),
        ((ZombieType)40, 6), ((ZombieType)104, 6), ((ZombieType)15, 6), ((ZombieType)70, 6)
    };

    public EndlessData() { }

    public static List<ZombieType> GetSandZombieTypes(int round)
    {
        round = Mathf.Max(1, round);
        int maxTier = Mathf.Min(6, 2 + (round - 1) / 2);
        int count = Mathf.Min(12, 2 + round / 2);
        var candidates = SandZombiePool.FindAll(entry => entry.Item2 <= maxTier);
        var roster = new List<ZombieType>(count);
        while (roster.Count < count && candidates.Count > 0)
        {
            int index = UnityEngine.Random.Range(0, candidates.Count);
            if (candidates[index].Item2 < round / 3)
                index = UnityEngine.Random.Range(0, candidates.Count);
            roster.Add(candidates[index].Item1);
            candidates.RemoveAt(index);
        }
        return roster;
    }

        public void Test()
    {
        var list = GetSandZombieTypes(10);
        var names = new List<string>(list.Count);
        for (int i = 0; i < Mathf.Min(10, list.Count); i++)
            names.Add(list[i].ToString());
        Debug.Log($"[EndlessData] Round 10 pool={list.Count}: {string.Join(", ", names)}");
    }
}
