using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class SnowPresent : Present
{
    protected override void ResolvePresent(Board owner, Vector3 position)
    {
        var grid = owner.EnsureGridSystem()?.GetGrid(thePlantColumn, thePlantRow);
        if (grid == null) return;

        var candidates = owner.isEveStarted ? Lawnf.GetAllPlantTypes() : new List<PlantType>();
        if (!owner.isEveStarted)
        {
            foreach (int id in CoreEnums.baiscPlants)
                candidates.Add((PlantType)id);
        }

        bool water = grid.boxType == BoxType.Water;
        candidates.RemoveAll(seed => !CanFreeze(seed) || (water && (TypeMgr.IsCaltrop(seed) || TypeMgr.IsPotatoMine((int)seed))));
        if (candidates.Count == 0) return;

        PlantType selected = candidates[Random.Range(0, candidates.Count)];
        if (GridItem.SetGridItem(thePlantColumn, thePlantRow, GridItemType.IceBlock) is not FreezedPlant frozen)
            return;

        frozen.InitFreezedPlant(selected);
        float health = Mathf.Clamp(PlantDataManager.GetPlantData(selected).plantHealth * 10f, 2000f, 10000f);
        frozen.health = frozen.maxHealth = health;
        frozen.saved = true;
        frozen.savedData = new SavePlantData
        {
            thePlantType = selected,
            thePlantColumn = thePlantColumn,
            thePlantRow = thePlantRow
        };
    }

    private static bool CanFreeze(PlantType seed)
    {
        int id = (int)seed;
        bool excluded = id is 219 or 227 or 228 or 233 or 244 or 245 or 246 or 247 or 250
            or 256 or 912 or 938 or 1082 or 1085 or 1169 or 1308 or 5007 || (id >= 350 && id < 500);
        return id >= 0 && !excluded && GameAPP.plantPrefab[id] != null && !TypeMgr.IsWaterPlant(seed)
            && !TypeMgr.FlyingPlants(seed) && !TypeMgr.IsPumpkin(seed) && !TypeMgr.IsFirePlant(seed)
            && !TypeMgr.IsIcePlant(seed) && !TypeMgr.IsSnowPlant(seed)
            && !TypeMgr.DoubleBoxPlants(seed) && !TypeMgr.IsPot(id);
    }
}
