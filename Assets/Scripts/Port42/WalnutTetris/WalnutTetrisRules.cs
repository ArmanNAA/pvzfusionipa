using System;
using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

namespace WalnutTetris
{
    public sealed class WalnutTetrisRules
    {
        public const int columns = WalnutTetrisConfig.columns;
        public const int rows = WalnutTetrisConfig.rows;
        public const float freezeDuration = WalnutTetrisConfig.freezeDuration;

        private static readonly Vector2Int[][][] rotations = CreateRotations();
        private readonly WalnutTetrisNut[,] cells = new WalnutTetrisNut[columns, WalnutTetrisConfig.totalRows];
        private readonly Queue<int> bag = new Queue<int>();
        private readonly List<WalnutTetrisNut> activeNuts = new List<WalnutTetrisNut>();
        private PlantType[] nextPlants;
        private int nextNutId = 1;

        public int PieceType { get; private set; }
        public int Rotation { get; private set; }
        public Vector2Int Position { get; private set; }
        public int Score { get; private set; }
        public int Lines { get; private set; }
        public int PieceVersion { get; private set; }
        public bool GameOver { get; private set; }
        public bool AwaitingClear { get; private set; }
        public bool Resolving { get; private set; }
        public bool Completed { get; private set; }

        public int PieceCount => rotations.Length;
        public int Level => Lines / WalnutTetrisConfig.linesPerLevel + 1;
        public float FallInterval => Mathf.Max(
            WalnutTetrisConfig.minimumFallInterval,
            WalnutTetrisConfig.initialFallInterval * Mathf.Pow(WalnutTetrisConfig.fallIntervalMultiplier, Level - 1));
        public int NextType => bag.Count > 0 ? bag.Peek() : 0;
        public IReadOnlyList<WalnutTetrisNut> ActiveNuts => activeNuts;
        public int BlockCount => activeNuts.Count;
        public int NextBlockCount => nextPlants != null ? nextPlants.Length : 0;
        public bool HasActive => activeNuts.Count > 0 && !GameOver && !Completed;
        public bool Grounded => HasActive && !CanPlace(PieceType, Rotation, Position + Vector2Int.down);

        public WalnutTetrisRules()
        {
            RefillBag();
            nextPlants = CreatePlantTypes(WalnutTetrisConfig.Shapes[NextType].Cells.Length);
        }

        private static Vector2Int[][][] CreateRotations()
        {
            var table = new Vector2Int[WalnutTetrisConfig.Shapes.Length][][];
            for (int p = 0; p < WalnutTetrisConfig.Shapes.Length; p++)
            {
                WalnutTetrisConfig.Shape shape = WalnutTetrisConfig.Shapes[p];
                table[p] = new Vector2Int[4][];
                for (int r = 0; r < 4; r++)
                {
                    var list = new Vector2Int[shape.Cells.Length];
                    for (int i = 0; i < shape.Cells.Length; i++)
                    {
                        Vector2 c = shape.Cells[i];
                        if (shape.Rotates)
                        {
                            for (int step = 0; step < r; step++)
                            {
                                float rx = shape.RotationCenter + (c.y - shape.RotationCenter);
                                float ry = shape.RotationCenter - (c.x - shape.RotationCenter);
                                c = new Vector2(rx, ry);
                            }
                        }
                        list[i] = new Vector2Int(Mathf.RoundToInt(c.x), Mathf.RoundToInt(c.y));
                    }
                    table[p][r] = list;
                }
            }
            return table;
        }

        public Vector2Int GetOffset(int type, int rotation, int index)
        {
            return rotations[Mathf.Clamp(type, 0, rotations.Length - 1)][rotation & 3][index];
        }

        public Vector2Int GetActiveCell(int index)
        {
            return index >= 0 && index < activeNuts.Count ? activeNuts[index].Cell : Vector2Int.zero;
        }

        public int GetCell(int column, int row)
        {
            if (column < 0 || column >= columns || row < 0 || row >= WalnutTetrisConfig.totalRows)
                return -1;
            WalnutTetrisNut nut = cells[column, row];
            return nut != null ? nut.Id : 0;
        }

