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
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using UI;

public class HoverGardenConfig : ScriptableObject
{
    private static HoverGardenConfig instance;
    [Header("开局与回收")]
    [Min(1)]
    public int maximumSun;
    [Min(1)]
    public int baseHealth;
    public bool enableMowers;
    [Range(0, 1)]
    public float recycleRatio;
    [Min(0)]
    public float manualWorkSpeed;
    [Range(1, 9)]
    public int usableColumns;
    [Header("育种配方 工作秒与分类概率")]
    public float[] recipeWorkSeconds;
    public HoverGardenProductionChances[] productionChances;
    [Min(0.01f)]
    public float minimumAttackInterval;
    [Min(0.01f)]
    public float nutRepairWorkSeconds;
    [Range(0, 1)]
    public float nutRepairHealthRatio;
    [Header("仅本模式植物基础数值覆写 -1沿用原数据")]
    public List<HoverGardenPlantTuning> plantOverrides = new List<HoverGardenPlantTuning>();
    [Header("波次预算、队列与清波奖励")]
    [Min(1)]
    public int budgetBase;
    [Min(0)]
    public int budgetPerWave;
    [Min(1)]
    public int budgetQuadraticDivisor;
    [Min(1)]
    public int enemyCountBase;
    [Min(1)]
    public int enemyCountPerWave;
    [Min(1)]
    public int enemyCountQuadraticDivisor;
    [Min(0)]
    public float spawnSpread;
    [Min(1)]
    public int spawnsPerFrame;
    public ZombieType defaultZombie;
    [Min(1)]
    public int defaultZombieBudgetCost;
    public List<HoverGardenZombieRule> zombieRules = new List<HoverGardenZombieRule>();
    [Min(0)]
    public int waveRewardBase;
    [Min(0)]
    public int waveRewardStep;
    [Header("僵尸生命、攻击、速度及进家伤害")]
    public List<ZombieType> giantTypes = new List<ZombieType>();
    [Min(1)]
    public float normalHealthCap;
    [Min(1)]
    public float giantHealthCap;
    [Min(1)]
    public int normalAttackCap;
    [Min(1)]
    public int giantAttackCap;
    [Min(0)]
    public float zombieSpeedMultiplier;
    [Min(1)]
    public int normalBreachDamage;
    [Min(1)]
    public int giantBreachDamage;
    public List<HoverGardenZombieTuning> zombieOverrides = new List<HoverGardenZombieTuning>();
    [Header("应急与界面反馈")]
    [Min(0)]
    public int emergencyUses;
    [Min(1)]
    public int emergencySun;
    [Min(0)]
    public float emergencySpawnDelay;
    [Min(0.02f)]
    public float interfaceRefreshSeconds;
    [Min(0.02f)]
    public float plantBadgeRefreshSeconds;
    [Min(0)]
    public float noticeSeconds;
    [Header("原生阳光表现")]
    public SunType smallProductionSun;
    public SunType largeProductionSun;
    [Min(1)]
    public int largeSunThreshold;
    public float sunSpawnHeight;
    [Header("品质 木头 白银 黄金 钻石 棱彩")]
    public string[] qualityNames;
    public float[] damageMultipliers;
    public float[] healthMultipliers;
    public Color[] qualityColors;
    [Header("经济植物")]
    public int startingSun;
    public int[] sunPrices;
    public float[] sunCooldowns;
    public int[] sunAmounts;
    public float[] sunIntervals;
    public int[] nurseryPrices;
    public float[] nurseryCooldowns;
    public float[] nurseryEfficiencies;
    public float higherQualityChance;
    public int inventoryLimit;
    [Header("读卡器和花盆 低品质低于标准速度")]
    public int[] readerPrices;
    public float[] readerSpeeds;
    public int[] potPrices;
    public float[] potSpeeds;
    public float installationSeconds;
    public float focusDelay;
    [Header("咖啡 速度加成与品质独立")]
    public int[] coffeePrices;
    public float[] coffeeSpeeds;
    public float coffeeDuration;
    public float coffeeCooldown;
    public int simultaneousCoffee;
    [Header("胜利目标")]
    [Min(1)]
    [Tooltip("无尽波次中，当前持有的阳光达到目标即可领取奖杯")]
    public int victorySun;
    [Header("无尽波次流程")]
    public float firstWave;
    public float waveInterval;
    public int aliveLimit;
    [Header("僵尸强度 后期生命增长、前期低攻击")]
    public float zombieHealth;
    [Min(1)]
    public int healthGrowthStartWave;
    [Min(2)]
    public int healthGrowthEndWave;
    [Min(1)]
    public float maximumHealthGrowth;
    [Tooltip("仅在生命成长起始波之前削弱攻击；从起始波起恢复原生攻击力")]
    public float zombieAttackMultiplier;
    [Header("波次研究 每波一点，逐级花费")]
    public int[] researchCosts;
    [Min(0)]
    public float researchSunStep;
    [Min(0)]
    public float researchReaderStep;
    [Min(0)]
    public float researchPotStep;
    [Min(0)]
    public float researchCoffeeSeconds;
    [Min(0)]
    public float researchCoffeeStep;
    [Min(0)]
    public float researchDamageStep;
    [Min(0)]
    public float researchHoverStep;
    [Header("探索道具与机制")]
    [Min(0)]
    public float growthShovelPriceRatio;
    [Min(0)]
    public float growthShovelReturnRatio;
    [Range(0, 1)]
    public float sunPulseWorkRatio;
    [Min(0)]
    public float sunPulseCooldown;
    [Min(0)]
    public int stasisHourglassPrice;
    [Min(0)]
    public float stasisSeconds;
    [Min(0)]
    public float stasisCooldown;
    [Min(0)]
    public float harvestPriceOutputs;
    [Min(0)]
    public float harvestCooldown;
    [Range(0, 1)]
    public float selectiveBreedingChance;
    [Min(1)]
    public int nurseryOrderInterval;
    [Min(0)]
    public float copyScrollPriceRatio;
    [Min(0)]
    public float copyScrollCooldown;
    [Min(0)]
    public float healingRainPriceRatio;
    [Range(0, 1)]
    public float healingRainRatio;
    [Min(0)]
    public float healingRainCooldown;

