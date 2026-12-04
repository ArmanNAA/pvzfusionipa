using UnityEngine;
using ZenGarden;
using PlantType = MixData.PlantType;

public partial class CreatePlant : MonoBehaviour
{
    private void AddToList(Plant plant)
    {
        if (plant == null || board?.plantArray == null) return;
        Board.TrackInstance(ref board.plantArray, plant.gameObject);
    }

    private void CreatePlantParticle(int column, int row, Vector3 position)
    {
        if (GameAPP.particlePrefab[11] != null && board != null)
            Object.Instantiate(GameAPP.particlePrefab[11], position, Quaternion.identity, board.transform);
    }

    private static void DestoryParticle(GameObject obj)
    {
        if (obj != null && !Particle.TryRelease(obj)) Object.Destroy(obj);
    }

    private static int GetMixLayerPriority(Plant plant)
    {
        if (plant == null) return 0;
        if (TypeMgr.IsPot(plant.thePlantType)) return 2;
        return TypeMgr.IsPumpkin(plant.thePlantType) ? 1 : 0;
    }

    private bool MixFail(int theBoxColumn, int theBoxRow, PlantType newPlantType, bool showMessage = true)
    {
        int seed = (int)newPlantType;
        var prefab = GameAPP.plantPrefab[seed];
        if (prefab == null || prefab.GetComponent<Plant>() == null) return true;
        var grid = board.gridSystem.GetGrid(theBoxColumn, theBoxRow);
        if (grid == null) return true;

        int CountOnCell(int plantType)
        {
            int count = 0;
            foreach (var p in grid.plants)
                if (p != null && p.thePlantType == plantType) count++;
            return count;
        }

        string reason = null;
        if (!board.isIZ && !board.boardTag.isIZ)
        {
            if (GameAPP.theBoardType == 10 && AdvantureConfig.MixLimit(newPlantType))
                reason = "在星级奖励中获取";
            else if (GameAPP.theBoardType != 10 && Lim(seed))
                reason = "通关挑战模式解锁配方";
            else if (LimTravelWithMessage(seed, showMessage))
                return true;
        }

        if (reason == null)
        {
            if (seed == 939 && Lawnf.GetPlantCount((PlantType)939, board) >= board.roadNum * 2)
                reason = "究极浮空樱桃机枪数量已达上限";
            else if ((seed == 977 || seed == 990) && Lawnf.GetPlantCount((PlantType)seed, board) >= board.roadNum + 2)
                reason = "究极黑曜石辣椒数量已达上限";
            else if (GameAPP.theBoardType == 1 && GameAPP.theBoardLevel is 29 or 82 && !TypeMgr.IsPuff(seed))
                reason = "只能融合小喷菇！";
            else if (GameAPP.theBoardType == 1
                && GameAPP.theBoardLevel is 40 or 41 or 72 or 73 or 84 or 85 or 88 or 104 or 113 or 121 or 130 or 131 or 159 or 170 or 188)
                reason = "这一关不能融合！";
            else if (grid.boxType == BoxType.Water && (PlaceRule.OrdinaryTerrainRule.IsHardLand(seed) || TypeMgr.IsPot(seed)))
                reason = "不能在水上融合！";
            else if (grid.boxType == BoxType.Roof && TypeMgr.IsCaltrop(seed) && !TypeMgr.IsPot(seed))
                reason = "不能在这里融合！";
            else if (grid.boxType != BoxType.Water && PlaceRule.PlaceManager.IsWaterPlantCompat(seed))
                reason = "不能在陆地上融合！";
            else if ((board.isTowerDefense || board.boardTag.isTowerDefence)
                && grid.boxType is BoxType.Dirt or BoxType.Dirt_water
                && PlaceRule.PlaceManager.GetLayer(seed) != PlaceRule.Layer.Fly
                && !PlaceRule.OrdinaryTerrainRule.CanPlantOnRoad(seed) && !TypeMgr.IsPotatoMine(seed))
                return true;
            else if (PlaceRule.PlaceManager.GetLayer(seed) == PlaceRule.Layer.Fly
                && grid.HasPlantOnLayer(PlaceRule.Layer.Fly))
                return true;
            else if (newPlantType == PlantType.CattailPlant
                && (grid.HasPlantOnLayer(PlaceRule.Layer.Default) || grid.HasPlantOnLayer(PlaceRule.Layer.Pot)))
                return true;
            else if (seed == 1290 && CountOnCell(6) < 3)
                reason = "需要3个小喷菇";
            else if (seed == 914 && CountOnCell(1126) == 0 && CountOnCell(1119) == 0 && CountOnCell(952) < 3)
                reason = "需要3个小铁豆";
            else if (seed == 943 && CountOnCell(945) == 0 && CountOnCell(1203) < 3)
                reason = "需要3个小玉米";
            else if (seed == 942 && CountOnCell(961) == 0 && CountOnCell(1152) < 3)
                reason = "需要3个小究级投手";
        }

        if (reason == null) return false;
        if (showMessage) InGameText.Instance?.EnableText(reason, 7f);
        return true;
    }

    public static GardenPlant SetPlantInGarden(int column, int row, PlantType theSeedType, Transform parent, bool preview = false, bool inGarden = true, bool inWorld = false)
    {
        GameObject prefab = GameAPP.plantPrefab[(int)theSeedType] ?? GameAPP.prePlantPrefab[(int)theSeedType];
        GameObject go = prefab != null ? Object.Instantiate(prefab, parent) : new GameObject($"GardenPlant_{theSeedType}");
        if (prefab == null && parent != null) go.transform.SetParent(parent, false);
        if (!go.TryGetComponent<GardenPlant>(out var gp))
            gp = go.AddComponent<GardenPlant>();
        gp.data = new GardenPlantData(column, row, theSeedType, 0);
        gp.preview = preview;
        return gp;
    }
}
