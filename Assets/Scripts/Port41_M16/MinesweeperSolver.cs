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

public static class MinesweeperSolver
{
    public class Constraint
    {
        public List<Vector2Int> variables;
        public int sum;

        public Constraint(List<Vector2Int> vars, int s)
        {
            variables = vars ?? new List<Vector2Int>();
            sum = s;
        }
    }

    public class GameState
    {
        public bool[,] revealed;
        public bool[,] flagged;
        public int[,] revealedNumbers;
        public int rows;
        public int cols;

        public GameState(int r, int c)
        {
            rows = Mathf.Max(0, r);
            cols = Mathf.Max(0, c);
            revealed = new bool[rows, cols];
            flagged = new bool[rows, cols];
            revealedNumbers = new int[rows, cols];
        }

        public GameState(GameState other)
        {
            rows = other != null ? other.rows : 0;
            cols = other != null ? other.cols : 0;
            revealed = new bool[rows, cols];
            flagged = new bool[rows, cols];
            revealedNumbers = new int[rows, cols];
            if (other != null)
            {
                Array.Copy(other.revealed, revealed, other.revealed.Length);
                Array.Copy(other.flagged, flagged, other.flagged.Length);
                Array.Copy(other.revealedNumbers, revealedNumbers, other.revealedNumbers.Length);
            }
        }

        public int GetUnrevealedSafeCount(bool[,] mineGrid)
        {
            if (mineGrid == null) return 0;
            int cnt = 0;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    if (!mineGrid[r, c] && !revealed[r, c]) cnt++;
            return cnt;
        }

        public bool IsAllSafeCellsRevealed(bool[,] mineGrid) => GetUnrevealedSafeCount(mineGrid) == 0;
    }

    private static bool ApplyAdvancedInference(List<Constraint> constraints, GameState state, bool[,] mineGrid)
    {
        return ApplyOverlapInference(constraints, state, mineGrid);
    }
    private static bool ApplyConstraintPropagation(List<Constraint> constraints, GameState state, bool[,] mineGrid)
    {
        bool changed = false;
        foreach (var constraint in constraints)
            changed |= ApplyKnownCells(constraint.variables, constraint.sum, constraint.sum, state, mineGrid);
        return changed;
    }
    private static bool ApplyOverlapInference(List<Constraint> constraints, GameState state, bool[,] mineGrid)
    {
        bool changed = false;
        for (int i = 0; i < constraints.Count; i++)
        {
            var first = constraints[i];
            for (int j = i + 1; j < constraints.Count; j++)
            {
                var second = constraints[j];
                int sharedCount = Intersection(first.variables, second.variables).Count;
                if (sharedCount == 0) continue;

                int firstOnlyCount = first.variables.Count - sharedCount;
                int secondOnlyCount = second.variables.Count - sharedCount;
                // Both clues constrain how many mines their shared cells can contain.
                int minShared = Math.Max(0, Math.Max(first.sum - firstOnlyCount, second.sum - secondOnlyCount));
                int maxShared = Math.Min(sharedCount, Math.Min(first.sum, second.sum));
                if (minShared > maxShared) continue;

                changed |= ApplyKnownCells(Difference(first.variables, second.variables),
                    first.sum - maxShared, first.sum - minShared, state, mineGrid);
                changed |= ApplyKnownCells(Difference(second.variables, first.variables),
                    second.sum - maxShared, second.sum - minShared, state, mineGrid);
            }
        }
        return changed;
    }