        public WalnutTetrisNut GetNut(int column, int row)
        {
            if (column < 0 || column >= columns || row < 0 || row >= WalnutTetrisConfig.totalRows)
                return null;
            return cells[column, row];
        }

        public PlantType GetNextPlantType(int index)
        {
            if (nextPlants == null || index < 0 || index >= nextPlants.Length)
                return PlantType.WallNut;
            return nextPlants[index];
        }

        public IEnumerable<WalnutTetrisNut> GetSettledNuts()
        {
            for (int x = 0; x < columns; x++)
            {
                for (int y = 0; y < WalnutTetrisConfig.totalRows; y++)
                {
                    if (cells[x, y] != null)
                        yield return cells[x, y];
                }
            }
        }

        private static PlantType[] CreatePlantTypes(int count)
        {
            float total = 0f;
            for (int i = 0; i < WalnutTetrisConfig.NutChances.Length; i++)
                total += WalnutTetrisConfig.NutChances[i].Weight;

            var result = new PlantType[count];
            for (int k = 0; k < count; k++)
            {
                float r = UnityEngine.Random.value * total;
                PlantType chosen = PlantType.WallNut;
                for (int i = 0; i < WalnutTetrisConfig.NutChances.Length; i++)
                {
                    r -= WalnutTetrisConfig.NutChances[i].Weight;
                    if (r <= 0f)
                    {
                        chosen = WalnutTetrisConfig.NutChances[i].Type;
                        break;
                    }
                }
                result[k] = chosen;
            }
            return result;
        }

        private void UpdateActiveCells()
        {
            for (int i = 0; i < activeNuts.Count; i++)
                activeNuts[i].Cell = Position + GetOffset(PieceType, Rotation, i);
        }

        private void RefillBag()
        {
            if (bag.Count >= WalnutTetrisConfig.Shapes.Length) return;
            var list = new List<int>(WalnutTetrisConfig.Shapes.Length);
            for (int i = 0; i < WalnutTetrisConfig.Shapes.Length; i++) list.Add(i);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                int tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
            for (int i = 0; i < list.Count; i++) bag.Enqueue(list[i]);
        }

        public bool CanPlace(int type, int rotation, Vector2Int position)
        {
            Vector2Int[] offsets = rotations[type][rotation & 3];
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector2Int c = position + offsets[i];
                if (c.x < 0 || c.x >= columns || c.y < 0 || c.y >= WalnutTetrisConfig.totalRows)
                    return false;
                if (cells[c.x, c.y] != null && !cells[c.x, c.y].IsFrozen)
                    return false;
            }
            return true;
        }

        public bool TryMove(Vector2Int offset)
        {
            if (!HasActive || AwaitingClear || Resolving) return false;
            Vector2Int target = Position + offset;
            if (!CanPlace(PieceType, Rotation, target)) return false;
            Position = target;
            UpdateActiveCells();
            return true;
        }

        public bool TryRotate(int direction = 1)
        {
            if (!HasActive || AwaitingClear || Resolving) return false;
            if (!WalnutTetrisConfig.Shapes[PieceType].Rotates) return false;

            int nextRot = (Rotation + direction + 4) & 3;
            Vector2Int[][] kickTable = WalnutTetrisConfig.Shapes[PieceType].Kicks;
            int tableIndex = direction > 0 ? Rotation : nextRot;
            Vector2Int[] kicks = kickTable[tableIndex & 3];
            int sign = direction > 0 ? 1 : -1;

            for (int i = 0; i < kicks.Length; i++)
            {
                Vector2Int candidate = Position + kicks[i] * sign;
                if (CanPlace(PieceType, nextRot, candidate))
                {
                    Position = candidate;
                    Rotation = nextRot;
                    UpdateActiveCells();
                    return true;
                }
            }
            return false;
        }

