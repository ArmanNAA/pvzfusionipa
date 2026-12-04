using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

public class GridSystem : IEnumerable<BoardGrid>, IEnumerable
{
    public Board board;
    public List<BoardGrid> viewable = new List<BoardGrid>();
    private BoardGrid[,] grids;

    private static readonly ConditionalWeakTable<Board, GridSystem> s_boardCache = new ConditionalWeakTable<Board, GridSystem>();

    public int ColumnCount => grids != null ? grids.GetLength(0) : 0;
    public int RowCount => grids != null ? grids.GetLength(1) : 0;
    public float ColumnWidth => Mathf.Abs(Lawnf.GetBoxXFromColumn(1) - Lawnf.GetBoxXFromColumn(0));

    public GridSystem()
    {
        grids = new BoardGrid[10, 6];
        InitBoxInfo();
    }

    public GridSystem(Board ownerBoard)
    {
        board = ownerBoard;
        int cols = ownerBoard != null && ownerBoard.boxType != null ? ownerBoard.boxType.GetLength(0) : 10;
        int rows = ownerBoard != null && ownerBoard.boxType != null ? ownerBoard.boxType.GetLength(1) : 6;
        grids = new BoardGrid[cols, rows];
        InitBoxInfo();
        if (ownerBoard != null)
        {
            SyncFromBoard(ownerBoard);
        }
    }

    public static GridSystem GetOrCreate(Board b)
    {
        if (b == null) return null;
        if (!s_boardCache.TryGetValue(b, out GridSystem gs))
        {
            gs = new GridSystem(b);
            s_boardCache.Add(b, gs);
        }
        else
        {
            gs.SyncFromBoard(b);
        }
        return gs;
    }

    public void UpdateGrid(int columnCount, int rowCount)
    {
        int cols = Mathf.Max(1, columnCount);
        int rows = Mathf.Max(1, rowCount);
        if (grids != null && grids.GetLength(0) == cols && grids.GetLength(1) == rows)
            return;
        ResizeGrid(cols, rows);
        SyncFromBoard(board);
    }

    private void ResizeGrid(int columns, int rows)
    {
        grids = new BoardGrid[columns, rows];
        InitBoxInfo();
    }

    private void InitBoxInfo()
    {
        viewable.Clear();
        int cols = ColumnCount;
        int rows = RowCount;
        for (int c = 0; c < cols; c++)
        {
            for (int r = 0; r < rows; r++)
            {
                var g = new BoardGrid(c, r);
                grids[c, r] = g;
                viewable.Add(g);
            }
        }
    }

    public void SyncFromBoard(Board b)
    {
        if (b == null) return;
        board = b;
        int cols = b.boxType != null ? b.boxType.GetLength(0) : ColumnCount;
        int rows = b.boxType != null ? b.boxType.GetLength(1) : RowCount;
        if (grids == null || grids.GetLength(0) != cols || grids.GetLength(1) != rows)
        {
            ResizeGrid(cols, rows);
        }

        for (int c = 0; c < cols; c++)
        {
            for (int r = 0; r < rows; r++)
            {
                BoardGrid g = grids[c, r];
                if (b.boxType != null)
                {
                    g.boxType = (BoxType)b.boxType[c, r];
                }
                g.ClearPlants();
                g.potNum = 0;
                g.lilyNum = 0;
                g.graveNum = 0;
                g.pitNum = 0;
            }
        }

        if (b.plantArray != null)
        {
            for (int i = 0; i < b.plantArray.Length; i++)
            {
                GameObject go = b.plantArray[i];
                if (go == null) continue;
                Plant p = go.GetComponent<Plant>();
                if (p == null) continue;
                BoardGrid g = GetGrid(p.thePlantColumn, p.thePlantRow);
                if (g != null)
                {
                    g.AddPlant(p);
                }
            }
        }

        if (b.griditemArray != null)
        {
            for (int i = 0; i < b.griditemArray.Length; i++)
            {
                GameObject go = b.griditemArray[i];
                if (go == null) continue;
                GridItem gi = go.GetComponent<GridItem>();
                if (gi == null) continue;
                BoardGrid g = GetGrid(gi.theItemColumn, gi.theItemRow);
                if (g == null) continue;
                int t = gi.itemType != 0 ? gi.itemType : (int)gi.theItemType;
                if (t == 0 || t == 1) g.pitNum++;
                else if (t == 7) g.graveNum++;
            }
        }
    }

