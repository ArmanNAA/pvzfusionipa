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

public class MapEditor : MonoBehaviour
{
    public bool build;
    public int theTotalColumn;
    public int theTotalRow;
    public int startColumn;
    public int endColumn;
    public int startRow;
    public int endRow;
    private readonly List<GameObject> objs = new List<GameObject>();
    private readonly List<GameObject> objs2 = new List<GameObject>();

    public MapEditor()
    {
    }
    private void Build()
    {
        if (!build) return;
        foreach (var o in objs) if (o != null) DestroyImmediate(o);
        foreach (var o in objs2) if (o != null) DestroyImmediate(o);
        objs.Clear();
        objs2.Clear();
        var prefab = Resources.Load<GameObject>("custommap/BlockDark");
        int cols = Mathf.Max(1, theTotalColumn);
        int rows = Mathf.Max(1, theTotalRow);
        for (int c = startColumn; c <= endColumn && c < cols; c++)
        {
            for (int r = startRow; r <= endRow && r < rows; r++)
            {
                if (prefab == null) continue;
                Vector3 pos = new Vector3(Lawnf.GetBoxXFromColumn(c), Lawnf.GetBoxYFromRow(r), 0f);
                var go = Instantiate(prefab, pos, Quaternion.identity, transform);
                objs.Add(go);
            }
        }
        build = false;
    }
    private void OnDrawGizmos()
    {
        if (build) Build();
    }
}
