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

public class MapConfig : MonoBehaviour
{
    public static MapConfig Instance;
    public List<Vector3> pathPointList = new List<Vector3>();
    public readonly float minDistance;

    public float EndPoint { get; private set; }

    public MapConfig()
    {
    }
    private void Awake()
    {
        Instance = this;
        InitMapConfig();
    }
    public Vector3 GetPosition(float progress)
    {
        if (pathPointList == null || pathPointList.Count == 0) return Vector3.zero;
        if (pathPointList.Count == 1) return pathPointList[0];
        float p = Mathf.Clamp01(progress);
        float scaled = p * (pathPointList.Count - 1);
        int idx = Mathf.Min(Mathf.FloorToInt(scaled), pathPointList.Count - 2);
        return Vector3.Lerp(pathPointList[idx], pathPointList[idx + 1], scaled - idx);
    }
    public void InitMapConfig()
    {
        float len = 0f;
        if (pathPointList != null && pathPointList.Count >= 2)
        {
            for (int i = 1; i < pathPointList.Count; i++)
                len += Vector3.Distance(pathPointList[i - 1], pathPointList[i]);
        }
        EndPoint = len;
    }
}