    public BoardGrid GetGrid(int theColumn, int theRow)
    {
        if (grids == null) return null;
        if (theColumn < 0 || theColumn >= grids.GetLength(0) || theRow < 0 || theRow >= grids.GetLength(1))
            return null;
        return grids[theColumn, theRow];
    }

    public BoxType GetBoxType(int theColumn, int theRow)
    {
        BoardGrid g = GetGrid(theColumn, theRow);
        return g != null ? g.boxType : BoxType.Grass;
    }

    public void AddGrave(int col, int row) { var g = GetGrid(col, row); if (g != null) g.graveNum++; }
    public void RemoveGrave(int col, int row) { var g = GetGrid(col, row); if (g != null && g.graveNum > 0) g.graveNum--; }
    public int GetGraveNum(int col, int row) { var g = GetGrid(col, row); return g != null ? g.graveNum : 0; }
    public bool HasGrave(int col, int row) => GetGraveNum(col, row) > 0;

    public void AddPit(int col, int row) { var g = GetGrid(col, row); if (g != null) g.pitNum++; }
    public void RemovePit(int col, int row) { var g = GetGrid(col, row); if (g != null && g.pitNum > 0) g.pitNum--; }
    public int GetPitNum(int col, int row) { var g = GetGrid(col, row); return g != null ? g.pitNum : 0; }
    public bool HasPit(int col, int row) => GetPitNum(col, row) > 0;

    public void AddLily(int col, int row) { var g = GetGrid(col, row); if (g != null) g.lilyNum++; }
    public void RemoveLily(int col, int row) { var g = GetGrid(col, row); if (g != null && g.lilyNum > 0) g.lilyNum--; }
    public int GetLilyNum(int col, int row) { var g = GetGrid(col, row); return g != null ? g.lilyNum : 0; }
    public bool HasLily(int col, int row) => GetLilyNum(col, row) > 0;

    public void AddPot(int col, int row) { var g = GetGrid(col, row); if (g != null) g.potNum++; }
    public void RemovePot(int col, int row) { var g = GetGrid(col, row); if (g != null && g.potNum > 0) g.potNum--; }
    public int GetPotNum(int col, int row) { var g = GetGrid(col, row); return g != null ? g.potNum : 0; }
    public bool HasPot(int col, int row) => GetPotNum(col, row) > 0;

    public bool HasPlant(int col, int row)
    {
        var g = GetGrid(col, row);
        return g != null && g.plants.Count > 0;
    }

    public IEnumerator<BoardGrid> GetEnumerator() => viewable.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public void OnUpdate()
    {
        if (grids == null) return;
        float now = Time.time;
        for (int c = grids.GetLowerBound(0); c <= grids.GetUpperBound(0); c++)
        {
            for (int r = grids.GetLowerBound(1); r <= grids.GetUpperBound(1); r++)
            {
                var g = grids[c, r];
                if (g != null && g.iceRoadTime > 0f && now > g.iceRoadTime)
                    g.iceRoadTime = 0f;
            }
        }
    }

    private void WaterYUpdate()
    {
        if (grids == null) return;
        float waveY = Mathf.Sin(Time.time * 2f) * 0.05f;
        for (int c = grids.GetLowerBound(0); c <= grids.GetUpperBound(0); c++)
        {
            for (int r = grids.GetLowerBound(1); r <= grids.GetUpperBound(1); r++)
            {
                var g = grids[c, r];
                if (g != null && g.boxType == BoxType.Water)
                    g.waterYOffset = waveY;
            }
        }
    }
}
