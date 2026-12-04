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

public class MinesweeperManager : MonoBehaviour
{
    public static readonly PlantType[] NumberPlantTypes;

    static MinesweeperManager()
    {
        NumberPlantTypes = new[]
        {
            (PlantType)0, (PlantType)1, (PlantType)2, (PlantType)3,
            (PlantType)4, (PlantType)5, (PlantType)6, (PlantType)7
        };
    }
    [Header("扫雷配置")]
    [Range(0, 0.5f)]
    [Tooltip("雷密度（0-1之间，例如0.15表示15%的格子是雷）")]
    public float mineDensity = 0.15f;
    [Tooltip("是否启用无猜模式（保证游戏可完全通过逻辑推理解开，无需猜测）")]
    public bool enableNoGuessMode = true;
    [Range(10, 200)]
    [Tooltip("无猜模式最大尝试次数（地图越大建议越小，12x24建议30-50次）")]
    public int noGuessMaxAttempts = 500;
    [Tooltip("是否在游戏开始时自动生成")]
    public bool autoGenerateOnStart = true;
    [Header("地雷配置")]
    [Tooltip("地雷僵尸类型")]
    public ZombieType mineZombieType = ZombieType.ProjectileZombie;
    public bool[,] mineGrid;
    private Board board;
    private ScaryPot[,] potsGrid;
    private int totalMines;
    private int revealedSafeCells;
    private int totalSafeCells;
    private bool finished;
    private bool hasGenerated;
    private int displayedMines = -1;
    private int displayedFlags = -1;
    private InGameUI displayedHud;
    private int firstClickRow;
    private int firstClickCol;

    public static MinesweeperManager Instance { get; private set; }

    public MinesweeperManager()
    {
    }
    private void Awake()
    {
        Instance = this;
        board = GetComponentInParent<Board>();
        if (board == null) board = Board.Instance;
    }
    private void CheckWinCondition()
    {
        if (!finished && revealedSafeCells == totalSafeCells)
            OnGameOver(true);
    }
    internal void TapCell(MinesweeperCell cell) => Click(cell);

    private void Click(object obj)
    {
        if (!finished && obj is MinesweeperCell cell && GetCell(cell.Row, cell.Col) == cell)
        {
            if (!cell.IsRevealed) cell.ManualReveal();
            else TryChordReveal(cell.Col, cell.Row, cell.SurroundingMines);
        }
    }
    private void CreatePot(int row, int col, bool isMine, int surroundingMines)
    {
        var pot = GridItem.Spawn(col, row, (int)GridItemType.ScaryPot) as ScaryPot;
        if (pot == null && board != null)
        {
            var go = new GameObject($"ScaryPot_{row}_{col}", typeof(ScaryPot));
            go.transform.SetParent(board.transform, false);
            go.transform.position = new Vector3(Lawnf.GetBoxXFromColumn(col), Lawnf.GetBoxYFromRow(row), 0f);
            pot = go.GetComponent<ScaryPot>();
            pot.board = board;
            pot.theItemColumn = col;
            pot.theItemRow = row;
        }
        if (pot == null) return;
        pot.thePlantType = -1;
        pot.theZombieType = -1;
        potsGrid[row, col] = pot;
        if (!pot.TryGetComponent<MinesweeperCell>(out var cell))
            cell = pot.gameObject.AddComponent<MinesweeperCell>();
        cell.Initialize(row, col, isMine, surroundingMines);
    }
    private void CreatePotWithoutData(int row, int col)
    {
        if (potsGrid == null || row < 0 || col < 0 || row >= potsGrid.GetLength(0) || col >= potsGrid.GetLength(1))
        {
            Debug.LogError($"[MinesweeperManager] Invalid pot slot ({row}, {col})");
            return;
        }
        CreatePot(row, col, false, 0);
        if (potsGrid[row, col] != null) potsGrid[row, col].gameObject.SetActive(true);
    }
    private bool[,] GenerateMineGrid(int rows, int cols, int safeRow, int safeCol)
    {
        var grid = new bool[rows, cols];
        var candidates = new List<Vector2Int>();
        for (int row = 0; row < rows; row++)
            for (int col = 0; col < cols; col++)
                if (!IsInSafeZone(row, col, safeRow, safeCol))
                    candidates.Add(new Vector2Int(col, row));

        int mineCount = Mathf.Min(Mathf.RoundToInt(rows * cols * mineDensity), candidates.Count);
        for (int i = 0; i < candidates.Count; i++)
        {
            int j = UnityEngine.Random.Range(i, candidates.Count);
            var cell = candidates[j];
            candidates[j] = candidates[i];
            candidates[i] = cell;
            if (i < mineCount) grid[cell.y, cell.x] = true;
        }
        return grid;
    }

