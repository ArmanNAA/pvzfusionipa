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
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;
using System.IO;
using System.Text.RegularExpressions;

public class TreasureData
{
    public static List<TreasureCardData> treasureCards = new List<TreasureCardData>();
    public const int Durbility = 40;
    public const int EquipmentLimit = 14;
    public static HashSet<PlantType> collectedPlants = new HashSet<PlantType>();
    public static List<EquipmentData> equipmentData = new List<EquipmentData>();
    public static BigGardenData gardenData;
    public static TreasureDifficulty difficulty;
    public static SceneType levelSceneType;
    public static int treasureMoney = 999;
    public static int wareHouseLevel = 1;
    public static bool autoCollect = true;
    public static List<ZombieType> NormalZombieTypes = new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)3, (ZombieType)5, (ZombieType)8, (ZombieType)9, (ZombieType)16, (ZombieType)28, (ZombieType)24, (ZombieType)25, (ZombieType)31, (ZombieType)45, (ZombieType)33, (ZombieType)32, (ZombieType)35 };
    public static List<ZombieType> HardZombieTypes = new List<ZombieType> { (ZombieType)109, (ZombieType)104, (ZombieType)15, (ZombieType)10, (ZombieType)118, (ZombieType)36, (ZombieType)26, (ZombieType)29, (ZombieType)119, (ZombieType)21, (ZombieType)30, (ZombieType)112, (ZombieType)63, (ZombieType)114 };
    public static List<ZombieType> HellZombieTypes = new List<ZombieType> { (ZombieType)203, (ZombieType)204, (ZombieType)202, (ZombieType)26, (ZombieType)207, (ZombieType)208, (ZombieType)209, (ZombieType)216, (ZombieType)225, (ZombieType)226 };
    public static List<ZombieType> NormaWaterTypes = new List<ZombieType> { (ZombieType)17, (ZombieType)19 };
    public static List<ZombieType> HardWaterTypes = new List<ZombieType> { (ZombieType)14, (ZombieType)27 };
    public static List<ZombieType> HallWaterTypes = new List<ZombieType> { (ZombieType)200, (ZombieType)214 };
    public static List<ZombieType> UpgradeWaterTypes = new List<ZombieType> { (ZombieType)310, (ZombieType)311, (ZombieType)312, (ZombieType)313, (ZombieType)314 };
    private static readonly Dictionary<EquipmentType, ValueTuple<int, string>> EquipmentCost = new Dictionary<EquipmentType, ValueTuple<int, string>>
    {
        { (EquipmentType)0, (100000, "自动洒水器") },
        { (EquipmentType)1, (100000, "自动施肥机") },
        { (EquipmentType)2, (100000, "自动消毒机") },
        { (EquipmentType)3, (100000, "自动唱片机") },
    };
    public static List<ZombieType> LevelZombieTypes
    {
        get
        {
            var res = new List<ZombieType>();
            foreach (ZombieType z in Enum.GetValues(typeof(ZombieType)))
            {
                if (TypeMgr.UltiZombie_level(z)) res.Add(z);
            }
            return res;
        }
    }
    public static bool WareHouseUnfull
    {
        get
        {
            if (treasureCards == null) treasureCards = new List<TreasureCardData>();
            int stored = treasureCards.FindAll(a => a != null && !a.inGraden).Count;
            return stored < Math.Max(1, wareHouseLevel) * 44;
        }
    }

    public TreasureData()
    {
    }
    public static void DropCard(Vector2 position)
    {
        var declared = new HashSet<int>(GameAPP.plantPrefab.GetRegisteredIds());
        var pool = GetLastPool(difficulty)?.Where(plant => declared.Contains((int)plant)).ToList();
        if (pool == null || pool.Count == 0)
            pool = new[] { PlantType.Peashooter, PlantType.SunFlower, PlantType.WallNut }
                .Where(plant => declared.Contains((int)plant)).ToList();
        if (pool.Count == 0) return;
        float x = Mathf.Clamp(position.x, -4.5f, 4.5f);
        float y = Mathf.Clamp(position.y, -2.5f, 2.5f);
        var prefab = Resources.Load<GameObject>("items/DroppedTreasureCard");
        var picked = pool[UnityEngine.Random.Range(0, pool.Count)];
        if (prefab != null)
        {
            var board = TreasureManager.Instance?.board;
            var go = UnityEngine.Object.Instantiate(prefab, new Vector3(x, y, 0f),
                Quaternion.identity, board != null ? board.transform : null);
            var dtc = go.GetComponent<DroppedTreasureCard>();
            if (dtc == null) { UnityEngine.Object.Destroy(go); return; }
            dtc.thePlantType = picked;
            if (!go.TryGetComponent<Canvas>(out var canvas)) canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1000;
            go.transform.localScale = Vector3.one * .012f;
        }
    }
    public static int GetBuffCost()
    {
        int total = 0;
        var tm = TravelMgr.Instance;
        if (tm?.data == null) return 0;
        var ultiPlantBuffs = tm.GetAllNormalUltimatePlantBuffID();
        if (tm.data.advBuffs != null)
        {
            foreach (var b in tm.data.advBuffs)
            {
                total += (ultiPlantBuffs != null && ultiPlantBuffs.Contains(b)) ? 50000 : 20000;
            }
        }
        if (tm.data.investBuffs != null)
        {
            total += tm.data.investBuffs.Count * 40000;
        }
        if (tm.data.ultiBuffs != null)
        {
            foreach (var u in tm.data.ultiBuffs)
            {
                int id = (int)u;
                if (id == 9 || id == 13 || id == 21 || id == 48)
                    total += 160000;
            }
        }
        return total;
    }
    public static void GetCard(TreasureCardData data)
    {
        if (data == null) return;
        if (treasureCards == null) treasureCards = new List<TreasureCardData>();
        if (!treasureCards.Contains(data))
            treasureCards.Add(data);
    }

    public static bool ToggleEquipment(TreasureCardData card)
    {
        if (card == null || card.inGraden || card.durability <= 0 || treasureCards?.Contains(card) != true) return false;
        if (!card.equiped && treasureCards.Count(item => item != null && item.equiped && !item.inGraden) >= EquipmentLimit)
            return false;
        card.equiped = !card.equiped;
        if (SaveLocalProgress()) return true;
        card.equiped = !card.equiped;
        return false;
    }

    public static bool TryBuyCard(PlantType type, int durability, int maxDurability, int price)
    {
        if (price < 0 || durability <= 0 || maxDurability < durability
            || treasureMoney < price || !WareHouseUnfull) return false;
        var card = new TreasureCardData(type, durability, maxDurability);
        treasureCards.Add(card);
        treasureMoney -= price;
        if (SaveLocalProgress()) return true;
        treasureCards.Remove(card);
        treasureMoney += price;
        return false;
    }
    public static CardLevel GetCardLevel(PlantType thePlantType)
    {
        if (TypeMgr.RedPlant.Contains(thePlantType)) return CardLevel.Red;
        if (Lawnf.IsBasicPlant((int)thePlantType)) return CardLevel.White;
        if (Lawnf.IsUltiPlant((int)thePlantType))
        {
            var strong = TravelHelper.GetAllUltimatePlantTypes(true, false);
            return strong != null && strong.Contains(thePlantType) ? CardLevel.Gold : CardLevel.Purple;
        }
        if (Lawnf.IsSuperPlant((int)thePlantType)) return CardLevel.Blue;
        return CardLevel.Green;
    }
    public static ValueTuple<int, string> GetEquipmentCostAndName(EquipmentType equipmentType)
    {
        if (EquipmentCost != null && EquipmentCost.TryGetValue(equipmentType, out var val))
            return val;
        return (0, "未命名");
    }
    public static ValueTuple<int, int> GetEquipmentCount(EquipmentType equipmentType)
    {
        int total = 0, used = 0;
        if (equipmentData != null)
        {
            for (int i = 0; i < equipmentData.Count; i++)
            {
                var eq = equipmentData[i];
                if (eq != null && eq.theEquipmentType == equipmentType)
                {
                    total++;
                    if (eq.set) used++;
                }
            }
        }
        return (total, used);
    }
    public static List<PlantType> GetLastPool(TreasureDifficulty stage)
    {
        if (collectedPlants == null) collectedPlants = new HashSet<PlantType>();
        var all = new List<PlantType>();
        foreach (PlantType p in Enum.GetValues(typeof(PlantType)))
        {
            if ((int)p >= 0 && !UnlockToTowerExclude(p))
                all.Add(p);
        }
        int r = UnityEngine.Random.Range(0, 1000);
        int t1 = 1, t2 = 5, t3 = 30, t4 = 90, t5 = 270;
        if (stage == TreasureDifficulty.Hard) { t1 = 2; t2 = 10; t3 = 55; t4 = 190; t5 = 570; }
        else if (stage == TreasureDifficulty.Hell) { t1 = 3; t2 = 15; t3 = 80; t4 = 290; t5 = 870; }
        else if (stage >= TreasureDifficulty.Upgrade) { t1 = 5; t2 = 25; t3 = 130; t4 = 490; t5 = 1170; }

        if (r < t1)
        {
            var red = TypeMgr.RedPlant.ToList();
            red.Remove((PlantType)219);
            return red;
        }
        if (r < t2) return TravelHelper.GetAllUltimatePlantTypes(true, false);
        if (r < t3) return all.FindAll(p => Lawnf.IsUltiPlant((int)p) && !TypeMgr.RedPlant.Contains(p));
        if (r < t4) return all.FindAll(p => Lawnf.IsSuperPlant((int)p));
        if (r < t5) return all.FindAll(p => Lawnf.IsSecondPlant((int)p));
        return all.FindAll(p => Lawnf.IsBasicPlant((int)p));
    }
    public static int GetPlantCost(PlantType thePlantType)
    {
        var pd = PlantDataManager.GetPlantData((int)thePlantType);
        int baseCost = pd.cardPrice > 0f ? Mathf.Min(1000, Mathf.Max(25, Mathf.RoundToInt(pd.cardPrice))) : 100;
        switch (GetCardLevel(thePlantType))
        {
            case CardLevel.White: return baseCost * 1;
            case CardLevel.Green: return baseCost * 2;
            case CardLevel.Blue: return baseCost * 4;
            case CardLevel.Purple: return baseCost * 8;
            case CardLevel.Gold: return baseCost * 32;
            case CardLevel.Red: return baseCost * 128;
            default: return baseCost * 2;
        }
    }
    public static List<ZombieType> GetZombieType()
    {
        var result = new List<ZombieType>();
        if (difficulty == TreasureDifficulty.Normal)
        {
            result.AddRange(NormalZombieTypes.OrderBy(_ => UnityEngine.Random.value).Take(8));
        }
        else if (difficulty == TreasureDifficulty.Hard)
        {
            result.AddRange(HardZombieTypes.OrderBy(_ => UnityEngine.Random.value).Take(7));
            result.AddRange(NormalZombieTypes.OrderBy(_ => UnityEngine.Random.value).Take(2));
        }
        else if (difficulty == TreasureDifficulty.Hell)
        {
            result.AddRange(HellZombieTypes.OrderBy(_ => UnityEngine.Random.value).Take(7));
            result.AddRange(HardZombieTypes.OrderBy(_ => UnityEngine.Random.value).Take(2));
            result.AddRange(TypeMgr.LeaderZombies.OrderBy(_ => UnityEngine.Random.value).Take(4));
        }
        else if (difficulty == TreasureDifficulty.Upgrade)
        {
            result.AddRange(LevelZombieTypes.OrderBy(_ => UnityEngine.Random.value).Take(7));
            result.AddRange(HellZombieTypes.OrderBy(_ => UnityEngine.Random.value).Take(2));
            result.AddRange(TypeMgr.LeaderZombies.OrderBy(_ => UnityEngine.Random.value).Take(7));
        }
        else
        {
            result.AddRange(LevelZombieTypes.OrderBy(_ => UnityEngine.Random.value).Take(10));
            result.AddRange(HellZombieTypes.OrderBy(_ => UnityEngine.Random.value).Take(5));
            result.AddRange(TypeMgr.LeaderZombies);
        }

        if (levelSceneType == SceneType.Pool || levelSceneType == SceneType.NightPool)
        {
            if (difficulty == TreasureDifficulty.Normal) result.AddRange(NormaWaterTypes);
            else if (difficulty == TreasureDifficulty.Hard) result.AddRange(HardWaterTypes);
            else if (difficulty == TreasureDifficulty.Hell) { result.AddRange(HallWaterTypes); result.Add((ZombieType)237); }
            else result.AddRange(UpgradeWaterTypes.OrderBy(_ => UnityEngine.Random.value).Take(3));
        }
        else
        {
            result.Remove((ZombieType)234);
        }
        return result.Distinct().ToList();
    }
    public static void LevelEnd()
    {
        var manager = TreasureManager.Instance;
        if (manager != null) manager.Settle(manager.evacuated);
    }
    public static void LoadData(TreasureSaveData saved)
    {
        saved ??= new TreasureSaveData();
        collectedPlants = saved.collectedPlants == null
            ? new HashSet<PlantType>() : new HashSet<PlantType>(saved.collectedPlants);
        treasureCards = saved.treasureCards ?? new List<TreasureCardData>();
        equipmentData = saved.equipmentData ?? new List<EquipmentData>();
        gardenData = saved.gardenData;
        treasureMoney = saved.treasureMoney;
        wareHouseLevel = Math.Max(1, saved.wareHouseLevel);
        autoCollect = saved.autoCollect;
    }

    public static void LoadLocalProgress() => LoadData(EvolutionModeSaves.Current.LoadTreasure());
    public static bool SaveLocalProgress() => EvolutionModeSaves.Current.SaveTreasure(SaveData());
    public static void ReleaseLocalProgress()
    {
        collectedPlants = null;
        treasureCards = null;
        equipmentData = null;
        gardenData = null;
        treasureMoney = 0;
        wareHouseLevel = 0;
    }
    public static bool ResetLevel()
    {
        var oldCards = treasureCards;
        var oldEquipment = equipmentData;
        int oldMoney = treasureMoney;
        int oldLevel = wareHouseLevel;
        treasureCards = new List<TreasureCardData>();
        equipmentData = new List<EquipmentData>();
        treasureMoney = 999;
        wareHouseLevel = 1;
        if (SaveLocalProgress()) return true;

        treasureCards = oldCards;
        equipmentData = oldEquipment;
        treasureMoney = oldMoney;
        wareHouseLevel = oldLevel;
        return false;
    }
    public static TreasureSaveData SaveData()
    {
        return new TreasureSaveData
        {
            collectedPlants = collectedPlants == null ? new List<PlantType>() : collectedPlants.OrderBy(plant => plant).ToList(),
            treasureCards = treasureCards ?? new List<TreasureCardData>(),
            equipmentData = equipmentData ?? new List<EquipmentData>(),
            gardenData = gardenData,
            treasureMoney = treasureMoney,
            wareHouseLevel = wareHouseLevel,
            autoCollect = autoCollect
        };
    }

    private static bool UnlockToTowerExclude(PlantType p) => TowerData.UnlockPlantLevel.ContainsKey(p);
}