    public int EmergencyAmount
    {
        get
        {
            int sun0 = sunPrices != null && sunPrices.Length > 0 ? sunPrices[0] : 50;
            return Math.Max(emergencySun, sun0);
        }
    }
    public static HoverGardenConfig Instance
    {
        get
        {
            if (instance == null)
                instance = Resources.Load<HoverGardenConfig>("data/HoverGardenConfig");
            if (instance == null)
            {
                instance = ScriptableObject.CreateInstance<HoverGardenConfig>();
                instance.OnValidate();
            }
            return instance;
        }
    }

    public HoverGardenConfig()
    {
    }
    public float Cooldown(HoverGardenKind kind, int quality)
    {
        if (kind == HoverGardenKind.Combat) return 0f;
        var arr = kind == HoverGardenKind.Sun ? sunCooldowns : nurseryCooldowns;
        if (arr == null || arr.Length == 0) return 5f;
        int idx = Mathf.Clamp(quality - 1, 0, Math.Min(4, arr.Length - 1));
        return arr[idx];
    }
    private static T[] Five<T>(T[] values, T[] defaults)
    {
        if (values != null && values.Length == 5) return values;
        var res = new T[5];
        if (defaults != null) Array.Copy(defaults, res, Math.Min(5, defaults.Length));
        if (values != null) Array.Copy(values, res, Math.Min(5, values.Length));
        return res;
    }
    public float HealthGrowth(int wave)
    {
        if (wave <= healthGrowthStartWave) return 1f;
        int span = Mathf.Max(1, healthGrowthEndWave - healthGrowthStartWave);
        float t = Mathf.Clamp01((float)(wave - healthGrowthStartWave) / span);
        return Mathf.Lerp(1f, Mathf.Max(1f, maximumHealthGrowth), t);
    }
    private void OnValidate()
    {
        if (maximumSun <= 0) maximumSun = 99990;
        if (baseHealth <= 0) baseHealth = 5;
        if (usableColumns <= 0) usableColumns = 9;
        if (victorySun <= 0) victorySun = 10000;
        ValidateProgression();
    }
    public int Price(HoverGardenKind kind, int quality)
    {
        int idx = Mathf.Clamp(quality - 1, 0, 4);
        var arr = kind == HoverGardenKind.Sun ? sunPrices : (kind == HoverGardenKind.Nursery ? nurseryPrices : null);
        if (arr != null && idx < arr.Length && arr[idx] > 0) return arr[idx];
        return Mathf.Max(25, (idx + 1) * 50);
    }
    public string ProductionDescription(int quality)
    {
        int idx = Mathf.Clamp(quality - 1, 0, 4);
        if (productionChances == null || idx >= productionChances.Length || productionChances[idx] == null)
            return string.Empty;
        Vector4 v = productionChances[idx].Weights;
        float sum = v.x + v.y + v.z + v.w;
        if (sum <= 0.0001f) return string.Empty;
        string[] labels = new[] { "基础", "融合", "超级", "究极" };
        var parts = new List<string>();
        for (int i = 0; i < 4; i++)
        {
            float c = v[i] / sum;
            if (c > 0.001f) parts.Add(string.Format("{0}{1:0}%", labels[i], c * 100f));
        }
        return string.Join(" / ", parts);
    }
    public string QualityName(int quality)
    {
        var names = qualityNames != null && qualityNames.Length > 0 ? qualityNames : new[] { "木头", "白银", "黄金", "钻石", "棱彩" };
        return names[Mathf.Clamp(quality - 1, 0, names.Length - 1)];
    }
    public float RecipeWork(int recipe)
    {
        if (recipeWorkSeconds != null && recipe >= 0 && recipe < recipeWorkSeconds.Length && recipeWorkSeconds[recipe] > 0f)
            return Mathf.Max(0.05f, recipeWorkSeconds[recipe]);
        return 5f;
    }
    public int Refund(int price)
    {
        return Mathf.RoundToInt(price * Mathf.Clamp01(recycleRatio));
    }
    public int RollPlantClass(int nurseryQuality)
    {
        int index = Mathf.Clamp(nurseryQuality - 1, 0, 4);
        var chances = productionChances != null && index < productionChances.Length
            ? productionChances[index] : null;
        if (chances == null) return 0;

        Vector4 weights = chances.Weights;
        float total = 0f;
        for (int i = 0; i < 4; i++)
            total += Mathf.Max(0f, weights[i]);
        if (total <= 0f) return 0;

        float roll = UnityEngine.Random.value * total;
        int lastPositive = 0;
        for (int i = 0; i < 4; i++)
        {
            float weight = Mathf.Max(0f, weights[i]);
            if (weight == 0f) continue;
            lastPositive = i;
            roll -= weight;
            if (roll < 0f) return i;
        }
        return lastPositive;
    }
    public int RollQuality(int nurseryQuality)
    {
        int q = Mathf.Clamp(nurseryQuality, 1, 5);
        if (q < 5 && UnityEngine.Random.value < higherQualityChance)
            return q + 1;
        return q;
    }
    public float SpecialToolCooldown(HoverGardenTool tool)
    {
        switch (tool)
        {
            case HoverGardenTool.SunPulse: return sunPulseCooldown;
            case HoverGardenTool.StasisHourglass: return stasisCooldown;
            case HoverGardenTool.HarvestFestival: return harvestCooldown;
            case HoverGardenTool.CopyScroll: return copyScrollCooldown;
            case HoverGardenTool.HealingRain: return healingRainCooldown;
            default: return 0f;
        }
    }
    public int SpecialToolPrice(HoverGardenTool tool, int quality)
    {
        return Mathf.Max(25, (quality + 1) * 40);
    }
    private static float[] ThreeRecipes(float[] values)
    {
        var res = new[] { 5f, 10f, 15f };
        if (values != null) Array.Copy(values, res, Math.Min(3, values.Length));
        for (int i = 0; i < res.Length; i++)
            if (res[i] < 0.05f) res[i] = 0.05f;
        return res;
    }
    private void ValidateProgression()
    {
        qualityNames = Five(qualityNames, new[] { "木头", "白银", "黄金", "钻石", "棱彩" });
        damageMultipliers = Five(damageMultipliers, new[] { 1f, 1.25f, 1.5f, 2f, 3f });
        healthMultipliers = Five(healthMultipliers, new[] { 1f, 1.25f, 1.5f, 2f, 3f });
        recipeWorkSeconds = ThreeRecipes(recipeWorkSeconds);
        sunPrices = Five(sunPrices, new[] { 50, 100, 200, 350, 500 });
        sunCooldowns = Five(sunCooldowns, new[] { 5f, 5f, 6f, 7f, 8f });
        sunIntervals = Five(sunIntervals, new[] { 5f, 4.5f, 4f, 3.5f, 3f });
        sunAmounts = Five(sunAmounts, new[] { 25, 50, 75, 100, 150 });
        nurseryPrices = Five(nurseryPrices, new[] { 100, 200, 350, 500, 800 });
        nurseryCooldowns = Five(nurseryCooldowns, new[] { 8f, 8f, 9f, 10f, 12f });
        nurseryEfficiencies = Five(nurseryEfficiencies, new[] { 1f, 1.15f, 1.3f, 1.5f, 1.75f });
        readerPrices = Five(readerPrices, new[] { 50, 100, 200, 350, 500 });
        readerSpeeds = Five(readerSpeeds, new[] { 0.8f, 1f, 1.25f, 1.5f, 2f });
        potPrices = Five(potPrices, new[] { 50, 100, 200, 350, 500 });
        potSpeeds = Five(potSpeeds, new[] { 0f, 0.25f, 0.5f, 0.8f, 1.2f });
        coffeePrices = Five(coffeePrices, new[] { 50, 100, 200, 350, 500 });
        coffeeSpeeds = Five(coffeeSpeeds, new[] { 0.25f, 0.5f, 0.8f, 1.2f, 1.8f });
        if (recycleRatio <= 0f) recycleRatio = 0.5f;
        if (emergencySun <= 0) emergencySun = 100;
        if (firstWave <= 0f) firstWave = 15f;
        if (waveInterval <= 0f) waveInterval = 20f;
        if (budgetBase <= 0) budgetBase = 5;
        if (budgetQuadraticDivisor <= 0) budgetQuadraticDivisor = 2;
        if (enemyCountBase <= 0) enemyCountBase = 3;
        if (enemyCountPerWave <= 0) enemyCountPerWave = 2;
        if (enemyCountQuadraticDivisor <= 0) enemyCountQuadraticDivisor = 3;
        if (minimumAttackInterval <= 0f) minimumAttackInterval = 0.15f;
        if (nutRepairWorkSeconds <= 0f) nutRepairWorkSeconds = 5f;
        if (nutRepairHealthRatio <= 0f) nutRepairHealthRatio = 0.1f;
    }
    public int WaveBudget(int wave)
    {
        int qd = Mathf.Max(1, budgetQuadraticDivisor);
        return Mathf.Max(1, budgetBase + wave * budgetPerWave + (wave * wave) / qd);
    }
    public int WaveEnemyCount(int wave)
    {
        int qd = Mathf.Max(1, enemyCountQuadraticDivisor);
        return Mathf.Max(1, enemyCountBase + wave * enemyCountPerWave + (wave * wave) / qd);
    }
    public int WaveReward(int wave)
    {
        return Math.Max(0, waveRewardBase + wave * waveRewardStep);
    }
    public float WaveTime(int wave)
    {
        return firstWave + wave * waveInterval;
    }
}