    private void GenerateMinesOnFirstClick(int firstRow, int firstCol)
    {
        if (hasGenerated || finished || GetPot(firstRow, firstCol) == null) return;
        firstClickRow = firstRow;
        firstClickCol = firstCol;
        int rows = potsGrid.GetLength(0);
        int cols = potsGrid.GetLength(1);
        int attempts = enableNoGuessMode ? Mathf.Max(1, noGuessMaxAttempts) : 1;
        for (int i = 0; i < attempts; i++)
        {
            mineGrid = GenerateMineGrid(rows, cols, firstRow, firstCol);
            if (!enableNoGuessMode || MinesweeperSolver.IsSolvable(mineGrid, firstRow, firstCol))
                break;
        }

        totalMines = 0;
        for (int row = 0; row < rows; row++)
            for (int col = 0; col < cols; col++)
            {
                bool isMine = mineGrid[row, col];
                if (isMine) totalMines++;
                int count = isMine ? 0 : MinesweeperHelper.CountSurroundingMines(mineGrid, row, col);
                UpdatePotData(row, col, isMine, count);
            }
        totalSafeCells = rows * cols - totalMines;
        hasGenerated = true;
    }
    public void GenerateMinesweeper()
    {
        if (board == null) board = Board.Instance;
        if (board == null || Board.Instance != board) return;
        if (potsGrid != null)
            foreach (var pot in potsGrid)
                if (pot != null)
                {
                    pot.gameObject.SetActive(false);
                    Destroy(pot.gameObject);
                }
        int rows = board.SceneLayout?.Rows ?? board.roadNum;
        int cols = board.columnNum;
        potsGrid = new ScaryPot[rows, cols];
        mineGrid = new bool[rows, cols];
        mineDensity = 0.15f * (1f + Mathf.Clamp01(GameAPP.difficulty / 5f));
        hasGenerated = false;
        finished = false;
        firstClickRow = firstClickCol = -1;
        totalMines = totalSafeCells = revealedSafeCells = 0;
        displayedMines = displayedFlags = -1;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                CreatePotWithoutData(r, c);
    }
    public MinesweeperCell GetCell(int row, int col)
    {
        var pot = GetPot(row, col);
        return pot != null ? pot.GetComponent<MinesweeperCell>() : null;
    }
    private int GetNumberFromPlantType(PlantType plantType)
    {
        for (int i = 0; i < NumberPlantTypes.Length; i++)
            if (NumberPlantTypes[i] == plantType) return i + 1;
        return 0;
    }
    public static PlantType GetPlantTypeForNumber(int number)
    {
        if (number >= 1 && number <= NumberPlantTypes.Length)
            return NumberPlantTypes[number - 1];
        return (PlantType)(-1);
    }
    public ScaryPot GetPot(int row, int col)
    {
        if (potsGrid == null || row < 0 || col < 0 || row >= potsGrid.GetLength(0) || col >= potsGrid.GetLength(1)) return null;
        return potsGrid[row, col];
    }
    private bool IsInSafeZone(int row, int col, int safeRow, int safeCol)
    {
        return Mathf.Abs(row - safeRow) <= 1 && Mathf.Abs(col - safeCol) <= 1;
    }
    public void OnCellRevealed(int row, int col, bool isMine)
    {
        if (finished || board == null || board != Board.Instance || board.over || board.droppedAwardOrOver) return;
        if (!hasGenerated) GenerateMinesOnFirstClick(row, col);
        if (!hasGenerated) return;
        if (isMine)
        {
            RevealAllMines();
            OnGameOver(false);
            return;
        }
        revealedSafeCells++;
        CheckWinCondition();
    }

