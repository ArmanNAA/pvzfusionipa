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

public class GridManager : MonoBehaviour
{
    private static GridManager _instance;
    public Vector2 TopLeftConer;
    public float gridWidth;
    public float gridLength;
    public float gridLength_narrow;
    public int columnNum;
    public int rowNum;
    public bool sixRow;
    public Color textColor;
    [Header("屋顶模式（斜率=0时为平地）")]
    public float roofSlope;
    public float roofOffset;
    public float yTopThreshold;
    public float yBottomThreshold;
    public float roofX;

    public static GridManager Instance => _instance != null ? _instance : (_instance = UnityEngine.Object.FindFirstObjectByType<GridManager>());
    private bool IsRoof => roofSlope != 0f;
    private bool Narrow => sixRow;

    public GridManager()
    {
    }
    public int GetColumnFromX(float x)
    {
        if (gridWidth > 0f)
            return Mathf.Clamp(Mathf.FloorToInt((x - TopLeftConer.x) / gridWidth), 0, Mathf.Max(0, columnNum - 1));
        return Lawnf.GetColumnFromX(x);
    }
    public Vector3 GetGridCenter(int col, int row)
    {
        if (gridWidth > 0f && gridLength > 0f)
        {
            float step = Narrow ? gridLength_narrow : gridLength;
            float gx = TopLeftConer.x + (col + 0.5f) * gridWidth;
            float gy = TopLeftConer.y - (row + 0.5f) * step + GetRoofHeightOffset(gx);
            return new Vector3(gx, gy, 0f);
        }
        return new Vector3(Lawnf.GetBoxXFromColumn(col), Lawnf.GetBoxYFromRow(row), 0f);
    }
    public Vector3 GetGridCenterFromWorld(float x, float y)
    {
        return GetGridCenter(GetColumnFromX(x), GetRowFromY(x, y));
    }
    private Vector3 GetGridCornerWorldPos(int col, int row, int corner)
    {
        float step = Narrow ? gridLength_narrow : gridLength;
        float w = gridWidth > 0f ? gridWidth : 1.35f;
        float h = step > 0f ? step : 1.4f;
        float left = TopLeftConer.x + col * w;
        float top = TopLeftConer.y - row * h;
        float x = (corner == 1 || corner == 2) ? left + w : left;
        float y = (corner == 2 || corner == 3) ? top - h : top;
        return new Vector3(x, y + GetRoofHeightOffset(x), 0f);
    }
    private float GetRoofHeightOffset(float x)
    {
        if (!IsRoof) return 0f;
        return x < roofX ? (roofX - x) * roofSlope : 0f;
    }
    public int GetRowFromY(float x, float y)
    {
        return IsRoof ? GetRowFromYRoof(x, y) : GetRowFromYNormal(y);
    }
    private int GetRowFromYNormal(float y)
    {
        float step = Narrow ? gridLength_narrow : gridLength;
        if (step > 0f)
            return Mathf.Clamp(Mathf.FloorToInt((TopLeftConer.y - y) / step), 0, Mathf.Max(0, rowNum - 1));
        return Lawnf.GetRowFromY(y);
    }
    private int GetRowFromYRoof(float x, float y)
    {
        return GetRowFromYNormal(y - GetRoofHeightOffset(x));
    }
}