        public bool SoftDrop()
        {
            if (!TryMove(Vector2Int.down)) return false;
            Score += WalnutTetrisConfig.softDropPoints;
            return true;
        }

        public int GetDropDistance()
        {
            if (!HasActive) return 0;
            int dist = 0;
            Vector2Int projected = Position + Vector2Int.down;
            while (CanPlace(PieceType, Rotation, projected))
            {
                dist++;
                if (FindFullRows(projected, true, true).Count != 0) break;
                projected += Vector2Int.down;
            }
            return dist;
        }

        public WalnutTetrisResolution HardDrop(bool deferNormalClear = false)
        {
            if (!HasActive || Resolving) return new WalnutTetrisResolution();
            if (AwaitingClear) return LockPiece();
            var result = ResolveActiveRows();
            while (!result.HasClears && TryMove(Vector2Int.down))
            {
                Score += WalnutTetrisConfig.hardDropPoints;
                result = ResolveActiveRows();
            }
            if (result.HasClears) return result;
            return LockPiece(deferNormalClear);
        }

        public WalnutTetrisResolution LockPiece(bool deferNormalClear = false)
        {
            var result = new WalnutTetrisResolution();
            if (!HasActive || Resolving || !Grounded) return result;

            for (int i = 0; i < activeNuts.Count; i++)
            {
                if (activeNuts[i].Cell.y >= rows)
                {
                    GameOver = true;
                    return result;
                }
            }
            if (deferNormalClear && !AwaitingClear && FindFullRows(Position, true).Count > 0
                && FindFullRows(Position, true, true).Count == 0 && !OverlapsFrozenNut())
            {
                AwaitingClear = true;
                return result;
            }
            AwaitingClear = false;
            var pending = new Queue<WalnutTetrisNut>();
            for (int i = 0; i < activeNuts.Count; i++)
            {
                WalnutTetrisNut nut = activeNuts[i];
                RemoveNut(cells[nut.Cell.x, nut.Cell.y], result, pending);
                cells[nut.Cell.x, nut.Cell.y] = nut;
            }
            activeNuts.Clear();

            RemoveFullRows(result, pending, false);
            ResolveChain(result, pending);
            bool moved = CollapseColumns(result);
            Resolving = result.HasClears || moved;
            return result;
        }

        public bool SpawnNext()
        {
            if (GameOver || Completed) return false;
            RefillBag();
            PieceType = bag.Dequeue();
            RefillBag();
            Rotation = 0;
            Position = new Vector2Int(3, rows - 2);
            activeNuts.Clear();

            Vector2Int[] offsets = rotations[PieceType][0];
            PlantType[] types = nextPlants != null && nextPlants.Length == offsets.Length
                ? nextPlants
                : CreatePlantTypes(offsets.Length);

            for (int i = 0; i < offsets.Length; i++)
            {
                var nut = new WalnutTetrisNut(nextNutId++, types[i], Position + offsets[i]);
                activeNuts.Add(nut);
            }

            nextPlants = CreatePlantTypes(WalnutTetrisConfig.Shapes[NextType].Cells.Length);
            PieceVersion++;
            AwaitingClear = false;
            Resolving = false;

            if (!CanPlace(PieceType, Rotation, Position))
            {
                if (CanPlace(PieceType, Rotation, Position + Vector2Int.up))
                {
                    Position += Vector2Int.up;
                    UpdateActiveCells();
                    return true;
                }
                GameOver = true;
                return false;
            }
            return true;
        }

        public void Complete() => Completed = true;

        public bool TickFrozen(float dt)
        {
            bool changed = false;
            for (int x = 0; x < columns; x++)
            {
                for (int y = 0; y < WalnutTetrisConfig.totalRows; y++)
                {
                    WalnutTetrisNut nut = cells[x, y];
                    if (nut == null || nut.FrozenTime <= 0f) continue;
                    nut.FrozenTime = Mathf.Max(0f, nut.FrozenTime - dt);
                    if (nut.FrozenTime <= 0f) changed = true;
                }
            }
            return changed;
        }

