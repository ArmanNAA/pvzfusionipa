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

public class ChessManager : MonoBehaviour
{
    public struct ZombieWithRow
    {
    public ZombieType zombieType;
    public int row;
    
    }

    public static ChessManager Instance;
    public Board board;
    public bool playerRound;
    public Chess 将;
    public int restMoveTimes;
    private List<ZombieWithRow> pendingWave;
    private int? pressedPointer;
    private Vector2 pressPosition;
    private TextMeshPro textMesh;
    private readonly List<GameObject> zombiePreviews = new List<GameObject>();

    public ChessManager()
    {
    }
    private void Awake()
    {
        Instance = this;
        if (board == null) board = GetComponent<Board>();
        UIModalInput.WorldInputBlocked += CancelPress;
    }
    private void ClearPreviews()
    {
        for (int i = 0; i < zombiePreviews.Count; i++)
            if (zombiePreviews[i] != null) Destroy(zombiePreviews[i]);
        zombiePreviews.Clear();
    }
    private List<ZombieType> GetZombies(int wave)
    {
        var list = new List<ZombieType>();
        for (int slot = 0; slot < InitZombieList.zombieList.GetLength(0); slot++)
        {
            int id = InitZombieList.zombieList[slot, wave];
            if (id >= 0 && GameAPP.zombiePrefab[id] != null)
                list.Add((ZombieType)id);
        }
        return list;
    }
    private void InitTextMesh()
    {
        var go = new GameObject("Chess turn");
        go.transform.SetParent(transform, false);
        Vector2 anchor = board.SceneLayout.CellToWorld(4, 0);
        go.transform.position = anchor + Vector2.up * board.SceneLayout.RowHeight;
        textMesh = go.AddComponent<TextMeshPro>();
        textMesh.alignment = TextAlignmentOptions.Center;
        textMesh.fontSize = 3f;
        go.GetComponent<Renderer>().sortingLayerName = "up1";
        UpdateText();
    }
    private bool IsInPalace(int column, int row)
    {
        int center = (board?.roadNum ?? 5) / 2;
        return column >= 0 && column <= 2 && Mathf.Abs(row - center) <= 1;
    }
    private bool IsPositionOccupied(int theColumn, int theRow)
    {
        foreach (var p in Lawnf.Get1x1Plants(theColumn, theRow))
            if (p != null) return true;
        return false;
    }
    private bool IsStraightPathClear(int fromCol, int fromRow, int toCol, int toRow)
    {
        if (fromCol != toCol && fromRow != toRow) return false;
        if (fromCol == toCol && fromRow == toRow) return false;
        int dc = Math.Sign(toCol - fromCol), dr = Math.Sign(toRow - fromRow);
        int c = fromCol + dc, r = fromRow + dr;
        while (c != toCol || r != toRow)
        {
            if (IsPositionOccupied(c, r)) return false;
            c += dc; r += dr;
        }
        return true;
    }
    public void MoveNext()
    {
        if (!CanContinue(board) || !playerRound || restMoveTimes <= 0 || !M16WorldPointer.CanPlay)
            return;
        restMoveTimes--;
        if (restMoveTimes == 0)
        {
            selectedChess = null;
            playerRound = false;
            ClearPreviews();
            StartCoroutine(StartSummonZombie());
        }
        UpdateText();
    }
    private bool OverRiver(int theColumn)
    {
        return theColumn >= 5;
    }
    private Chess selectedChess;

