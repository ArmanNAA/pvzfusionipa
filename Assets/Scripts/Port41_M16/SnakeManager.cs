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

public class SnakeManager : MonoBehaviour
{
    public enum Direction
    {
    Up = 0,
    Down = 1,
    Left = 2,
    Right = 3,
    }

    public class SnakeLine
    {
        public LineRenderer line;
        public Plant plant1;
        public Plant plant2;

        public SnakeLine(Plant from, Plant to, LineRenderer template)
        {
            plant1 = from;
            plant2 = to;
            if (from != null)
            {
                if (template != null)
                    line = UnityEngine.Object.Instantiate(template, from.transform, false);
                else
                {
                    var go = new GameObject("SnakeLine", typeof(LineRenderer));
                    go.transform.SetParent(from.transform, false);
                    line = go.GetComponent<LineRenderer>();
                    line.startWidth = 0.12f;
                    line.endWidth = 0.12f;
                }
                line.positionCount = 2;
                line.useWorldSpace = true;
                line.sortingLayerName = "lowup";
            }
            UpdateLine();
        }

        public void UpdateLine()
        {
            if (line == null) return;
            line.enabled = plant1 != null && plant2 != null
                && Mathf.Abs(plant1.thePlantColumn - plant2.thePlantColumn) <= 1
                && Mathf.Abs(plant1.thePlantRow - plant2.thePlantRow) <= 1;
            if (!line.enabled) return;
            line.SetPosition(0, plant1.transform.position);
            line.SetPosition(1, plant2.transform.position);
        }
    }

    public Board board;
    private Plant head;
    private Direction direction;
    private float moveTimer;
    private Present present;
    private int restPresent = 54;
    private float refillTimer;
    private bool change;
    private readonly List<SnakeLine> lines = new List<SnakeLine>();
    private LineRenderer lineTemplate;
    private readonly List<Plant> body = new List<Plant>();
    private bool isGameOver;
    private static readonly PlantType[] BodyPool = { (PlantType)5, (PlantType)1016, (PlantType)1012, (PlantType)1011, (PlantType)1013 };

    private Plant Tail => body.Count > 0 ? body[body.Count - 1] : head;

    public Direction Facing => direction;

    public SnakeManager()
    {
    }
    private PlantType GetPlantType()
    {
        return BodyPool[UnityEngine.Random.Range(0, BodyPool.Length)];
    }
    private static void RegisterBoardPlant(Board b, GameObject go)
    {
        if (b == null || b.plantArray == null || go == null) return;
        for (int i = 0; i < b.plantArray.Length; i++) if (b.plantArray[i] == go) return;
        for (int i = 0; i < b.plantArray.Length; i++) if (b.plantArray[i] == null) { b.plantArray[i] = go; return; }
    }
    private int MaxCols => board != null ? (board.SceneLayout?.Columns ?? (board.boxType != null ? Mathf.Min(9, board.boxType.GetLength(0)) : 9)) : 9;
    private int MaxRows => board != null ? (board.SceneLayout?.Rows ?? board.roadNum) : 6;
    private Plant SpawnSnakePlant(int col, int row, PlantType pt)
    {
        if (board == null) return null;
        if (board.createPlant != null && GameAPP.plantPrefab != null
            && GameAPP.plantPrefab.TryGetValue((int)pt, out var pf) && pf != null)
        {
            var go = board.createPlant.SetPlant(col, row, (int)pt, isFreeSet: true);
            if (go != null && go.TryGetComponent<Plant>(out var pl)) return pl;
        }
        var obj = new GameObject($"SnakePlant_{(int)pt}_{col}_{row}");
        obj.transform.SetParent(board.transform, false);
        new GameObject("Shadow").transform.SetParent(obj.transform, false);
        var p = obj.AddComponent<Plant>();
        p.board = board;
        p.thePlantColumn = col;
        p.thePlantRow = row;
        p.thePlantType = (int)pt;
        p.thePlantMaxHealth = 300;
        p.thePlantHealth = 300;
        obj.transform.position = new Vector3(Lawnf.GetBoxXFromColumn(col), Lawnf.GetBoxYFromRow(row), 0f);
        RegisterBoardPlant(board, obj);
        board.EnsureGridSystem();
        return p;
    }
    private Vector2Int GetTargetGrid(int theColumn, int theRow)
    {
        int maxCol = MaxCols - 1;
        int maxRow = MaxRows - 1;
        int col = theColumn, row = theRow;
        switch (direction)
        {
            case Direction.Up: row = row == 0 ? maxRow : row - 1; break;
            case Direction.Down: row = row == maxRow ? 0 : row + 1; break;
            case Direction.Left: col = col == 0 ? maxCol : col - 1; break;
            case Direction.Right: col = col == maxCol ? 0 : col + 1; break;
        }
        return new Vector2Int(col, row);
    }
    private void MoveBox(int theColumn, int theRow)
    {
        if (board == null || isGameOver || MaxCols <= 0 || MaxRows <= 0) return;
        var next = GetTargetGrid(theColumn, theRow);
        for (int i = 1; i < body.Count; i++)
        {
            if (body[i] != null && body[i].thePlantColumn == next.x && body[i].thePlantRow == next.y)
            {
                TriggerGameOver();
                return;
            }
        }
        MoveSnake(next.x, next.y);
    }
    private void MoveSnake(int theColumn, int theRow)
    {
        if (head == null && body.Count > 0) head = body[0];
        if (head == null) return;
        if (!body.Contains(head)) body.Insert(0, head);

        int prevTailCol = Tail.thePlantColumn;
        int prevTailRow = Tail.thePlantRow;

        for (int i = body.Count - 1; i > 0; i--)
        {
            if (body[i] == null || body[i - 1] == null) continue;
            MoveSegment(body[i], body[i - 1].thePlantColumn, body[i - 1].thePlantRow);
        }

        MoveSegment(head, theColumn, theRow);

        bool atePresent = present != null && present.thePlantColumn == theColumn && present.thePlantRow == theRow;
        if (atePresent)
        {
            if (board != null)
            {
                present.RemoveFromList();
                board.theSun += 50;
            }
            present.gameObject.SetActive(false);
            Destroy(present.gameObject);
            present = null;
            var seg = SpawnSnakePlant(prevTailCol, prevTailRow, GetPlantType());
            if (seg != null) body.Add(seg);
            GameAPP.PlaySound(3);
        }
        board?.EnsureGridSystem();
        UpdateLines();
    }