        public bool OverlapsFrozenNut()
        {
            foreach (var nut in activeNuts)
                if (GetNut(nut.Cell.x, nut.Cell.y)?.IsFrozen == true) return true;
            return false;
        }

        public List<int> FindFullRows(Vector2Int position, bool includeActive, bool frozenOnly = false)
        {
            var full = new List<int>();
            for (int y = 0; y < rows; y++)
            {
                bool rowFull = true;
                bool hasFrozenNut = false;
                for (int x = 0; x < columns; x++)
                {
                    WalnutTetrisNut n = cells[x, y];
                    if (n == null && includeActive)
                    {
                        for (int i = 0; i < activeNuts.Count; i++)
                        {
                            if (position + GetOffset(PieceType, Rotation, i) == new Vector2Int(x, y))
                            {
                                n = activeNuts[i];
                                break;
                            }
                        }
                    }
                    if (n == null)
                    {
                        rowFull = false;
                        break;
                    }
                    hasFrozenNut |= n.IsFrozen;
                }
                if (rowFull && (!frozenOnly || hasFrozenNut)) full.Add(y);
            }
            return full;
        }

        public WalnutTetrisResolution ResolveActiveRows()
        {
            var result = new WalnutTetrisResolution();
            var pending = new Queue<WalnutTetrisNut>();
            if (!HasActive || Resolving || AwaitingClear || !RemoveFullRows(result, pending, true, true))
                return result;

            // A frozen-row clear consumes the whole falling piece. Only matched nuts activate.
            foreach (var nut in activeNuts) result.RemovedIds.Add(nut.Id);
            activeNuts.Clear();
            ResolveChain(result, pending);
            bool moved = CollapseColumns(result);
            Resolving = result.HasClears || moved;
            return result;
        }

        public WalnutTetrisResolution ResolveNextChain()
        {
            var result = new WalnutTetrisResolution { Chain = true };
            if (!Resolving || GameOver || Completed) return result;

            CollapseColumns(result);
            var pending = new Queue<WalnutTetrisNut>();
            if (RemoveFullRows(result, pending, false))
            {
                ResolveChain(result, pending);
                CollapseColumns(result);
            }
            else
            {
                Resolving = false;
            }
            return result;
        }

        private bool RemoveFullRows(WalnutTetrisResolution result, Queue<WalnutTetrisNut> pending, bool includeActive, bool frozenOnly = false)
        {
            List<int> full = FindFullRows(Position, includeActive, frozenOnly);
            if (full.Count == 0) return false;

            for (int i = 0; i < full.Count; i++)
            {
                int row = full[i];
                result.ClearedRows.Add(row);
                for (int x = 0; x < columns; x++)
                {
                    MarkCollapseFloor(x, row, result);
                    WalnutTetrisNut n = cells[x, row];
                    if (n != null) RemoveNut(n, result, pending);
                }
                if (includeActive)
                {
                    for (int k = activeNuts.Count - 1; k >= 0; k--)
                    {
                        if (activeNuts[k].Cell.y == row)
                        {
                            RemoveNut(activeNuts[k], result, pending);
                            activeNuts.RemoveAt(k);
                        }
                    }
                }
            }

            int lines = full.Count;
            int basePts = lines < WalnutTetrisConfig.LineScores.Length
                ? WalnutTetrisConfig.LineScores[lines]
                : WalnutTetrisConfig.LineScores[WalnutTetrisConfig.LineScores.Length - 1]
                  + (lines - (WalnutTetrisConfig.LineScores.Length - 1)) * WalnutTetrisConfig.extraLineScore;
            int gained = basePts * Level;
            AwardLines(result, lines, gained);
            return true;
        }

        private void AwardLines(WalnutTetrisResolution result, int lines, int points)
        {
            Score += points;
            Lines += lines;
            result.ScoreGained += points;
        }

