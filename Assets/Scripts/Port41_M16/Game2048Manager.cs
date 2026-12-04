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

public class Game2048Manager : MonoBehaviour
{
    private const int TargetTileValue = 2048;
    public Board board;
    private int range;
    private bool over;
    private bool stop;
    private readonly float moveSpeed = 15f;
    private bool isAnimating;
    private bool tileMoved;
    private Plant winningTile;
    private List<Plant> movingPlants = new List<Plant>();
    private readonly List<PlantType> UpgradeRoute = new List<PlantType>();

    public bool MoveInProgress => isAnimating;

    public Game2048Manager()
    {
    }
    private void EnsureUpgradeRoute()
    {
        if (UpgradeRoute.Count > 0) return;
        int[] route = { 0, 1001, 1034, 1030, 1008, 1105, 1032, 1017, 1106, 1168, 1165, 907, 901 };
        for (int i = 0; i < route.Length; i++) UpgradeRoute.Add((PlantType)route[i]);
    }
    private static void RegisterBoardPlant(Board b, GameObject go)
    {
        if (b == null || b.plantArray == null || go == null) return;
        for (int i = 0; i < b.plantArray.Length; i++) if (b.plantArray[i] == go) return;
        for (int i = 0; i < b.plantArray.Length; i++) if (b.plantArray[i] == null) { b.plantArray[i] = go; return; }
    }
    private Plant PlantAt(int col, int row)
    {
        if (board == null) return null;
        foreach (var go in board.plantArray)
        {
            if (go != null && go.activeInHierarchy && go.TryGetComponent<Plant>(out var p)
                && p.thePlantColumn == col && p.thePlantRow == row && p.thePlantHealth > 0)
                return p;
        }
        return null;
    }
    private Plant SpawnTileAt(int col, int row, PlantType pt)
    {
        if (board == null) return null;
        Plant p = null;
        if (board.createPlant != null && GameAPP.plantPrefab != null
            && GameAPP.plantPrefab.TryGetValue((int)pt, out var pf) && pf != null)
        {
            var go = board.createPlant.SetPlant(col, row, (int)pt, isFreeSet: true);
            if (go != null) p = go.GetComponent<Plant>();
        }
        if (p == null)
        {
            var go = new GameObject($"Plant2048_{(int)pt}_{col}_{row}");
            go.transform.SetParent(board.transform, false);
            new GameObject("Shadow").transform.SetParent(go.transform, false);
            p = go.AddComponent<Plant>();
            p.board = board;
            p.thePlantColumn = col;
            p.thePlantRow = row;
            p.thePlantType = (int)pt;
            go.transform.position = new Vector3(Lawnf.GetBoxXFromColumn(col), Lawnf.GetBoxYFromRow(row), 0f);
            RegisterBoardPlant(board, go);
        }
        SetTileValue(p, UpgradeRoute.IndexOf(pt));
        board.EnsureGridSystem();
        return p;
    }

    private static void SetTileValue(Plant plant, int index)
    {
        int value = 2 << index;
        plant.thePlantMaxHealth = value;
        plant.thePlantHealth = value;
    }

    private bool CanMerge(Plant first, Plant second)
    {
        if (first == null || second == null || first.thePlantType != second.thePlantType) return false;
        int index = UpgradeRoute.IndexOf((PlantType)first.thePlantType);
        return index >= 0 && index + 1 < UpgradeRoute.Count;
    }