    private void MoveSegment(Plant segment, int column, int row)
    {
        if (row != segment.thePlantRow)
            UnitVisualEffectBridge.GetOrAdd(segment.gameObject).SetSortingLayerAndOrder($"plant{board.VisualRow(row)}", 0);
        segment.thePlantColumn = column;
        segment.thePlantRow = row;
        segment.transform.position = new Vector3(Lawnf.GetBoxXFromColumn(column), Lawnf.GetBoxYFromRow(row),
            segment.transform.position.z);
    }

    private void MoveUpdate()
    {
        if (!CanPlay) return;
        moveTimer += Time.deltaTime;
        if (moveTimer >= 0.375f)
        {
            moveTimer = 0f;
            if (head != null) MoveBox(head.thePlantColumn, head.thePlantRow);
            change = false;
        }
    }
    private void Start()
    {
        if (board == null) board = Board.Instance;
        var linePrefab = Resources.Load<GameObject>("magnet/MagnetLine");
        if (linePrefab != null) lineTemplate = linePrefab.GetComponent<LineRenderer>();
        if (board != null && head == null)
        {
            foreach (var go in board.plantArray)
            {
                if (go != null && go.TryGetComponent<Plant>(out var pl) && !(pl is Present))
                {
                    head = pl;
                    if (!body.Contains(pl)) body.Add(pl);
                }
            }
            if (head == null)
            {
                head = SpawnSnakePlant(2, 3, (PlantType)1014);
                if (head != null && !body.Contains(head)) body.Add(head);
            }
            UpdateLines();
        }
    }
    private void SummonUpdate()
    {
        if (!CanPlay || present != null || restPresent <= 0) return;
        refillTimer -= Time.deltaTime;
        if (refillTimer > 0f) return;
        refillTimer = 1f;
        int maxCols = MaxCols;
        int maxRows = MaxRows;
        var free = new List<(int c, int r)>();
        for (int c = 0; c < maxCols; c++)
        {
            for (int r = 0; r < maxRows; r++)
            {
                bool occ = false;
                foreach (var b in body) if (b != null && b.thePlantColumn == c && b.thePlantRow == r) { occ = true; break; }
                if (!occ) free.Add((c, r));
            }
        }
        if (free.Count == 0) return;
        var cell = free[UnityEngine.Random.Range(0, free.Count)];
        var spawned = SpawnSnakePlant(cell.c, cell.r, (PlantType)256);
        if (spawned != null)
        {
            if (!spawned.TryGetComponent<Present>(out present))
                present = spawned.gameObject.AddComponent<Present>();
            present.thePlantColumn = cell.c;
            present.thePlantRow = cell.r;
            UnitVisualEffectBridge.GetOrAdd(spawned.gameObject).SetSortingLayerAndOrder("up", 0);
            restPresent--;
        }
    }

    internal bool Swipe(M16SwipeDirection swipe)
    {
        if (!isActiveAndEnabled || !CanPlay || change) return false;
        var next = swipe switch
        {
            M16SwipeDirection.Up => Direction.Up,
            M16SwipeDirection.Down => Direction.Down,
            M16SwipeDirection.Left => Direction.Left,
            _ => Direction.Right
        };
        var opposite = direction switch
        {
            Direction.Up => Direction.Down,
            Direction.Down => Direction.Up,
            Direction.Left => Direction.Right,
            _ => Direction.Left
        };
        if (next == opposite) return false;
        direction = next;
        change = true;
        return true;
    }
    private bool touchTracking;
    private int touchPointer;
    private Vector2 touchOrigin;

    private bool CanPlay => board != null && board == Board.Instance && !board.over && !board.droppedAwardOrOver
        && !isGameOver && M16WorldPointer.CanPlay && !TouchSkillRouter.ModalOpen;

    private void TriggerGameOver()
    {
        if (isGameOver) return;
        isGameOver = true;
        GameAPP.PlaySound(40);
        UIMgr.EnterLoseMenu("贪吃蛇撞到了自己");
    }

    private void Update()
    {
        HandleSnakeInput();
        MoveUpdate();
        SummonUpdate();
    }

    private void HandleSnakeInput()
    {
        if (!CanPlay)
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
    private void UpdateLines()
    {
        for (int i = lines.Count; i + 1 < body.Count; i++)
            lines.Add(new SnakeLine(body[i], body[i + 1], lineTemplate));
        foreach (var link in lines) link.UpdateLine();
    }

    private void CancelTouch() => touchTracking = false;
    private void OnEnable() => UIModalInput.WorldInputBlocked += CancelTouch;
    private void OnDisable()
    {
        UIModalInput.WorldInputBlocked -= CancelTouch;
        CancelTouch();
    }
    private void OnApplicationFocus(bool focused) { if (!focused) CancelTouch(); }
    private void OnApplicationPause(bool paused) { if (paused) CancelTouch(); }

    private void OnDestroy()
    {
        foreach (var link in lines)
        {
            if (link.line != null) Destroy(link.line.gameObject);
        }
    }
}