    internal void PrepareFirstReveal(int row, int col) => GenerateMinesOnFirstClick(row, col);

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
    private void OnGameOver(bool isWin)
    {
        var activeBoard = board != null ? board : Board.Instance;
        if (finished || activeBoard == null || activeBoard != Board.Instance || activeBoard.over || activeBoard.droppedAwardOrOver)
            return;
        finished = true;
        GameAPP.PlaySound(isWin ? 14 : 40);
        if (isWin)
            BoardVictory.Win(activeBoard);
        else
        {
            activeBoard.droppedAwardOrOver = true;
            UIMgr.EnterLoseMenu("你踩到了地雷！");
        }
    }
    private void RevealAllMines()
    {
        if (potsGrid == null) return;
        int rows = potsGrid.GetLength(0), cols = potsGrid.GetLength(1);
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                var cell = GetCell(r, c);
                if (cell != null && cell.IsMine && !cell.IsRevealed) cell.ForceRevealMine();
            }
    }
    private void Start()
    {
        if (autoGenerateOnStart && potsGrid == null) GenerateMinesweeper();
    }
    private void TryChordReveal(int centerCol, int centerRow, int expectedMines)
    {
        if (potsGrid == null || expectedMines <= 0) return;
        var pending = new List<MinesweeperCell>();
        int flagged = 0;
        foreach (var neighbor in MinesweeperHelper.GetSurroundingPositions(centerRow, centerCol))
        {
            var cell = GetCell(neighbor.x, neighbor.y);
            if (cell == null || cell.IsRevealed) continue;
            if (IsFlagged(cell)) flagged++;
            else pending.Add(cell);
        }
        if (flagged != expectedMines) return;
        foreach (var cell in pending)
        {
            if (finished) break;
            cell.ManualReveal();
        }
    }
    internal bool IsFlagged(MinesweeperCell cell)
    {
        if (cell.IsFlagged) return true;
        foreach (var plant in Lawnf.Get1x1Plants(cell.Col, cell.Row))
            if (plant != null && plant.thePlantType == (int)PlantType.IceBean) return true;
        return false;
    }

    private void Update()
    {
        var hud = InGameUI.Instance;
        if (board == null || board != Board.Instance || GameAPP.theGameStatus != 0 || potsGrid == null || hud == null) return;
        int flagged = 0;
        foreach (var pot in potsGrid)
            if (pot != null && pot.TryGetComponent<MinesweeperCell>(out var cell) && !cell.IsRevealed && cell.IsFlagged)
                flagged++;
        foreach (var plant in Lawnf.GetPlants(PlantType.IceBean, board))
        {
            var cell = GetCell(plant.thePlantRow, plant.thePlantColumn);
            if (cell != null && !cell.IsRevealed && !cell.IsFlagged) flagged++;
        }
        if (hud == displayedHud && totalMines == displayedMines && flagged == displayedFlags) return;
        displayedHud = hud;
        displayedMines = totalMines;
        displayedFlags = flagged;
        string label = $"总雷数：{totalMines}，当前已标记：{flagged}";
        hud.SetLevelName(label);
        if (InGameUIMgr.Instance != null) InGameUIMgr.Instance.SetIntroLevelName(label);
    }

    private void UpdatePotData(int row, int col, bool isMine, int surroundingMines)
    {
        var pot = GetPot(row, col);
        if (pot != null)
        {
            pot.theZombieType = isMine ? (int)mineZombieType : -1;
            pot.thePlantType = !isMine && surroundingMines > 0 ? (int)GetPlantTypeForNumber(surroundingMines) : -1;
        }
        GetCell(row, col)?.SetMineData(isMine, surroundingMines);
    }
}
