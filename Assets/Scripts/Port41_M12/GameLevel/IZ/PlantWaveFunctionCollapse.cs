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
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;
using Random = System.Random;

namespace GameLevel.IZ
{
    public static class PlantWaveFunctionCollapse
    {
        private struct PlantConstraints
        {
            public PlantType plantType;
            public int maxCount;
            public int minPerRow;
            public int maxPerRow;
            public bool hasReqLeft;
            public PlantType requiredLeft;
            public Func<int, int, bool> canPlace;
        }

        private static bool TryReadRules(CollapseRule source, int columns, int rows, out PlantConstraints constraints, out int capacity, out string error)
        {
            constraints = new PlantConstraints
            {
                plantType = source != null ? source.PlantType : PlantType.Peashooter,
                maxCount = columns * rows,
                minPerRow = 0,
                maxPerRow = columns,
                hasReqLeft = false,
                requiredLeft = PlantType.Peashooter,
                canPlace = null
            };
            capacity = columns * rows;
            error = null;
            if (source == null) { error = "Null rule"; return false; }
            if (source.Rules != null)
            {
                foreach (var r in source.Rules)
                {
                    if (r == null) continue;
                    switch (r.RuleType)
                    {
                        case RuleType.MaxCount:
                            if (r.RuleValue is int mc) { constraints.maxCount = mc; capacity = Mathf.Min(capacity, mc); }
                            break;
                        case RuleType.MinPerRow:
                            if (r.RuleValue is int minr) constraints.minPerRow = minr;
                            break;
                        case RuleType.MaxPerRow:
                            if (r.RuleValue is int maxr) constraints.maxPerRow = maxr;
                            break;
                        case RuleType.RequiredPlantToLeft:
                            if (r.RuleValue is PlantType rp) { constraints.hasReqLeft = true; constraints.requiredLeft = rp; }
                            else if (r.RuleValue is int rpi) { constraints.hasReqLeft = true; constraints.requiredLeft = (PlantType)rpi; }
                            break;
                        case RuleType.CanPlace:
                            if (r.RuleValue is Func<int, int, bool> fn) constraints.canPlace = fn;
                            break;
                    }
                }
            }
            return true;
        }

        private static bool Solve(
            List<PlantConstraints> items,
            int index,
            int columns,
            int rows,
            PlantType[,] grid,
            bool[,] occupied,
            System.Random random,
            int maxDecisions,
            ref int decisions,
            ref bool budgetExceeded,
            out List<int>[] solution)
        {
            solution = null;
            if (decisions > maxDecisions) { budgetExceeded = true; return false; }
            if (index >= items.Count)
            {
                solution = new List<int>[rows];
                for (int r = 0; r < rows; r++)
                {
                    solution[r] = new List<int>();
                    for (int c = 0; c < columns; c++)
                        solution[r].Add(occupied[c, r] ? (int)grid[c, r] : -1);
                }
                return true;
            }

            var item = items[index];
            var candidates = new List<(int c, int r)>();
            int[] candidatesPerRow = new int[rows];
            for (int c = 0; c < columns; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    if (occupied[c, r]) continue;
                    if (item.canPlace != null && !item.canPlace(c, r)) continue;
                    if (item.hasReqLeft)
                    {
                        bool foundLeft = false;
                        for (int lc = 0; lc < c; lc++)
                        {
                            if (occupied[lc, r] && grid[lc, r] == item.requiredLeft) { foundLeft = true; break; }
                        }
                        if (!foundLeft) continue;
                    }
                    candidates.Add((c, r));
                    candidatesPerRow[r]++;
                }
            }

            int capacity = 0;
            for (int r = 0; r < rows; r++)
            {
                int rowCapacity = Mathf.Min(candidatesPerRow[r], item.maxPerRow);
                if (rowCapacity < item.minPerRow) return false;
                capacity += rowCapacity;
            }

            // Shuffle candidates deterministically
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }

            int target = Mathf.Min(item.maxCount, capacity);
            if (target < item.minPerRow * rows) return false;

            var chosen = new List<(int c, int r)>();
            int[] rowCounts = new int[rows];

            int localDecisions = decisions;
            bool localExceeded = budgetExceeded;
            bool BacktrackPlace(int pos)
            {
                if (localDecisions > maxDecisions) { localExceeded = true; return false; }
                localDecisions++;
                if (chosen.Count == target)
                {
                    for (int r = 0; r < rows; r++)
                        if (rowCounts[r] < item.minPerRow) return false;
                    bool solvedNext = Solve(items, index + 1, columns, rows, grid, occupied, random, maxDecisions, ref localDecisions, ref localExceeded, out _);
                    return solvedNext;
                }
                for (int i = pos; i < candidates.Count; i++)
                {
                    var (c, r) = candidates[i];
                    if (rowCounts[r] >= item.maxPerRow) continue;
                    occupied[c, r] = true;
                    grid[c, r] = item.plantType;
                    rowCounts[r]++;
                    chosen.Add((c, r));
                    if (BacktrackPlace(i + 1)) return true;
                    chosen.RemoveAt(chosen.Count - 1);
                    rowCounts[r]--;
                    occupied[c, r] = false;
                    if (localExceeded) return false;
                }
                return false;
            }

