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

public class BoardData
{
    public Board board;
    public int theSun;
    public int extraSun;
    public float waveInterval = 30f;
    public Dictionary<int, int> zombieLevelDic = new Dictionary<int, int>();

    public BoardData()
    {
    }
    public int GetZombieLevel()
    {
        if (zombieLevelDic == null || zombieLevelDic.Count == 0) return 0;
        int total = 0;
        foreach (var kv in zombieLevelDic)
            if (kv.Value > 0) total += kv.Value;
        if (total <= 0)
        {
            foreach (var kv in zombieLevelDic) return kv.Key;
            return 0;
        }
        int roll = UnityEngine.Random.Range(0, total);
        int acc = 0;
        foreach (var kv in zombieLevelDic)
        {
            if (kv.Value <= 0) continue;
            acc += kv.Value;
            if (roll < acc) return kv.Key;
        }
        return 0;
    }
}