    private void ResetBoard()
    {
        ClearPreviews();
        selectedChess = null;
        playerRound = true;
        restMoveTimes = 1;
        if (board == null) board = Board.Instance;
        if (board != null && board.createPlant != null && board.GetComponentInChildren<Chess>() == null)
        {
            int rows = Mathf.Max(1, board.roadNum);
            (ChessType type, PlantType plant, int col, int row)[] opening =
            {
                ((ChessType)0, (PlantType)3, 3, 0),
                ((ChessType)0, (PlantType)3, 3, 2),
                ((ChessType)0, (PlantType)3, 3, 4),
                ((ChessType)0, (PlantType)3, 3, 6),
                ((ChessType)0, (PlantType)3, 3, 8),
                ((ChessType)3, (PlantType)26, 2, 1),
                ((ChessType)3, (PlantType)26, 2, 7),
                ((ChessType)1, (PlantType)0, 0, 0),
                ((ChessType)2, (PlantType)23, 0, 1),
                ((ChessType)4, (PlantType)14, 0, 2),
                ((ChessType)5, (PlantType)5, 0, 3),
                ((ChessType)6, (PlantType)1, 0, 4),
                ((ChessType)5, (PlantType)5, 0, 5),
                ((ChessType)4, (PlantType)14, 0, 6),
                ((ChessType)2, (PlantType)23, 0, 7),
                ((ChessType)1, (PlantType)0, 0, 8),
            };
            foreach (var piece in opening)
            {
                if (piece.row < rows)
                    SetChess(piece.type, piece.plant, piece.col, piece.row);
            }
        }
        PrepareNextWave();
        UpdateText();
    }
    public bool Rule_兵(Chess chess, int theColumn, int theRow)
    {
        if (chess == null) return false;
        int dc = theColumn - chess.Column, dr = Mathf.Abs(theRow - chess.Row);
        if (dc == 1 && dr == 0) return true;
        return OverRiver(chess.Column) && dc == 0 && dr == 1;
    }
    public bool Rule_车(Chess chess, int theColumn, int theRow)
    {
        if (chess == null) return false;
        int c = chess.Column, r = chess.Row;
        if (c != theColumn && r != theRow) return false;
        return IsStraightPathClear(c, r, theColumn, theRow);
    }
    public bool Rule_将(Chess chess, int theColumn, int theRow)
    {
        if (chess == null || !IsInPalace(theColumn, theRow)) return false;
        return Mathf.Abs(chess.Column - theColumn) + Mathf.Abs(chess.Row - theRow) == 1;
    }
    public bool Rule_马(Chess chess, int theColumn, int theRow)
    {
        if (chess == null) return false;
        int dc = theColumn - chess.Column, dr = theRow - chess.Row;
        int ac = Mathf.Abs(dc), ar = Mathf.Abs(dr);
        if (!((ac == 2 && ar == 1) || (ac == 1 && ar == 2))) return false;
        int legC = ac == 2 ? chess.Column + Math.Sign(dc) : chess.Column;
        int legR = ar == 2 ? chess.Row + Math.Sign(dr) : chess.Row;
        return !IsPositionOccupied(legC, legR);
    }
    public bool Rule_炮(Chess chess, int theColumn, int theRow) =>
        chess != null && IsStraightPathClear(chess.Column, chess.Row, theColumn, theRow);
    public bool Rule_士(Chess chess, int theColumn, int theRow)
    {
        if (chess == null || !IsInPalace(theColumn, theRow)) return false;
        return Mathf.Abs(chess.Column - theColumn) == 1 && Mathf.Abs(chess.Row - theRow) == 1;
    }
    public bool Rule_象(Chess chess, int theColumn, int theRow)
    {
        if (chess == null || OverRiver(theColumn)) return false;
        int dc = theColumn - chess.Column, dr = theRow - chess.Row;
        if (Mathf.Abs(dc) != 2 || Mathf.Abs(dr) != 2) return false;
        return !IsPositionOccupied(chess.Column + dc / 2, chess.Row + dr / 2);
    }
    private void SetChess(ChessType chessType, PlantType thePlantType, int theColumn, int theRow)
    {
        if (board == null || board.createPlant == null) return;
        var go = board.createPlant.SetPlant(theColumn, theRow, (int)thePlantType, isFreeSet: true);
        if (go != null)
        {
            if (!go.TryGetComponent<Chess>(out var c))
                c = go.AddComponent<Chess>();
            c.chessManager = this;
            c.plant = go.GetComponent<Plant>();
            c.chessType = chessType;
            if (chessType == ChessType.将) 将 = c;
        }
    }
    private void SetZombiePreview(int row, Dictionary<ZombieType, int> zombieWithCount)
    {
        if (zombieWithCount == null) return;
        var go = new GameObject($"ChessPreview_{row}");
        go.transform.SetParent(transform, false);
        int previewColumn = Mathf.Min(9, board.columnNum - 1);
        go.transform.position = board.SceneLayout.CellToWorld(previewColumn, row);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = string.Join("   ", zombieWithCount.Select(entry => $"{Lawnf.GetName(entry.Key)} ×{entry.Value}"));
        tmp.fontSize = 2.5f;
        tmp.alignment = TextAlignmentOptions.Center;
        go.GetComponent<Renderer>().sortingLayerName = "up1";
        zombiePreviews.Add(go);
    }
    private List<ZombieWithRow> SetZombieRow(List<ZombieType> zombieTypes)
    {
        var list = new List<ZombieWithRow>();
        if (zombieTypes == null) return list;
        int rows = board != null && board.roadNum > 0 ? board.roadNum : 5;
        for (int i = 0; i < zombieTypes.Count; i++)
            list.Add(new ZombieWithRow { zombieType = zombieTypes[i], row = UnityEngine.Random.Range(0, rows) });
        return list;
    }
    private void PrepareNextWave()
    {
        pendingWave = SetZombieRow(GetZombies(board.theWave + 1));
        ShowZombiePreviews();
    }
    private void ShowZombiePreviews()
    {
        ClearPreviews();
        if (pendingWave == null) return;
        var grouped = new Dictionary<int, Dictionary<ZombieType, int>>();
        foreach (var item in pendingWave)
        {
            if (!grouped.TryGetValue(item.row, out var map))
                grouped[item.row] = map = new Dictionary<ZombieType, int>();
            map[item.zombieType] = map.TryGetValue(item.zombieType, out int c) ? c + 1 : 1;
        }
        foreach (var kv in grouped) SetZombiePreview(kv.Key, kv.Value);
    }
    private void Start()
    {
        if (board == null) board = Board.Instance;
        if (board == null || board.SceneLayout == null) return;
        InitZombieList.InitZombie((int)LevelType.Challenge, (int)ChallengeLevel.Chess);
        board.theMaxWave = InitZombieList.theMaxWave;
        InitTextMesh();
        ResetBoard();
    }
    private IEnumerator StartSummonZombie()
    {
        var owner = board;
        if (!CanContinue(owner)) yield break;
        var spawner = owner.createZombie;
        if (pendingWave == null || spawner == null) yield break;
        owner.theWave++;
        foreach (var zombie in pendingWave)
            spawner.SetZombie(9, zombie.row, (int)zombie.zombieType, 9.2f, false);

        yield return null;
        while (CanContinue(owner) && (!M16WorldPointer.CanPlay || owner.enermyCount > 0))
            yield return null;
        if (!CanContinue(owner)) yield break;
        if (owner.theWave >= owner.theMaxWave)
        {
            BoardVictory.Win(owner);
            yield break;
        }
        playerRound = true;
        restMoveTimes = 1 + owner.theWave / 5;
        PrepareNextWave();
        UpdateText();
    }
    private bool CanContinue(Board owner) =>
        owner != null && board == owner && Board.Instance == owner && !owner.over && !owner.droppedAwardOrOver;