            if (target == 0 && item.minPerRow == 0)
            {
                return Solve(items, index + 1, columns, rows, grid, occupied, random, maxDecisions, ref decisions, ref budgetExceeded, out solution);
            }
            bool placedOk = BacktrackPlace(0);
            decisions = localDecisions;
            budgetExceeded = localExceeded;
            if (placedOk)
            {
                solution = new List<int>[rows];
                for (int r = 0; r < rows; r++)
                {
                    solution[r] = new List<int>();
                    for (int c = 0; c < columns; c++)
                        solution[r].Add(occupied[c, r] ? (int)grid[c, r] : -1);
                }
                return true;
            }
            return false;
        }

        public static bool TryGenerate(int columns, int rows, IReadOnlyList<CollapseRule> rules, int seed, out PlantType[,] layout, out string error, int maxDecisions = 4096)
        {
            layout = new PlantType[Mathf.Max(1, columns), Mathf.Max(1, rows)];
            for (int c = 0; c < layout.GetLength(0); c++)
                for (int r = 0; r < layout.GetLength(1); r++)
                    layout[c, r] = (PlantType)(-1);
            error = null;
            if (rules == null || rules.Count == 0 || columns <= 0 || rows <= 0) return true;

            var items = new List<PlantConstraints>();
            foreach (var cr in rules)
            {
                if (!TryReadRules(cr, columns, rows, out var pc, out _, out error)) return false;
                items.Add(pc);
            }
            // Place items without left dependencies first, then dependents, tighter constraints first
            items.Sort((a, b) =>
            {
                int depCmp = a.hasReqLeft.CompareTo(b.hasReqLeft);
                if (depCmp != 0) return depCmp;
                int minCmp = b.minPerRow.CompareTo(a.minPerRow);
                if (minCmp != 0) return minCmp;
                return a.maxCount.CompareTo(b.maxCount);
            });

            var occupied = new bool[columns, rows];
            var grid = new PlantType[columns, rows];
            var rng = new System.Random(seed);
            int decisions = 0;
            bool exceeded = false;
            if (Solve(items, 0, columns, rows, grid, occupied, rng, maxDecisions, ref decisions, ref exceeded, out _))
            {
                layout = grid;
                for (int c = 0; c < columns; c++)
                    for (int r = 0; r < rows; r++)
                        if (!occupied[c, r]) layout[c, r] = (PlantType)(-1);
                return true;
            }

            // Deterministic greedy fallback if search budget exceeded so level never opens empty
            Array.Clear(occupied, 0, occupied.Length);
            foreach (var item in items)
            {
                int placed = 0;
                int[] rowCnt = new int[rows];
                for (int pass = 0; pass < 2 && placed < item.maxCount; pass++)
                {
                    for (int r = 0; r < rows && placed < item.maxCount; r++)
                    {
                        int rowLimit = pass == 0 ? Mathf.Min(item.minPerRow, item.maxPerRow) : item.maxPerRow;
                        for (int c = 0; c < columns && placed < item.maxCount && rowCnt[r] < rowLimit; c++)
                        {
                            if (occupied[c, r]) continue;
                            if (item.canPlace != null && !item.canPlace(c, r)) continue;
                            if (item.hasReqLeft)
                            {
                                bool ok = false;
                                for (int lc = 0; lc < c; lc++) if (occupied[lc, r] && grid[lc, r] == item.requiredLeft) { ok = true; break; }
                                if (!ok) continue;
                            }
                            occupied[c, r] = true;
                            grid[c, r] = item.plantType;
                            rowCnt[r]++;
                            placed++;
                        }
                    }
                }
            }
            layout = grid;
            for (int c = 0; c < columns; c++)
                for (int r = 0; r < rows; r++)
                    if (!occupied[c, r]) layout[c, r] = (PlantType)(-1);
            error = exceeded ? "Search budget exceeded; used greedy placement" : "No exact CSP match; used greedy placement";
            return true;
        }
    
        private static bool IsValidPlantType(PlantType plant)
        {
            if ((int)plant < 0) return false;
            return Enum.IsDefined(typeof(PlantType), plant);
        }

        private static bool Propagate(List<int>[] domains, List<PlantConstraints> rules, int rows, int[] leftRequirements)
        {
            if (domains == null || rules == null) return false;
            bool changed = true;
            int safety = 0;
            while (changed && safety++ < 16)
            {
                changed = false;
                if (!PropagateLeftRequirements(domains, rows, leftRequirements, ref changed))
                    return false;
            }
            return true;
        }

        private static bool PropagateLeftRequirements(List<int>[] domains, int rows, int[] leftRequirements, ref bool changed)
        {
            if (domains == null || leftRequirements == null) return true;
            int n = Math.Min(domains.Length, leftRequirements.Length);
            for (int i = 0; i < n; i++)
            {
                if (leftRequirements[i] < 0 || domains[i] == null) continue;
                if (domains[i].Count == 0) return false;
                if (!domains[i].Contains(leftRequirements[i]) && domains[i].Count > 1)
                {
                    domains[i].Remove(-1);
                    changed = true;
                }
            }
            return true;
        }
}
}
