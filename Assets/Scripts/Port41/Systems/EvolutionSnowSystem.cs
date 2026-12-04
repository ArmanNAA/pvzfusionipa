using System.Collections.Generic;
using UnityEngine;

public static class EvolutionSnowSystem
{
    public const int Columns = 10;
    public const int Rows = 6;

    private static readonly int[,] s_warmthGrid = new int[Columns, Rows];
    private static readonly Dictionary<int, (float Frost, float? AppliedSpeed)> s_frostStacks = new();
    private static readonly HashSet<int> s_immuneInstanceIds = new HashSet<int>();
    private static readonly List<(int col, int row, int radius)> s_explicitWarmth = new List<(int, int, int)>();
    private static bool s_snowEnvironmentActive;

    private static readonly HashSet<int> s_snowImmunePlantTypes = new HashSet<int>
    {
        33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44,
        10, 1034, 1035, 1036, 1037, 1038, 1039, 1040, 1041, 1068, 1072, 1074,
    };

    private static readonly HashSet<int> s_warmthPlantTypes = new HashSet<int>
    {
        18, 35, 902, 1048, 1052, 1053, 1055, 1056, 1057, 1059, 1061, 1062, 1069, 1071, 1073, 1075,
        242, 254, 932, 954, 5004,
    };

    public static bool IsSnowEnvironmentActive => s_snowEnvironmentActive;

    public static void ResetForTests()
    {
        s_snowEnvironmentActive = false;
        s_frostStacks.Clear();
        s_immuneInstanceIds.Clear();
        s_explicitWarmth.Clear();
        ClearGrid();
    }

    public static void SetSnowEnvironmentActive(bool active)
    {
        s_snowEnvironmentActive = active;
        if (!active)
        {
            s_frostStacks.Clear();
        }
    }

    public static void RegisterSnowImmunePlant(Plant p)
    {
        if (p != null)
        {
            s_immuneInstanceIds.Add(p.gameObject.GetInstanceID());
        }
    }

    public static void RegisterWarmthPlant(Plant p, int radiusCells = 1)
    {
        if (p == null) return;
        s_explicitWarmth.Add((Mathf.Clamp(p.thePlantColumn, 0, Columns - 1), Mathf.Clamp(p.thePlantRow, 0, Rows - 1), Mathf.Max(1, radiusCells)));
        StampWarmth(p.thePlantColumn, p.thePlantRow, Mathf.Max(1, radiusCells));
    }

    public static int GetWarmthLevel(int col, int row)
    {
        if (col < 0 || col >= Columns || row < 0 || row >= Rows)
        {
            return 0;
        }
        return s_warmthGrid[col, row];
    }

    public static float GetFrostLevel(Plant p)
    {
        if (p == null) return 0f;
        return s_frostStacks.TryGetValue(p.gameObject.GetInstanceID(), out var state) ? state.Frost : 0f;
    }

    public static void AddFrost(Plant p, float amount)
    {
        if (p == null || amount <= 0f || IsImmune(p)) return;
        int id = p.gameObject.GetInstanceID();
        if (GetWarmthLevel(p.thePlantColumn, p.thePlantRow) > 0)
        {
            Thaw(p, id);
            return;
        }
        s_frostStacks.TryGetValue(id, out var state);
        s_frostStacks[id] = (Mathf.Clamp(state.Frost + amount, 0f, 100f), state.AppliedSpeed);
    }

    public static void Tick(float deltaTime)
    {
        ClearGrid();
        foreach (var entry in s_explicitWarmth)
        {
            StampWarmth(entry.col, entry.row, entry.radius);
        }
        s_explicitWarmth.Clear();

        if (Board.Instance == null || Board.Instance.plantArray == null)
        {
            return;
        }

        foreach (GameObject pGo in Board.Instance.plantArray)
        {
            if (pGo == null || !pGo.TryGetComponent<Plant>(out var p)) continue;
            if (IsWarmthEmitter(p))
            {
                StampWarmth(p.thePlantColumn, p.thePlantRow, 1);
            }
        }

        foreach (GameObject pGo in Board.Instance.plantArray)
        {
            if (pGo == null || !pGo.TryGetComponent<Plant>(out var p)) continue;
            int id = pGo.GetInstanceID();
            if (IsImmune(p) || GetWarmthLevel(p.thePlantColumn, p.thePlantRow) > 0)
            {
                Thaw(p, id);
                continue;
            }

            if (s_snowEnvironmentActive)
            {
                float cur = GetFrostLevel(p);
                float next = Mathf.Clamp(cur + deltaTime * 2.5f, 0f, 100f);
                p.SpeedBeforeSnow ??= p.thePlantSpeed;
                float speed = SpeedAtFrost(next);
                s_frostStacks[id] = (next, speed);
                p.thePlantSpeed = speed;
            }
        }
    }

    private static float SpeedAtFrost(float frost) => frost >= 80f ? 0.5f : frost >= 40f ? 0.75f : 1f;

    private static void Thaw(Plant p, int id)
    {
        if (s_frostStacks.Remove(id, out var state) && p.SpeedBeforeSnow is float speed
            && p.thePlantSpeed == state.AppliedSpeed)
        {
            p.thePlantSpeed = speed;
        }
        p.SpeedBeforeSnow = null;
    }

    private static bool IsImmune(Plant p)
    {
        if (s_immuneInstanceIds.Contains(p.gameObject.GetInstanceID())) return true;
        if (s_snowImmunePlantTypes.Contains(p.thePlantType)) return true;
        string n = p.GetType().Name;
        return n.IndexOf("Snow", System.StringComparison.OrdinalIgnoreCase) >= 0
            || n.IndexOf("Ice", System.StringComparison.OrdinalIgnoreCase) >= 0
            || n.IndexOf("Spruce", System.StringComparison.OrdinalIgnoreCase) >= 0
            || n.IndexOf("Furnace", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsWarmthEmitter(Plant p)
    {
        if (s_warmthPlantTypes.Contains(p.thePlantType)) return true;
        if (p is TorchWood) return true;
        string n = p.GetType().Name;
        return n.IndexOf("Furnace", System.StringComparison.OrdinalIgnoreCase) >= 0
            || n.IndexOf("Torch", System.StringComparison.OrdinalIgnoreCase) >= 0
            || n.IndexOf("Solar", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static void ClearGrid()
    {
        for (int c = 0; c < Columns; c++)
        {
            for (int r = 0; r < Rows; r++)
            {
                s_warmthGrid[c, r] = 0;
            }
        }
    }

    private static void StampWarmth(int centerCol, int centerRow, int radius)
    {
        for (int dc = -radius; dc <= radius; dc++)
        {
            for (int dr = -radius; dr <= radius; dr++)
            {
                int c = centerCol + dc;
                int r = centerRow + dr;
                if (c >= 0 && c < Columns && r >= 0 && r < Rows)
                {
                    s_warmthGrid[c, r]++;
                }
            }
        }
    }
}
