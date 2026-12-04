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

public class SpatialGrid2D : MonoBehaviour
{
    public static SpatialGrid2D Instance;
    [Header("网格设置 - 针对植物大战僵尸优化")]
    public float cellSizeX;
    public float cellSizeY;
    [Header("地图边界")]
    public float minX;
    public float maxX;
    public float minY;
    public float maxY;
    [Header("网格维度（自动计算）")]
    public int gridWidth;
    public int gridHeight;
    private Dictionary<int, HashSet<Zombie>> grid = new Dictionary<int, HashSet<Zombie>>();
    private Dictionary<Zombie, int> zombieCellMap = new Dictionary<Zombie, int>();

    public SpatialGrid2D()
    {
    }
    private void Awake()
    {
        Instance = this;
        if (cellSizeX <= 0f) cellSizeX = 1.5f;
        if (cellSizeY <= 0f) cellSizeY = 1.5f;
        if (maxX <= minX) { minX = -8f; maxX = 10f; }
        if (maxY <= minY) { minY = -5f; maxY = 5f; }
        gridWidth = Mathf.Max(1, Mathf.CeilToInt((maxX - minX) / cellSizeX));
        gridHeight = Mathf.Max(1, Mathf.CeilToInt((maxY - minY) / cellSizeY));
    }
    public void BatchGetNearbyZombies(Vector2[] positions, float radius, List<Zombie>[] results, int[] targetRows = null)
    {
        if (positions == null || results == null) return;
        int n = Mathf.Min(positions.Length, results.Length);
        for (int i = 0; i < n; i++)
        {
            int row = targetRows != null && i < targetRows.Length ? targetRows[i] : -1;
            results[i] = GetNearbyZombies(positions[i], radius, 10, row);
        }
    }
    private List<int> GetNearbyCellIndices(Vector2 position, float radius)
    {
        var res = new List<int>();
        float sx = cellSizeX > 0f ? cellSizeX : 1.5f;
        float sy = cellSizeY > 0f ? cellSizeY : 1.5f;
        int gw = Mathf.Max(1, gridWidth);
        int gh = Mathf.Max(1, gridHeight);
        int rx = Mathf.CeilToInt(radius / sx);
        int ry = Mathf.CeilToInt(radius / sy);
        int cx0 = Mathf.Clamp(Mathf.FloorToInt((position.x - minX) / sx), 0, gw - 1);
        int cy0 = Mathf.Clamp(Mathf.FloorToInt((position.y - minY) / sy), 0, gh - 1);
        for (int dy = -ry; dy <= ry; dy++)
            for (int dx = -rx; dx <= rx; dx++)
            {
                int x = cx0 + dx, y = cy0 + dy;
                if (x >= 0 && x < gw && y >= 0 && y < gh) res.Add(y * gw + x);
            }
        return res;
    }
    public List<Zombie> GetNearbyZombies(Vector2 position, float radius, int maxResults = 10, int targetRow = -1)
    {
        var results = new List<Zombie>();
        float r2 = radius * radius;
        var seen = new HashSet<Zombie>();
        foreach (int idx in GetNearbyCellIndices(position, radius))
        {
            if (grid != null && grid.TryGetValue(idx, out var cell) && cell != null)
            {
                foreach (var z in cell)
                {
                    if (z == null || z.theStatus == 1 || !seen.Add(z)) continue;
                    if (targetRow >= 0 && z.theZombieRow != targetRow) continue;
                    if (((Vector2)z.transform.position - position).sqrMagnitude <= r2)
                    {
                        results.Add(z);
                        if (results.Count >= maxResults) return results;
                    }
                }
            }
        }
        if (results.Count == 0 && Board.Instance != null)
        {
            var pool = targetRow >= 0 ? Lawnf.GetZombiesByRow(targetRow) : Lawnf.GetAllZombies(Board.Instance);
            foreach (var z in pool)
            {
                if (z == null || z.theStatus == 1) continue;
                if (((Vector2)z.transform.position - position).sqrMagnitude <= r2)
                {
                    results.Add(z);
                    if (results.Count >= maxResults) break;
                }
            }
        }
        return results;
    }
    public List<Zombie> GetNearbyZombiesInRow(Vector2 position, float xRadius, int row)
    {
        var res = new List<Zombie>();
        foreach (var z in Lawnf.GetZombiesByRow(row))
        {
            if (z != null && Mathf.Abs(z.transform.position.x - position.x) <= xRadius)
                res.Add(z);
        }
        return res;
    }
    private int WorldToCellIndex(Vector2 worldPos)
    {
        float sx = cellSizeX > 0f ? cellSizeX : 1.5f;
        float sy = cellSizeY > 0f ? cellSizeY : 1.5f;
        int gw = Mathf.Max(1, gridWidth);
        int gh = Mathf.Max(1, gridHeight);
        int cx = Mathf.Clamp(Mathf.FloorToInt((worldPos.x - minX) / sx), 0, gw - 1);
        int cy = Mathf.Clamp(Mathf.FloorToInt((worldPos.y - minY) / sy), 0, gh - 1);
        return cy * gw + cx;
    }
}