    private void OnDestroy()
    {
        UIModalInput.WorldInputBlocked -= CancelPress;
        if (Instance == this) Instance = null;
        ClearPreviews();
    }

    private void Update()
    {
        var mouse = Mouse.Instance;
        if (!CanContinue(board) || !M16WorldPointer.CanPlay || !playerRound
            || M16WorldPointer.TouchCount > 1 || (mouse != null && mouse.theItemOnMouse != null))
        {
            CancelPress();
            return;
        }

        if (!pressedPointer.HasValue)
        {
            if (M16WorldPointer.TryGetPressedLawnPointer(out int id, out pressPosition))
                pressedPointer = id;
            return;
        }

        int pointer = pressedPointer.Value;
        float radius = RetinaPointerInput.TapRadius;
        if (!M16WorldPointer.TryRead(pointer, out Vector2 position, out var phase)
            || phase == TouchPhase.Canceled || (position - pressPosition).sqrMagnitude > radius * radius)
        {
            CancelPress();
            return;
        }
        if (phase != TouchPhase.Ended) return;
        CancelPress();
        if (M16WorldPointer.CanBeginOnLawn(pointer, position)) HandleChessTap(position);
    }

    private void CancelPress() => pressedPointer = null;

    private void OnApplicationPause(bool paused)
    {
        if (paused) CancelPress();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) CancelPress();
    }

    private void HandleChessTap(Vector2 screen)
    {
        if (!M16WorldPointer.TryToWorld(Camera.main, screen, 0f, out Vector2 world)
            || !board.SceneLayout.TryWorldToCell(world, out int col, out int row)) return;

        Chess tapped = null;
        foreach (var p in Lawnf.Get1x1Plants(col, row))
        {
            if (p != null && p.TryGetComponent<Chess>(out var chess))
            {
                tapped = chess;
                break;
            }
        }
        if (tapped != null && selectedChess != tapped)
        {
            selectedChess = tapped;
            GameAPP.PlaySound(19);
            return;
        }
        if (selectedChess != null && selectedChess.TryMove(col, row))
            GameAPP.PlaySound(10);
    }
    public void UpdateText()
    {
        if (textMesh != null) textMesh.text = playerRound ? $"我方回合 ({restMoveTimes})" : "敌方回合";
    }
}
