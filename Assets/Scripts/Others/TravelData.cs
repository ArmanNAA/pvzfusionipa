using System;
using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

[Serializable]
public class TravelData : ISerializationCallbackReceiver
{
    public static bool[] travelData = new bool[256];

    public List<TravelUnlocks> unlockedPlants = new List<TravelUnlocks>();
    public List<AdvBuff> advBuffs = new List<AdvBuff>();
    public List<TravelDebuff> travelDebuffs = new List<TravelDebuff>();
    public List<PlantType> unlockedWeaks = new List<PlantType>();
    public List<InvestBuff> investmentBuffs = new List<InvestBuff>();
    public List<UltiBuff> ultiBuffs = new List<UltiBuff>();
    public List<UltiBuff> ultiBuffs_lv2 = new List<UltiBuff>();
    [SerializeField] private int shootingBuffIdVersion;

    [Header("长期数据")]
    public int difficulty;
    public int shieldCount;
    public int extraRefreshCount;
    public int curseStoreVisitCount;
    public float moreLuckyStrike;
    public float damageAmplification;
    public float pointsBonus;
    public bool usePoint;
    public bool hideActive;
    public float ArmorPiercing;
    public float jalaMore;
    public readonly Dictionary<PlantType, float> Speed_plant = new Dictionary<PlantType, float>();
    public readonly Dictionary<PlantType, float> Damage_plant = new Dictionary<PlantType, float>();
    public readonly Dictionary<PlantType, float> Health_plant = new Dictionary<PlantType, float>();

    [Header("临时数据")]
    public List<InvestBuff> investBuffs = new List<InvestBuff>();

    [Header("关卡数据")]
    public ZombieType routeBossType;
    public TravelDifficulty travelDifficulty;
    public TravelProcess travelProcess;
    public bool invest_challenge;
    public int temp_round;

    [Header("旧版数据")]
    public bool curseMode;
    public int map;

    public bool Invest => travelDifficulty == TravelDifficulty.Invest;

    public TravelData()
    {
    }

    public void OnBeforeSerialize()
    {
        if (shootingBuffIdVersion == 0) shootingBuffIdVersion = 1;
    }

    public void OnAfterDeserialize()
    {
        if (shootingBuffIdVersion != 0 || advBuffs == null) return;
        for (int i = 0; i < advBuffs.Count; i++)
        {
            int id = (int)advBuffs[i];
            if (id >= 13002 && id <= 13053)
                advBuffs[i] = (AdvBuff)((int)AdvBuff.Shooting_木桩1 + id - 13002);
        }
        shootingBuffIdVersion = 1;
    }

    public static void GetData()
    {
        for (int i = 0; i < travelData.Length && i < GameAPP.unlocked.Length; i++)
        {
            GameAPP.unlocked[i] = travelData[i];
        }
    }

    public static void SaveData()
    {
        for (int i = 0; i < travelData.Length && i < GameAPP.unlocked.Length; i++)
        {
            travelData[i] = GameAPP.unlocked[i];
        }
    }

    public void AddDamage(PlantType thePlantType, float value)
    {
        Damage_plant[thePlantType] = (Damage_plant.TryGetValue(thePlantType, out float cur) ? cur : 0f) + value;
    }

    public void AddHealth(PlantType thePlantType, float value)
    {
        Health_plant[thePlantType] = (Health_plant.TryGetValue(thePlantType, out float cur) ? cur : 0f) + value;
    }

    public void AddSpeed(PlantType thePlantType, float value)
    {
        Speed_plant[thePlantType] = (Speed_plant.TryGetValue(thePlantType, out float cur) ? cur : 0f) + value;
    }

    public int GetBuffLevel(UltiBuff buff)
    {
        if (ultiBuffs_lv2 != null && ultiBuffs_lv2.Contains(buff)) return 2;
        if (ultiBuffs != null && ultiBuffs.Contains(buff)) return 1;
        return 0;
    }

    public float GetDamageMultiplier(PlantType plantType)
    {
        return Damage_plant != null && Damage_plant.TryGetValue(plantType, out float v) ? v : 0f;
    }

    public float GetHealthMultiplier(PlantType thePlantType)
    {
        return Health_plant != null && Health_plant.TryGetValue(thePlantType, out float v) ? v : 0f;
    }

    public float GetSpeed(PlantType plantType)
    {
        return Speed_plant != null && Speed_plant.TryGetValue(plantType, out float v) ? v : 0f;
    }

    public bool NeedShowInUI()
    {
        if ((unlockedPlants != null && unlockedPlants.Count > 0)
            || (advBuffs != null && advBuffs.Count > 0)
            || (ultiBuffs != null && ultiBuffs.Count > 0)
            || (travelDebuffs != null && travelDebuffs.Count > 0)
            || (investBuffs != null && investBuffs.Count > 0))
            return true;
        var b = Board.Instance;
        return b != null && (b.boardTag.enableTravelPlant || b.boardTag.enableAllTravelPlant || b.boardTag.enableTravelBuff);
    }

    public void Refresh()
    {
        extraRefreshCount--;
    }

    public void SetDamage(PlantType thePlantType, float value)
    {
        Damage_plant[thePlantType] = value;
    }
}