    private bool IsGameOver()
    {
        if (over) return true;
        if (board == null) return false;
        int cols = range, rows = range;
        for (int c = 0; c < cols; c++)
            for (int r = 0; r < rows; r++)
                if (PlantAt(c, r) == null) return false;
        for (int c = 0; c < cols; c++)
        {
            for (int r = 0; r < rows; r++)
            {
                var p = PlantAt(c, r);
                if (p == null) continue;
                var right = c + 1 < cols ? PlantAt(c + 1, r) : null;
                var down = r + 1 < rows ? PlantAt(c, r + 1) : null;
                if (CanMerge(p, right) || CanMerge(p, down))
                    return false;
            }
        }
        return true;
    }
    private Plant MixPlant(Plant plant1, Plant plant2)
    {
        int idx = UpgradeRoute.IndexOf((PlantType)plant1.thePlantType);
        PlantType nextType = UpgradeRoute[idx + 1];
        int c = plant1.thePlantColumn, r = plant1.thePlantRow;
        plant2.RemoveFromList();
        board.theSun += (idx + 2) * 25;
        plant2.gameObject.SetActive(false);
        Destroy(plant2.gameObject);
        Plant merged = plant1;
        if (GameAPP.plantPrefab != null && GameAPP.plantPrefab.TryGetValue((int)nextType, out var npf)
            && npf != null && board.createPlant != null)
        {
            plant1.RemoveFromList();
            plant1.gameObject.SetActive(false);
            Destroy(plant1.gameObject);
            board.EnsureGridSystem();
            merged = SpawnTileAt(c, r, nextType);
        }
        else
        {
            plant1.thePlantType = (int)nextType;
            SetTileValue(plant1, idx + 1);
            GameAPP.PlaySound(3);
            board.EnsureGridSystem();
        }
        if (merged != null && merged.thePlantMaxHealth >= TargetTileValue && winningTile == null)
            winningTile = merged;
        return merged;
    }
    private bool SlideLine(List<(int c, int r)> coords)
    {
        bool anyMoved = false;
        var plants = new List<Plant>();
        for (int i = 0; i < coords.Count; i++)
        {
            var p = PlantAt(coords[i].c, coords[i].r);
            if (p != null) plants.Add(p);
        }
        int writeIdx = 0;
        int readIdx = 0;
        while (readIdx < plants.Count)
        {
            Plant cur = plants[readIdx];
            var dst = coords[writeIdx];
            if (readIdx + 1 < plants.Count && CanMerge(cur, plants[readIdx + 1]))
            {
                Plant second = plants[readIdx + 1];
                if (cur.thePlantColumn != dst.c || cur.thePlantRow != dst.r)
                {
                    MovePlantWithAnimation(cur, dst.c, dst.r);
                    anyMoved = true;
                }
                MixPlant(cur, second);
                anyMoved = true;
                readIdx += 2;
                writeIdx++;
            }
            else
            {
                if (cur.thePlantColumn != dst.c || cur.thePlantRow != dst.r)
                {
                    MovePlantWithAnimation(cur, dst.c, dst.r);
                    anyMoved = true;
                }
                readIdx++;
                writeIdx++;
            }
        }
        board?.EnsureGridSystem();
        return anyMoved;
    }
    private bool SlideBoard(int dc, int dr)
    {
        if (board == null) return false;
        int cols = range, rows = range;
        bool moved = false;
        if (dc != 0)
        {
            for (int r = 0; r < rows; r++)
            {
                var line = new List<(int, int)>(cols);
                if (dc < 0) for (int c = 0; c < cols; c++) line.Add((c, r));
                else for (int c = cols - 1; c >= 0; c--) line.Add((c, r));
                if (SlideLine(line)) moved = true;
            }
        }
        else
        {
            for (int c = 0; c < cols; c++)
            {
                var line = new List<(int, int)>(rows);
                if (dr < 0) for (int r = 0; r < rows; r++) line.Add((c, r));
                else for (int r = rows - 1; r >= 0; r--) line.Add((c, r));
                if (SlideLine(line)) moved = true;
            }
        }
        return moved;
    }
    private void FinishSlide()
    {
        isAnimating = false;
        if (board == null || Board.Instance != board || board.over || board.droppedAwardOrOver) return;
        if (winningTile != null)
        {
            Vector2 position = new Vector2(Lawnf.GetBoxXFromColumn(winningTile.thePlantColumn),
                Lawnf.GetBoxYFromRow(winningTile.thePlantRow));
            if (Lawnf.SetAward(board, position, killZombie: true) != null)
            {
                stop = true;
                board.droppedAwardOrOver = true;
                board.boardStatistics?.GameOver(GameResult.Victory);
            }
            winningTile = null;
        }
        if (!stop && tileMoved) SetPlant();
        tileMoved = false;
        over = !stop && IsGameOver();
    }
    private void MovePlantWithAnimation(Plant plant, int newCol, int newRow)
    {
        if (plant == null) return;
        if (plant.thePlantRow != newRow)
            UnitVisualEffectBridge.GetOrAdd(plant.gameObject).SetSortingLayerAndOrder($"plant{board.VisualRow(newRow)}", 0);
        plant.thePlantColumn = newCol;
        plant.thePlantRow = newRow;
        if (!movingPlants.Contains(plant)) movingPlants.Add(plant);
    }
    private void PlantPositionUpdate()
    {
        float step = (moveSpeed > 0f ? moveSpeed : 15f) * Time.deltaTime;
        for (int i = movingPlants.Count - 1; i >= 0; i--)
        {
            var p = movingPlants[i];
            if (p == null) { movingPlants.RemoveAt(i); continue; }
            Vector3 target = new Vector3(Lawnf.GetBoxXFromColumn(p.thePlantColumn), Lawnf.GetBoxYFromRow(p.thePlantRow), p.transform.position.z);
            p.transform.position = Vector3.MoveTowards(p.transform.position, target, step);
            if ((p.transform.position - target).sqrMagnitude <= 0.0001f)
            {
                p.transform.position = target;
                movingPlants.RemoveAt(i);
            }
        }
    }
    private void SetPlant()
    {
        if (board == null) return;
        EnsureUpgradeRoute();
        int cols = range, rows = range;
        var empty = new List<(int c, int r)>();
        for (int c = 0; c < cols; c++)
            for (int r = 0; r < rows; r++)
                if (PlantAt(c, r) == null) empty.Add((c, r));
        if (empty.Count == 0) return;
        var pick = empty[UnityEngine.Random.Range(0, empty.Count)];
        PlantType spawnType = UpgradeRoute.Count > 1 && UnityEngine.Random.value < 0.1f ? UpgradeRoute[1] : UpgradeRoute[0];
        SpawnTileAt(pick.c, pick.r, spawnType);
    }