        private void RemoveNut(WalnutTetrisNut nut, WalnutTetrisResolution result, Queue<WalnutTetrisNut> pending)
        {
            if (nut == null) return;
            if (nut.Cell.x >= 0 && nut.Cell.x < columns && nut.Cell.y >= 0 && nut.Cell.y < WalnutTetrisConfig.totalRows)
            {
                if (cells[nut.Cell.x, nut.Cell.y] == nut)
                {
                    cells[nut.Cell.x, nut.Cell.y] = null;
                    MarkCollapseFloor(nut.Cell.x, nut.Cell.y, result);
                }
            }
            if (!result.RemovedIds.Contains(nut.Id))
            {
                result.RemovedIds.Add(nut.Id);
                pending.Enqueue(nut);
            }
        }

        private void ResolveChain(WalnutTetrisResolution result, Queue<WalnutTetrisNut> pending)
        {
            while (pending.Count > 0)
            {
                WalnutTetrisNut n = pending.Dequeue();
                Activate(n, result, pending);
            }
        }

        private void Activate(WalnutTetrisNut nut, WalnutTetrisResolution result, Queue<WalnutTetrisNut> pending)
        {
            if (nut == null) return;
            if (nut.Type == PlantType.FireNut)
            {
                result.Activations.Add(new WalnutTetrisActivation(nut));
                int row = nut.Cell.y;
                if (result.ClearedRows.Contains(row)) return;

                result.ClearedRows.Add(row);
                for (int x = 0; x < columns; x++)
                {
                    MarkCollapseFloor(x, row, result);
                    RemoveNut(cells[x, row], result, pending);
                }
            }
            else if (nut.Type == PlantType.DoomNut)
            {
                result.Activations.Add(new WalnutTetrisActivation(nut));
                RemoveArea(nut.Cell, WalnutTetrisConfig.doomRadius, result, pending);
            }
            else if (nut.Type == PlantType.CherryNut)
            {
                result.Activations.Add(new WalnutTetrisActivation(nut));
                RemoveArea(nut.Cell, WalnutTetrisConfig.cherryRadius, result, pending);
            }
            else if (nut.Type == PlantType.IceNut)
            {
                result.Activations.Add(new WalnutTetrisActivation(nut));
                for (int x = 0; x < columns; x++)
                {
                    for (int y = 0; y < WalnutTetrisConfig.totalRows; y++)
                    {
                        WalnutTetrisNut target = cells[x, y];
                        if (target == null) continue;
                        target.FrozenTime = freezeDuration;
                        if (!result.FrozenNuts.Contains(target))
                            result.FrozenNuts.Add(target);
                    }
                }
            }
        }

        private void RemoveArea(Vector2Int center, int radius, WalnutTetrisResolution result, Queue<WalnutTetrisNut> pending)
        {
            for (int x = center.x - radius; x <= center.x + radius; x++)
            {
                if (x < 0 || x >= columns) continue;
                for (int y = center.y - radius; y <= center.y + radius; y++)
                {
                    if (y < 0 || y >= rows) continue;
                    RemoveNut(cells[x, y], result, pending);
                }
            }
        }

        private void MarkCollapseFloor(int column, int row, WalnutTetrisResolution result)
        {
            while (result.CollapseFloor.Count <= column)
                result.CollapseFloor.Add(int.MaxValue);
            if (row < result.CollapseFloor[column])
                result.CollapseFloor[column] = row;
        }

        private bool CollapseColumns(WalnutTetrisResolution result)
        {
            bool moved = false;
            for (int x = 0; x < columns; x++)
            {
                if (x >= result.CollapseFloor.Count) continue;
                int floor = result.CollapseFloor[x];
                if (floor >= rows) continue;

                int writeY = floor;
                for (int y = floor; y < rows; y++)
                {
                    WalnutTetrisNut nut = cells[x, y];
                    if (nut == null) continue;
                    if (y != writeY)
                    {
                        cells[x, writeY] = nut;
                        cells[x, y] = null;
                        nut.Cell = new Vector2Int(x, writeY);
                        moved = true;
                    }
                    writeY++;
                }
            }
            return moved;
        }

    }
}