    private static bool ApplyKnownCells(List<Vector2Int> cells, int minMines, int maxMines,
        GameState state, bool[,] mineGrid)
    {
        bool changed = false;
        if (maxMines == 0)
        {
            foreach (var cell in cells)
                changed |= OpenCell(cell.x, cell.y, state, mineGrid);
        }
        else if (minMines == cells.Count)
        {
            foreach (var cell in cells)
            {
                if (state.flagged[cell.x, cell.y]) continue;
                state.flagged[cell.x, cell.y] = true;
                changed = true;
            }
        }
        return changed;
    }
    private static bool ApplyTrueProbabilityInference(List<Constraint> constraints, GameState state, bool[,] mineGrid)
    {
        if (constraints == null || state == null || mineGrid == null) return false;
        foreach (var c in constraints)
        {
            if (c?.variables == null || c.variables.Count == 0) continue;
            if (c.sum == 0)
            {
                bool changed = false;
                foreach (var v in c.variables)
                    if (!state.revealed[v.x, v.y] && !state.flagged[v.x, v.y] && OpenCell(v.x, v.y, state, mineGrid))
                        changed = true;
                if (changed) return true;
            }
            else if (c.sum == c.variables.Count)
            {
                bool changed = false;
                foreach (var v in c.variables)
                    if (!state.flagged[v.x, v.y]) { state.flagged[v.x, v.y] = true; changed = true; }
                if (changed) return true;
            }
        }
        return false;
    }
    private static List<Constraint> BuildConstraintsFromRevealed(GameState state)
    {
        var list = new List<Constraint>();
        for (int r = 0; r < state.rows; r++)
        {
            for (int c = 0; c < state.cols; c++)
            {
                if (!state.revealed[r, c] || state.revealedNumbers[r, c] <= 0) continue;
                var vars = new List<Vector2Int>();
                int flagged = 0;
                for (int dr = -1; dr <= 1; dr++)
                {
                    for (int dc = -1; dc <= 1; dc++)
                    {
                        if (dr == 0 && dc == 0) continue;
                        int nr = r + dr, nc = c + dc;
                        if (nr < 0 || nc < 0 || nr >= state.rows || nc >= state.cols) continue;
                        if (state.flagged[nr, nc]) flagged++;
                        else if (!state.revealed[nr, nc]) vars.Add(new Vector2Int(nr, nc));
                    }
                }
                if (vars.Count > 0)
                    list.Add(new Constraint(vars, Mathf.Max(0, state.revealedNumbers[r, c] - flagged)));
            }
        }
        return list;
    }
    private static void CascadeOpenZeroCells(int startRow, int startCol, GameState state, bool[,] mineGrid)
    {
        var q = new Queue<Vector2Int>();
        q.Enqueue(new Vector2Int(startRow, startCol));
        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            for (int dr = -1; dr <= 1; dr++)
            {
                for (int dc = -1; dc <= 1; dc++)
                {
                    int nr = cur.x + dr, nc = cur.y + dc;
                    if (nr < 0 || nc < 0 || nr >= state.rows || nc >= state.cols) continue;
                    if (state.revealed[nr, nc] || state.flagged[nr, nc] || mineGrid[nr, nc]) continue;
                    state.revealed[nr, nc] = true;
                    int cnt = CountSurroundingMines(mineGrid, nr, nc);
                    state.revealedNumbers[nr, nc] = cnt;
                    if (cnt == 0) q.Enqueue(new Vector2Int(nr, nc));
                }
            }
        }
    }
    private static int CountSurroundingMines(bool[,] mineGrid, int row, int col)
    {
        if (mineGrid == null) return 0;
        int rows = mineGrid.GetLength(0), cols = mineGrid.GetLength(1);
        int cnt = 0;
        for (int dr = -1; dr <= 1; dr++)
            for (int dc = -1; dc <= 1; dc++)
                if ((dr != 0 || dc != 0) && row + dr >= 0 && row + dr < rows && col + dc >= 0 && col + dc < cols && mineGrid[row + dr, col + dc])
                    cnt++;
        return cnt;
    }
    private static List<Vector2Int> Difference(List<Vector2Int> list1, List<Vector2Int> list2)
    {
        var set2 = new HashSet<Vector2Int>(list2);
        var outList = new List<Vector2Int>();
        foreach (var v in list1) if (!set2.Contains(v)) outList.Add(v);
        return outList;
    }
    private static List<Vector2Int> Intersection(List<Vector2Int> list1, List<Vector2Int> list2)
    {
        var set2 = new HashSet<Vector2Int>(list2);
        var outList = new List<Vector2Int>();
        foreach (var v in list1) if (set2.Contains(v)) outList.Add(v);
        return outList;
    }
    public static bool IsSolvable(bool[,] mineGrid, int firstRow, int firstCol)
    {
        if (mineGrid == null) return false;
        int rows = mineGrid.GetLength(0), cols = mineGrid.GetLength(1);
        if (firstRow < 0 || firstCol < 0 || firstRow >= rows || firstCol >= cols || mineGrid[firstRow, firstCol])
            return false;
        var state = new GameState(rows, cols);
        OpenCell(firstRow, firstCol, state, mineGrid);
        int guard = rows * cols * 4;
        while (!state.IsAllSafeCellsRevealed(mineGrid) && guard-- > 0)
        {
            var constraints = BuildConstraintsFromRevealed(state);
            if (!ApplyConstraintPropagation(constraints, state, mineGrid)
                && !ApplyOverlapInference(constraints, state, mineGrid))
                break;
        }
        return state.IsAllSafeCellsRevealed(mineGrid);
    }
    private static bool OpenCell(int row, int col, GameState state, bool[,] mineGrid)
    {
        if (row < 0 || col < 0 || row >= state.rows || col >= state.cols) return false;
        if (state.revealed[row, col] || state.flagged[row, col] || mineGrid[row, col]) return false;
        state.revealed[row, col] = true;
        int cnt = CountSurroundingMines(mineGrid, row, col);
        state.revealedNumbers[row, col] = cnt;
        if (cnt == 0) CascadeOpenZeroCells(row, col, state, mineGrid);
        return true;
    }
}