    internal bool Swipe(M16SwipeDirection direction)
    {
        if (!isActiveAndEnabled || board == null || Board.Instance != board || board.over || board.droppedAwardOrOver
            || stop || over || isAnimating || !M16WorldPointer.CanPlay || TouchSkillRouter.ModalOpen)
            return false;
        if (IsGameOver())
        {
            over = true;
            return false;
        }
        Vector2Int offset = M16GridGestureSurface.CellOffset(direction);
        isAnimating = true;
        tileMoved = SlideBoard(offset.x, offset.y);
        return true;
    }

    private void OnDisable()
    {
        touchTracking = false;
    }
    private void Start()
    {
        if (board == null) board = Board.Instance;
        if (board == null) return;
        range = Mathf.Min(board.columnNum, board.roadNum);
        board.SetRedLine(range - 1);
        EnsureUpgradeRoute();
        if (Lawnf.GetAllPlants(board).Count == 0)
        {
            SetPlant();
            SetPlant();
        }
    }
    private bool touchTracking;
    private int touchPointer;
    private Vector2 touchOrigin;
    private bool loseMenuShown;

    private void Update()
    {
        if (M16WorldPointer.CanPlay && !TouchSkillRouter.ModalOpen)
        {
            PlantPositionUpdate();
            if (isAnimating && movingPlants.Count == 0) FinishSlide();
        }
        HandleSwipeInput();
        if (over && !loseMenuShown && M16WorldPointer.CanPlay && !TouchSkillRouter.ModalOpen)
        {
            loseMenuShown = true;
            GameAPP.PlaySound(40);
            UIMgr.EnterLoseMenu("2048没有可移动的植物！");
        }
    }

    private void HandleSwipeInput()
    {
        if (over || stop || !M16WorldPointer.CanPlay || TouchSkillRouter.ModalOpen)
        {
            touchTracking = false;
            return;
        }
        if (GameAPP.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
        {
            Swipe(M16SwipeDirection.Up);
            return;
        }
        if (GameAPP.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
        {
            Swipe(M16SwipeDirection.Down);
            return;
        }
        if (GameAPP.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
        {
            Swipe(M16SwipeDirection.Left);
            return;
        }
        if (GameAPP.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
        {
            Swipe(M16SwipeDirection.Right);
            return;
        }
        if (TryGetComponent<M16GridGestureSession>(out _)) return;
        if (!touchTracking)
        {
            if (M16WorldPointer.TryGetPressedLawnPointer(out int pointerId, out Vector2 origin))
            {
                touchTracking = true;
                touchPointer = pointerId;
                touchOrigin = origin;
            }
            return;
        }
        if (!M16WorldPointer.TryRead(touchPointer, out Vector2 screen, out TouchPhase phase)
            || phase == TouchPhase.Canceled || !M16WorldPointer.CanBeginOnLawn(touchPointer, screen))
        {
            touchTracking = false;
            return;
        }
        Vector2 delta = screen - touchOrigin;
        if (M16GridGestureSurface.TryClassifySwipe(delta, M16GridGestureSurface.SwipeThreshold, out M16SwipeDirection dir))
        {
            touchTracking = false;
            Swipe(dir);
            return;
        }
        if (phase == TouchPhase.Ended)
            touchTracking = false;
    }
}
