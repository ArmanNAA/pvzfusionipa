using System.Collections.Generic;
using UnityEngine;

public static class EvolutionFogSystem
{
    public const int Columns = 10;
    public const int Rows = 6;

    private static readonly int[,] s_lightGrid = new int[Columns, Rows];
    private static readonly List<(int col, int row, int radius)> s_explicitLights = new List<(int, int, int)>();
    private static bool s_fogEnabled;
    private static float s_clearTimer;

    private static readonly HashSet<int> s_lanternPlantIds = new HashSet<int>
    {
        20, 949, 1078, 1079, 1080, 1081, 1094, 1095, 1096, 1097, 1098, 1099, 1100,
    };

    public static bool IsFogEnabled => s_fogEnabled;
    public static float RemainingClearSeconds => Mathf.Max(0f, s_clearTimer);
    public static bool IsFogVisuallyObscuring => s_fogEnabled && s_clearTimer <= 0f;

    public static void ResetForTests()
    {
        s_fogEnabled = false;
        s_clearTimer = 0f;
        s_explicitLights.Clear();
        ClearGrid();
    }

    public static void SetFogEnabled(bool enabled)
    {
        s_fogEnabled = enabled;
        if (!enabled)
        {
            s_clearTimer = 0f;
        }
    }

    public static void ClearFogTemporarily(float seconds = 30f)
    {
        if (seconds > s_clearTimer)
        {
            s_clearTimer = seconds;
        }
    }

    public static void RegisterLightPlant(Plant p, int radiusCells = 1)
    {
        if (p == null) return;
        s_explicitLights.Add((Mathf.Clamp(p.thePlantColumn, 0, Columns - 1), Mathf.Clamp(p.thePlantRow, 0, Rows - 1), Mathf.Max(1, radiusCells)));
        StampLight(p.thePlantColumn, p.thePlantRow, Mathf.Max(1, radiusCells));
    }

    public static void UnregisterLightPlant(Plant p)
    {
        if (p == null) return;
        int col = Mathf.Clamp(p.thePlantColumn, 0, Columns - 1);
        int row = Mathf.Clamp(p.thePlantRow, 0, Rows - 1);
        s_explicitLights.RemoveAll(e => e.col == col && e.row == row);
    }

    public static int GetLightLevel(int col, int row)
    {
        if (col < 0 || col >= Columns || row < 0 || row >= Rows)
        {
            return 0;
        }
        return s_lightGrid[col, row];
    }

    public static bool IsCellIlluminated(int col, int row)
    {
        return !IsFogVisuallyObscuring || col < 4 || GetLightLevel(col, row) > 0;
    }

    public static void Tick(float deltaTime)
    {
        if (s_clearTimer > 0f)
        {
            s_clearTimer = Mathf.Max(0f, s_clearTimer - deltaTime);
        }

        ClearGrid();
        foreach (var entry in s_explicitLights)
        {
            StampLight(entry.col, entry.row, entry.radius);
        }
        s_explicitLights.Clear();

        if (Board.Instance == null || Board.Instance.plantArray == null)
        {
            return;
        }

        foreach (GameObject pGo in Board.Instance.plantArray)
        {
            if (pGo == null || !pGo.TryGetComponent<Plant>(out var p)) continue;
            if (IsLanternPlant(p))
            {
                int radius = p.thePlantType >= 900 && p.thePlantType < 1000 ? 2 : 1;
                StampLight(p.thePlantColumn, p.thePlantRow, radius);
            }
        }
    }

    private static bool IsLanternPlant(Plant p)
    {
        if (s_lanternPlantIds.Contains(p.thePlantType)) return true;
        if (p is Plantern) return true;
        string n = p.GetType().Name;
        return n.IndexOf("Lantern", System.StringComparison.OrdinalIgnoreCase) >= 0
            || n.IndexOf("Plantern", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static void ClearGrid()
    {
        for (int c = 0; c < Columns; c++)
        {
            for (int r = 0; r < Rows; r++)
            {
                s_lightGrid[c, r] = 0;
            }
        }
    }

    private static void StampLight(int centerCol, int centerRow, int radius)
    {
        for (int dc = -radius; dc <= radius; dc++)
        {
            for (int dr = -radius; dr <= radius; dr++)
            {
                int c = centerCol + dc;
                int r = centerRow + dr;
                if (c >= 0 && c < Columns && r >= 0 && r < Rows)
                {
                    s_lightGrid[c, r]++;
                }
            }
        }
    }
}
