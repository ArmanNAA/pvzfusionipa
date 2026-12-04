using System;
using UnityEngine;

namespace GameLevel.Scene
{
    /// <summary>The world-space grid and terrain metadata for a loaded background.</summary>
    public sealed class BoardSceneLayout
    {
        internal const float StandardGrassTop = 3.70f;
        internal const float RoofTop = 4f;

        private readonly BoxType[,] terrain;
        private readonly float[] rowCenters;
        private readonly float firstX;
        private readonly float roofPivot;
        private readonly float roofSlope;

        public SceneType Type { get; }
        public int Rows => rowCenters.Length;
        public int Columns => terrain.GetLength(0);
        public float ColumnWidth { get; }
        public float RowHeight { get; }
        public bool IsRoof { get; }
        public bool IsPool { get; }
        public bool IsNight { get; }
        public bool HasFog { get; }
        public bool HasSnow { get; }
        public bool HorizontalPan { get; }
        public Rect Bounds { get; }
        internal bool UsesStandardLawn => UsesStandardRows(Type, Rows, HorizontalPan);

        private static bool UsesStandardRows(SceneType type, int rows, bool pan) =>
            rows <= 6 && !pan && type != SceneType.AutoChess && type != SceneType.ClassicTowerLawn
                && type != SceneType.ClassicTowerLawn2 && type != SceneType.PVPScaryPot
                && type != SceneType.PVPRandom && type != SceneType.BilliardBallDay
                && type != SceneType.BilliardBallMidDay;

        internal BoardSceneLayout(SceneType type, BoxType[,] terrain, float[] rowCenters, float firstX,
            float cellWidth, float cellHeight, float roofPivot, float roofSlope,
            bool roof, bool night, bool fog, bool snow, bool pan)
        {
            Type = type;
            this.terrain = terrain;
            this.rowCenters = rowCenters;
            this.firstX = firstX;
            this.roofPivot = roofPivot;
            this.roofSlope = roofSlope;
            ColumnWidth = cellWidth;
            RowHeight = cellHeight;
            IsRoof = roof;
            IsNight = night;
            HasFog = fog;
            HasSnow = snow;
            HorizontalPan = pan;
            foreach (BoxType tile in terrain)
                IsPool |= tile == BoxType.Water || tile == BoxType.River;

            float left = firstX - cellWidth * 0.5f;
            float right = firstX + (Columns - 0.5f) * cellWidth;
            float lowOffset = Mathf.Min(SlopeOffset(left), SlopeOffset(right));
            float highOffset = Mathf.Max(SlopeOffset(left), SlopeOffset(right));
            Bounds = Rect.MinMaxRect(left, rowCenters[Rows - 1] + lowOffset - cellHeight * 0.5f,
                right, rowCenters[0] + highOffset + cellHeight * 0.5f);
        }

        public bool ContainsCell(int column, int row) => column >= 0 && column < Columns && row >= 0 && row < Rows;

        public BoxType TerrainAt(int column, int row) => terrain[column, row];
        internal void SetTerrain(int column, int row, BoxType type) => terrain[column, row] = type;

        public float WorldX(int column) => firstX + column * ColumnWidth;

        public float HeightAtX(int row, float x) =>
            rowCenters[Mathf.Clamp(row, 0, Rows - 1)] + SlopeOffset(x);

        public Vector2 CellToWorld(int column, int row)
        {
            float x = WorldX(column);
            return new Vector2(x, HeightAtX(row, x));
        }

        /// <summary>The center of the visible tile for pointer selection.</summary>
        public Vector2 VisualCellCenter(int column, int row)
        {
            float x = WorldX(column);
            HitRows(x, out float top, out float step);
            return new Vector2(x, top - (row + 0.5f) * step);
        }

        public int NearestColumn(float worldX) =>
            Mathf.Clamp(Mathf.FloorToInt((worldX - firstX) / ColumnWidth + 0.5f), 0, Columns - 1);

        public int NearestRow(Vector2 world)
        {
            HitRows(world.x, out float top, out float step);
            return Mathf.Clamp(RowFromY(world.y, top, step), 0, Rows - 1);
        }

        public bool TryWorldToCell(Vector2 world, out int column, out int row)
        {
            column = row = -1;
            if (world.x < Bounds.xMin || world.x >= Bounds.xMax) return false;

            HitRows(world.x, out float top, out float step);
            int visualRow = RowFromY(world.y, top, step);
            if (visualRow < 0 || visualRow >= Rows) return false;

            column = NearestColumn(world.x);
            row = visualRow;
            return true;
        }

        internal static float StandardRowHeight(int rows) => rows == 6 ? 1.45f : 1.67f;

        internal static int RowFromY(float worldY, float top, float step) =>
            Mathf.FloorToInt((top - worldY) / step);

        private void HitRows(float x, out float top, out float step)
        {
            step = RowHeight;
            top = rowCenters[0] + SlopeOffset(x) + step * 0.5f;
            if (!UsesStandardLawn) return;

            if (!IsRoof)
            {
                top = StandardGrassTop;
                return;
            }

            // The roof painting has a flat right section and a separate slope
            // on the left. Actor feet continue to follow the authored floor.
            if (x > 1.5f)
            {
                top = RoofTop;
                step = 1.45f;
            }
            else
            {
                top = 1.6f + 0.22f * x + 0.5f;
                step = 1.4f;
            }
        }

        internal int LegacyTileAt(int column, int row) =>
            terrain[column, row] == BoxType.River ? (int)BoxType.Water : (int)terrain[column, row];

        internal int LaneType(int row)
        {
            bool onlyWater = true;
            bool onlyRoof = true;
            for (int column = 0; column < Columns; column++)
            {
                BoxType tile = terrain[column, row];
                onlyWater &= tile == BoxType.Water || tile == BoxType.River;
                onlyRoof &= tile == BoxType.Roof;
            }
            return onlyWater ? 1 : onlyRoof ? 2 : 0;
        }

        private float SlopeOffset(float x) => Mathf.Min(0f, x - roofPivot) * roofSlope;
    }
}
