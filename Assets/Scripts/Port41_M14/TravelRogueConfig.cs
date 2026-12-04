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

public class TravelRogueConfig : ScriptableObject
{
    public const int maxCardQuality = 6;
    private static TravelRogueConfig instance;
    private readonly Dictionary<TravelRogueEquipmentId, TravelRogueEquipmentData> derivedEquipment = new Dictionary<TravelRogueEquipmentId, TravelRogueEquipmentData>();
    [Header("流程")]
    [InspectorName("大关数量")]
    [Range(1, 5)]
    public int stageCount;
    [InspectorName("首大关节点顺序")]
    [Tooltip("1=奖励关，2=战斗关，3=补给，4=遭遇关，5=首领关。按字符串顺序推进。")]
    public string firstStage;
    [InspectorName("后续大关节点顺序")]
    [Tooltip("第二大关开始重复使用的节点顺序。1=奖励，2=战斗，3=补给，4=遭遇，5=首领。")]
    public string laterStage;
    [InspectorName("战斗地图")]
    public SceneType scene;
    [InspectorName("奖励关波数")]
    public int rewardWaves;
    [InspectorName("战斗关波数")]
    public int battleWaves;
    [InspectorName("遭遇关波数")]
    public int encounterWaves;
    [InspectorName("首领关波数")]
    public int bossWaves;
    [InspectorName("常规出怪间隔（游戏秒）")]
    public float waveInterval;
    [InspectorName("最快出怪间隔（游戏秒）")]
    public float minimumWaveInterval;
    [InspectorName("开局首波等待（游戏秒）")]
    public float openingWaveDelay;
    [InspectorName("后续轮首波等待（游戏秒）")]
    public float firstWaveDelay;
    [InspectorName("换轮提示时长（真实秒）")]
    public float intermissionDelay;
    [InspectorName("初始阳光")]
    public int startingSun;
    [InspectorName("初始积分")]
    public int startingPoints;
    [Header("进家扣血")]
    [InspectorName("初始生命值")]
    [Min(1)]
    public int startingHealth;
    [InspectorName("每大关基础扣血")]
    [Min(1)]
    [Tooltip("基础扣血x=此数值×当前大关，默认依次为5、10、15。另按本轮已出波次比例追加1～x+5点；遭遇或首领关不足一半再追加x+5点。")]
    public int homeDamagePerStage;
    [Header("经济")]
    [InspectorName("过关基础积分")]
    public int clearPoints;
    [InspectorName("首领关额外积分")]
    public int bossClearBonus;
    [InspectorName("连胜档位门槛")]
    [Tooltip("与连胜奖励数组逐项对应，例如2、4、6连胜。")]
    public int[] streakThresholds;
    [InspectorName("各档连胜奖励积分")]
    [Tooltip("与连胜门槛数组逐项对应，单位为积分。")]
    public int[] streakRewards;
    [InspectorName("每档利息所需积分")]
    public int interestThreshold;
    [InspectorName("每档利息奖励积分")]
    public int interestPerTier;
    [InspectorName("利息上限积分")]
    public int interestCap;
    [InspectorName("商店刷新积分")]
    public int refreshCost;
    [InspectorName("商店升级基础积分")]
    public int shopUpgradeCost;
    [InspectorName("逐级追加升级积分")]
    public int shopUpgradeStep;
    [InspectorName("卡牌出售返还比例")]
    [Range(0, 1)]
    public float sellRatio;
    [InspectorName("各植物类别基础价格")]
    [Tooltip("顺序：基础、融合、超级、究极；单位为积分。")]
    public int[] groupPrices;
    [InspectorName("1级商店已有植物定向概率")]
    [Range(0, 1)]
    [Tooltip("每个商品独立判定；命中时从出战卡槽和备战席已有植物种类中等概率抽取，未命中沿用普通池。1～9级线性插值。")]
    public float ownedPlantChanceAtLevel1;
    [InspectorName("9级商店已有植物定向概率")]
    [Range(0, 1)]
    public float ownedPlantChanceAtLevel9;
    [InspectorName("各商店等级植物类别权重")]
    [Tooltip("列表依次对应商店1～9级，每项为基础、融合、超级、究极；与大关无关，超出配置长度沿用最后一项。")]
    public List<TravelRogueGroupWeights> plantTypeWeights = new List<TravelRogueGroupWeights>();
    [InspectorName("各商店等级品质权重")]
    [Tooltip("列表按商店1～9级使用。每行依次为木头、白银、黄金、钻石的百分比，总和100；支持小数。")]
    public List<TravelRogueQualityWeights> shopQualityWeights = new List<TravelRogueQualityWeights>();
    [Header("品质：索引0为木头，索引4为棱彩，索引5为至尊红卡")]
    [InspectorName("各品质独立伤害倍率")]
    [Tooltip("顺序：木头、白银、黄金、钻石、棱彩、至尊红卡。1代表无额外伤害加成。")]
    public float[] damageMultipliers;
    [InspectorName("各品质生命倍率")]
    [Tooltip("顺序：木头、白银、黄金、钻石、棱彩、至尊红卡。红卡生命沿用棱彩。")]
    public float[] healthMultipliers;
    [InspectorName("各品质额外攻速加成")]
    [Tooltip("顺序：木头、白银、黄金、钻石、棱彩、至尊红卡。0代表无额外加成；红卡总攻速为棱彩的2倍。")]
    public float[] speedBonuses;
    [InspectorName("各品质卡牌冷却缩减")]
    [Tooltip("顺序：木头、白银、黄金、钻石、棱彩、至尊红卡。红卡冷却时间减少99%。")]
    public float[] cooldownReductions;
    [InspectorName("各品质阳光消耗倍率")]
    [Tooltip("顺序：木头100%、白银300%、黄金600%、钻石1200%、棱彩2400%、至尊红卡0%。")]
    public float[] sunCostMultipliers;
    [Header("出怪路线（诸神进化）")]
    [InspectorName("随机出怪候选路线")]
    [Tooltip("每个战斗节点随机选择一条路线并保存。Default普通、Machine机械、Animal动物、Pea豌豆、Snow冰雪、Air空军；Random为六路线随机。")]
    public RandomZombieType[] spawnRoutes;
    [InspectorName("诸神出怪池档位间隔")]
    [Min(1)]
    [Tooltip("诸神类型池内部的档位间隔。实际升级按升满目标大关的总波数平滑分配，不是每隔这些实际波数升级。")]
    public int spawnWavesPerTier;
    [InspectorName("僵尸升满目标大关")]
    [Min(1)]
    [Tooltip("默认在第三大关最后一波达到最高出怪档位。奖励波计入进度，补给不计；之后保持最高档。")]
    public int spawnMaxStage;
    [InspectorName("飞行路线最早出现大关")]
    [Min(2)]
    [Tooltip("飞行路线及飞行僵尸至少第二大关开放。数值大于2时继续延后。")]
    public int airRouteStartStage;
    [InspectorName("远程路线最早出现大关")]
    [Min(2)]
    [Tooltip("豌豆射手等远程路线至少第二大关开放，同时限制其他路线中的远程射手。")]
    public int rangedRouteStartStage;
    [Header("僵尸与礼盒")]
    [InspectorName("每轮僵尸生命成长")]
    public float healthPerRound;
    [InspectorName("每大关额外僵尸生命成长")]
    public float healthPerStage;
    [InspectorName("每大关额外僵尸速度成长")]
    public float speedPerStage;
    [InspectorName("基础血量倍率")]
    public float basicHealthMultiplier;
    [InspectorName("奖励关礼盒掉落概率")]
    [Range(0, 1)]
    public float giftChance;
    [Header("礼盒：依次为木头、白银、黄金、钻石")]
    [InspectorName("礼盒品质掉落权重")]
    [Tooltip("顺序：木头、白银、黄金、钻石。按权重抽取，不要求相加等于100。")]
    public int[] giftQualityWeights;
    [InspectorName("第二大关礼盒品质权重")]
    [Tooltip("顺序：木头、白银、黄金、钻石；奖励关使用对应大关的权重。")]
    public int[] secondStageGiftQualityWeights;
    [InspectorName("第三及以后大关礼盒品质权重")]
    public int[] laterStageGiftQualityWeights;
    [InspectorName("礼盒互斥奖励表")]
    [Tooltip("顺序：木头、白银、黄金、钻石。每盒只抽取一项，积分为固定值，不乘大关。")]
    public List<TravelRogueGiftRewardTable> giftRewards = new List<TravelRogueGiftRewardTable>();
    [InspectorName("各大关领袖数量")]
    [Tooltip("第一至第五大关从领袖分类中随机抽取的数量，同一关不重复抽取。")]
    public int[] bossCounts;
    [InspectorName("各大关首领生命倍率")]
    [Tooltip("按第一至第五大关配置，作用于Boss关中所有领袖的额外生命倍率。")]
    public float[] bossHealthMultipliers;
    [Header("六种装备")]
    [InspectorName("装备配置")]
    public List<TravelRogueEquipmentData> equipment = new List<TravelRogueEquipmentData>();

    public static TravelRogueConfig Instance
    {
        get
        {
            if (instance == null)
            {
                instance = Resources.Load<TravelRogueConfig>("data/TravelRogueConfig");
                if (instance == null)
                    instance = Resources.Load<TravelRogueConfig>("data/TravelRogueConfig");
            }
            if (instance == null)
            {
                instance = ScriptableObject.CreateInstance<TravelRogueConfig>();
                instance.EnsureDefaults();
            }
            return instance;
        }
    }

    public TravelRogueConfig()
    {
        EnsureDefaults();
    }
    public int BossCount(int stage, TravelRogueDifficulty difficulty)
    {
        if (difficulty == TravelRogueDifficulty.Hard)
            return Mathf.Clamp(stage * 2 - 1, 1, 5);
        if (bossCounts != null && bossCounts.Length > 0)
        {
            int idx = Mathf.Clamp(stage - 1, 0, bossCounts.Length - 1);
            return Mathf.Max(1, bossCounts[idx]);
        }
        return Mathf.Clamp(stage, 1, 5);
    }
    public List<TravelRogueNode> BuildRoute(int count)
    {
        var route = new List<TravelRogueNode>();
        int stages = Mathf.Clamp(count, 1, 5);
        string first = string.IsNullOrEmpty(firstStage) ? "12142" : firstStage;
        string later = string.IsNullOrEmpty(laterStage) ? "23245" : laterStage;
        for (int s = 0; s < stages; s++)
        {
            string pattern = s == 0 ? first : later;
            for (int i = 0; i < pattern.Length; i++)
            {
                int val = pattern[i] - '0';
                if (val >= 1 && val <= 5)
                    route.Add((TravelRogueNode)val);
            }
        }
        if (route.Count == 0)
            route.Add(TravelRogueNode.Battle);
        return route;
    }
    public float CardCooldownMultiplier(TravelRogueCardData card)
    {
        if (card == null) return 1f;
        if (TravelRogueManager.IsLevel && TravelRogueManager.Run != null &&
            !string.IsNullOrEmpty(TravelRogueManager.Run.AvailableCardEquipmentUse(card, TravelRogueEquipmentId.ChargedBatteryII)))
            return 0f;

        float mult = CooldownMultiplier(card.quality);
        if (card.equipment != null)
        {
            for (int i = 0; i < card.equipment.Count; i++)
            {
                var eqId = card.equipment[i];
                var data = Equipment(eqId);
                if (data == null) continue;
                string src = (card.equipmentSources != null && i < card.equipmentSources.Count) ? card.equipmentSources[i] : null;
                float scale = (TravelRogueManager.IsLevel && TravelRogueManager.Instance != null)
                    ? TravelRogueManager.Instance.PrismaticEquipmentScale(eqId, src)
                    : 1f;
                mult *= EquipmentReductionMultiplier(data.cooldownReduction, scale);
                if (eqId == TravelRogueEquipmentId.ElectromagneticBlade)
                    mult *= Mathf.Max(0.05f, 1f - 0.08f * Mathf.Clamp(card.quality, 1, maxCardQuality) * scale);
                else if (eqId == TravelRogueEquipmentId.NuclearBattery)
                    mult *= Mathf.Pow(0.5f, scale);
                else if (eqId == TravelRogueEquipmentId.SolarBattery)
                    mult *= Mathf.Max(0.05f, 1f - 0.3f * scale);
            }
        }
        if (TravelRogueManager.IsLevel)
        {
            if (TravelRogueManager.Run != null)
                mult *= TravelRogueManager.Run.CardEquipmentAuraMultiplier(TravelRogueEquipmentId.ChargedBatteryII);
            if (TravelRogueManager.Instance != null)
                mult *= TravelRogueManager.Instance.InvestmentCooldownMultiplier();
        }
        return Mathf.Clamp01(mult);
    }
    public int CardPrice(TravelRoguePlantGroup group, int quality)
    {
        int q = Mathf.Clamp(quality, 1, maxCardQuality);
        int mult = 1;
        for (int i = 1; i < q; i++) mult *= 3;
        int g = (int)group;
        int basePrice = (groupPrices != null && g >= 0 && g < groupPrices.Length) ? groupPrices[g] : 100 * (g + 1);
        return Mathf.Max(0, mult * basePrice);
    }
    public int CardSunCost(TravelRogueCardData card)
    {
        if (card == null) return 0;
        if (TravelRogueManager.IsLevel && TravelRogueManager.Run != null &&
            !string.IsNullOrEmpty(TravelRogueManager.Run.AvailableCardEquipmentUse(card, TravelRogueEquipmentId.MiniSunII)))
            return 0;

        var pdata = PlantDataManager.GetPlantData((int)card.plant);
        float sun = pdata.plantHealth > 0f ? pdata.cardPrice : 100f;
        if (sunCostMultipliers != null && sunCostMultipliers.Length > 0)
        {
            int idx = Mathf.Clamp(card.quality - 1, 0, sunCostMultipliers.Length - 1);
            sun *= sunCostMultipliers[idx];
        }
        if (card.equipment != null)
        {
            for (int i = 0; i < card.equipment.Count; i++)
            {
                var eqId = card.equipment[i];
                var data = Equipment(eqId);
                if (data == null) continue;
                string src = (card.equipmentSources != null && i < card.equipmentSources.Count) ? card.equipmentSources[i] : null;
                float scale = (TravelRogueManager.IsLevel && TravelRogueManager.Instance != null)
                    ? TravelRogueManager.Instance.PrismaticEquipmentScale(eqId, src)
                    : 1f;
                sun *= EquipmentReductionMultiplier(data.sunCostReduction, scale);
                if (eqId == TravelRogueEquipmentId.SolarBattery)
                    sun *= 1.3f;
            }
        }
        if (TravelRogueManager.IsLevel && TravelRogueManager.Run != null)
            sun *= TravelRogueManager.Run.CardEquipmentAuraMultiplier(TravelRogueEquipmentId.MiniSunII);
        return Mathf.Max(0, Mathf.RoundToInt(sun));
    }
    public float CooldownMultiplier(int quality)
    {
        if (cooldownReductions == null || cooldownReductions.Length == 0) return 1f;
        int idx = Mathf.Clamp(quality - 1, 0, cooldownReductions.Length - 1);
        return Mathf.Max(0.05f, 1f - Mathf.Clamp01(cooldownReductions[idx]));
    }
    public static float DifficultyHealthMultiplier(TravelRogueDifficulty difficulty)
    {
        switch (difficulty)
        {
            case TravelRogueDifficulty.Normal: return 2f;
            case TravelRogueDifficulty.Hard: return 4f;
            default: return 1f;
        }
    }
    public static string DifficultyName(TravelRogueDifficulty difficulty)
    {
        switch (difficulty)
        {
            case TravelRogueDifficulty.Normal: return "普通";
            case TravelRogueDifficulty.Hard: return "困难";
            default: return "简单";
        }
    }
    public static float EncounterHealthMultiplier(int difficulty)
    {
        int clamped = Mathf.Clamp(difficulty, 1, 4);
        return Mathf.Pow(2f, clamped - 1);
    }
    public TravelRogueEquipmentData Equipment(TravelRogueEquipmentId id)
    {
        if (id == TravelRogueEquipmentId.None) return null;
        EnsureDefaults();
        if (equipment != null)
        {
            for (int i = 0; i < equipment.Count; i++)
            {
                if (equipment[i] != null && equipment[i].id == id)
                    return equipment[i];
            }
        }
        if (derivedEquipment.TryGetValue(id, out var cached))
            return cached;
        var recipe = TravelRogueEquipmentCatalog.Find(id);
        if (recipe == null) return null;
        var built = TravelRogueEquipmentCatalog.Build(this, id, Equipment(recipe.first), Equipment(recipe.second));
        if (built != null)
            derivedEquipment[id] = built;
        return built;
    }
    public static IEnumerable<TravelRogueEquipmentId> EquipmentParts(TravelRogueEquipmentId id)
    {
        var recipe = TravelRogueEquipmentCatalog.Find(id);
        if (recipe != null)
            return new[] { recipe.first, recipe.second };
        if (id >= TravelRogueEquipmentId.TacticalKnife && id <= TravelRogueEquipmentId.SolarBattery)
            return new[] { id };
        return Array.Empty<TravelRogueEquipmentId>();
    }
    public static float EquipmentReductionMultiplier(float reduction, float scale = 1f)
    {
        float baseMul = Mathf.Clamp01(1f - Mathf.Clamp01(reduction));
        return Mathf.Pow(baseMul, Mathf.Max(0f, scale));
    }
    public float FirstWaveDelay(int nodeIndex)
    {
        return nodeIndex == 0 ? (openingWaveDelay > 0f ? openingWaveDelay : 6f) : (firstWaveDelay > 0f ? firstWaveDelay : 12f);
    }
    public int HomeEntryDamage(int nodeIndex, int wave, int count, TravelRogueDifficulty difficulty)
    {
        var route = BuildRoute(count);
        int idx = Mathf.Clamp(nodeIndex, 0, route.Count - 1);
        var node = route[idx];
        int totalWaves = Mathf.Max(1, Waves(node, difficulty));
        int clampedWave = Mathf.Clamp(wave, 0, totalWaves);
        int stage = StageAt(idx);
        int baseDmg = Mathf.Max(1, homeDamagePerStage) * stage;
        int rem = totalWaves - clampedWave;
        int val = ((baseDmg + 4) * rem - 1 + totalWaves) / totalWaves;
        if ((node == TravelRogueNode.Encounter || node == TravelRogueNode.Boss) && clampedWave * 2 < totalWaves)
            baseDmg = baseDmg * 2 + 5;
        return Mathf.Max(1, val + 1 + baseDmg);
    }
    public int InterestPoints(float balance) => InterestPoints(balance, interestCap);
    internal int InterestPoints(float balance, int cap)
    {
        if (balance <= 0f) return 0;
        int threshold = Mathf.Max(1, interestThreshold);
        int tiers = Mathf.FloorToInt(balance / threshold);
        long raw = (long)Mathf.Max(0, tiers) * Mathf.Max(0, interestPerTier);
        return (int)Math.Min(cap > 0 ? cap : int.MaxValue, raw);
    }
    public int[] PlantGroupWeights(int shopLevel)
    {
        if (plantTypeWeights != null && plantTypeWeights.Count > 0)
        {
            int idx = Mathf.Clamp(shopLevel - 1, 0, plantTypeWeights.Count - 1);
            var vals = plantTypeWeights[idx]?.Values;
            if (vals != null && vals.Length == 4) return vals;
        }
        return new[] { 70, 20, 8, 2 };
    }
    public static string QualityName(int quality)
    {
        switch (Mathf.Clamp(quality, 1, maxCardQuality))
        {
            case 1: return "木头";
            case 2: return "白银";
            case 3: return "黄金";
            case 4: return "钻石";
            case 5: return "棱彩";
            case 6: return "至尊红卡";
            default: return "木头";
        }
    }
    public TravelRogueEquipmentId RandomBasicEquipment()
    {
        EnsureDefaults();
        var basics = equipment?.Where(e => e != null && e.basic).ToList();
        if (basics != null && basics.Count > 0)
            return basics[UnityEngine.Random.Range(0, basics.Count)].id;
        return (TravelRogueEquipmentId)UnityEngine.Random.Range(1, 7);
    }
    public TravelRogueEquipmentId RandomEquipment()
    {
        EnsureDefaults();
        var available = equipment?.Where(e => e != null && e.id != TravelRogueEquipmentId.None).ToList();
        if (available != null && available.Count > 0)
            return available[UnityEngine.Random.Range(0, available.Count)].id;
        return (TravelRogueEquipmentId)UnityEngine.Random.Range(1, 7);
    }
    public TravelRogueEquipmentId RandomOtherEquipment(TravelRogueEquipmentId id)
    {
        EnsureDefaults();
        var pool = new List<TravelRogueEquipmentId>();
        if (equipment != null)
        {
            foreach (var e in equipment)
                if (e != null && e.id != TravelRogueEquipmentId.None && e.id != id && !pool.Contains(e.id))
                    pool.Add(e.id);
        }
        for (int i = 7; i <= 27; i++)
        {
            var eid = (TravelRogueEquipmentId)i;
            if (eid != id && !pool.Contains(eid)) pool.Add(eid);
        }
        if (pool.Count == 0) return TravelRogueEquipmentId.None;
        return pool[UnityEngine.Random.Range(0, pool.Count)];
    }
    public int[] RewardGiftQualityWeights(int stage)
    {
        if (stage >= 3) return laterStageGiftQualityWeights ?? new[] { 20, 30, 30, 15, 5 };
        if (stage == 2) return secondStageGiftQualityWeights ?? new[] { 40, 35, 20, 5, 0 };
        return giftQualityWeights ?? new[] { 65, 25, 10, 0, 0 };
    }
    public TravelRogueGiftRewardData RollGiftReward(int quality)
    {
        if (giftRewards != null && giftRewards.Count > 0)
        {
            int idx = Mathf.Clamp(quality - 1, 0, giftRewards.Count - 1);
            var list = giftRewards[idx]?.rewards;
            if (list != null && list.Count > 0)
            {
                var candidates = list.Where(r => r != null && r.weight > 0).ToList();
                int picked = WeightedIndex(candidates.Select(r => r.weight).ToList());
                if (picked >= 0) return candidates[picked];
            }
        }
        int pts = 150 * Mathf.Max(1, quality);
        return new TravelRogueGiftRewardData
        {
            weight = 1,
            kind = TravelRogueGiftRewardKind.Points,
            amount = pts,
            maxAmount = pts,
            quality = Mathf.Clamp(quality, 1, 5),
            item = TravelRogueEquipmentId.BasicEquipmentBox
        };
    }
    public int RoundInStage(int index)
    {
        string first = string.IsNullOrEmpty(firstStage) ? "12142" : firstStage;
        if (index < first.Length) return Mathf.Max(0, index);
        string later = string.IsNullOrEmpty(laterStage) ? "23245" : laterStage;
        int len = Mathf.Max(1, later.Length);
        return (index - first.Length) % len;
    }
    public float ShopOwnedPlantChance(int shopLevel)
    {
        float t = Mathf.Clamp01((Mathf.Clamp(shopLevel, 1, 9) - 1) / 8f);
        return Mathf.Lerp(Mathf.Clamp01(ownedPlantChanceAtLevel1), Mathf.Clamp01(ownedPlantChanceAtLevel9), t);
    }
    public float[] ShopQualityWeights(int shopLevel)
    {
        if (shopQualityWeights != null && shopQualityWeights.Count > 0)
        {
            int idx = Mathf.Clamp(shopLevel - 1, 0, shopQualityWeights.Count - 1);
            var w = shopQualityWeights[idx]?.weights;
            if (w != null && w.Length > 0) return w;
        }
        return new[] { 0.7f, 0.25f, 0.05f, 0f };
    }
    public int SpawnProgress(int nodeIndex, int wave, int count, TravelRogueDifficulty difficulty)
    {
        var route = BuildRoute(count);
        int clamped = Mathf.Clamp(nodeIndex, 0, route.Count - 1);
        int sum = 0;
        for (int i = 0; i < clamped; i++)
            sum += Mathf.Max(0, Waves(route[i], difficulty));
        int currentWaves = Mathf.Max(0, Waves(route[clamped], difficulty));
        return sum + Mathf.Clamp(wave, 0, currentWaves);
    }
    public List<RandomZombieType> SpawnRoutesForStage(int stage)
    {
        var result = new List<RandomZombieType>();
        if (spawnRoutes != null)
        {
            foreach (var r in spawnRoutes)
                if (SpawnRouteUnlocked(r, stage) && !result.Contains(r))
                    result.Add(r);
        }
        if (result.Count == 0) result.Add(RandomZombieType.Default);
        return result;
    }
    public bool SpawnRouteUnlocked(RandomZombieType route, int stage)
    {
        if (!Enum.IsDefined(typeof(RandomZombieType), route)) return false;
        if (route == RandomZombieType.Random) return false;
        if (route == RandomZombieType.Air) return stage >= Mathf.Max(2, airRouteStartStage);
        if (route == RandomZombieType.Pea) return true;
        return stage >= 1;
    }
    public int SpawnUpgradeWaves(int count, TravelRogueDifficulty difficulty)
    {
        int stages = Mathf.Clamp(count, 1, 5);
        int maxS = Mathf.Clamp(spawnMaxStage, 1, stages);
        var route = BuildRoute(stages);
        int total = 0;
        for (int i = 0; i < route.Count; i++)
        {
            if (StageAt(i) > maxS) continue;
            total += Mathf.Max(0, Waves(route[i], difficulty));
        }
        return Mathf.Max(1, total);
    }
    public int StageAt(int index)
    {
        string first = string.IsNullOrEmpty(firstStage) ? "12142" : firstStage;
        if (index < first.Length) return 1;
        string later = string.IsNullOrEmpty(laterStage) ? "23245" : laterStage;
        int len = Mathf.Max(1, later.Length);
        return (index - first.Length) / len + 2;
    }
    public int StreakPoints(int wins)
    {
        if (streakThresholds == null || streakRewards == null) return 0;
        int n = Mathf.Min(streakThresholds.Length, streakRewards.Length);
        int best = 0;
        for (int i = 0; i < n; i++)
        {
            if (wins >= streakThresholds[i] && streakRewards[i] > best)
                best = streakRewards[i];
        }
        return best;
    }
    public int Waves(TravelRogueNode node, TravelRogueDifficulty difficulty)
    {
        switch (node)
        {
            case TravelRogueNode.Reward: return Mathf.Max(1, rewardWaves);
            case TravelRogueNode.Battle: return Mathf.Max(1, battleWaves);
            case TravelRogueNode.Supply: return 0;
            case TravelRogueNode.Encounter: return Mathf.Max(1, encounterWaves);
            case TravelRogueNode.Boss: return Mathf.Max(1, bossWaves);
            default: return 20;
        }
    }
    public static int WeightedIndex(IList<int> weights)
    {
        if (weights == null || weights.Count == 0) return -1;
        long total = 0;
        for (int i = 0; i < weights.Count; i++)
            if (weights[i] > 0) total += weights[i];
        if (total <= 0) return 0;
        float roll = UnityEngine.Random.value * total;
        float acc = 0f;
        for (int i = 0; i < weights.Count; i++)
        {
            if (weights[i] <= 0) continue;
            acc += weights[i];
            if (roll <= acc) return i;
        }
        return weights.Count - 1;
    }
    public static int WeightedIndex(IList<float> weights)
    {
        if (weights == null || weights.Count == 0) return -1;
        double total = 0;
        for (int i = 0; i < weights.Count; i++)
            if (weights[i] > 0f) total += weights[i];
        if (total <= 0.0) return 0;
        double roll = UnityEngine.Random.value * total;
        double acc = 0.0;
        for (int i = 0; i < weights.Count; i++)
        {
            if (weights[i] <= 0f) continue;
            acc += weights[i];
            if (roll <= acc) return i;
        }
        return weights.Count - 1;
    }

    private void EnsureDefaults()
    {
        if (stageCount <= 0) stageCount = 3;
        if (string.IsNullOrEmpty(firstStage)) firstStage = "12142";
        if (string.IsNullOrEmpty(laterStage)) laterStage = "23245";
        if (rewardWaves <= 0) rewardWaves = 3;
        if (battleWaves <= 0) battleWaves = 5;
        if (encounterWaves <= 0) encounterWaves = 6;
        if (bossWaves <= 0) bossWaves = 8;
        if (waveInterval <= 0f) waveInterval = 22f;
        if (minimumWaveInterval <= 0f) minimumWaveInterval = 12f;
        if (openingWaveDelay <= 0f) openingWaveDelay = 6f;
        if (firstWaveDelay <= 0f) firstWaveDelay = 12f;
        if (intermissionDelay <= 0f) intermissionDelay = 3f;
        if (startingSun <= 0) startingSun = 1000;
        if (startingPoints <= 0) startingPoints = 1000;
        if (startingHealth <= 0) startingHealth = 100;
        if (homeDamagePerStage <= 0) homeDamagePerStage = 1;
        if (clearPoints <= 0) clearPoints = 500;
        if (bossClearBonus <= 0) bossClearBonus = 500;
        if (streakThresholds == null || streakThresholds.Length == 0) streakThresholds = new[] { 2, 4, 6 };
        if (streakRewards == null || streakRewards.Length == 0) streakRewards = new[] { 100, 250, 500 };
        if (interestThreshold <= 0) interestThreshold = 500;
        if (interestPerTier <= 0) interestPerTier = 100;
        if (interestCap <= 0) interestCap = 500;
        if (refreshCost <= 0) refreshCost = 200;
        if (shopUpgradeCost <= 0) shopUpgradeCost = 400;
        if (shopUpgradeStep <= 0) shopUpgradeStep = 200;
        if (sellRatio <= 0f) sellRatio = 0.7f;
        if (groupPrices == null || groupPrices.Length < 4) groupPrices = new[] { 100, 200, 350, 500 };
        if (ownedPlantChanceAtLevel1 <= 0f) ownedPlantChanceAtLevel1 = 0.1f;
        if (ownedPlantChanceAtLevel9 <= 0f) ownedPlantChanceAtLevel9 = 0.35f;
        if (damageMultipliers == null || damageMultipliers.Length < 6) damageMultipliers = new[] { 1f, 1.3f, 1.7f, 2.2f, 3f, 4.5f };
        if (healthMultipliers == null || healthMultipliers.Length < 6) healthMultipliers = new[] { 1f, 1.3f, 1.7f, 2.2f, 3f, 4.5f };
        if (speedBonuses == null || speedBonuses.Length < 6) speedBonuses = new[] { 0f, 0.1f, 0.25f, 0.45f, 0.7f, 1.1f };
        if (cooldownReductions == null || cooldownReductions.Length < 6) cooldownReductions = new[] { 0f, 0.1f, 0.2f, 0.3f, 0.4f, 0.55f };
        if (sunCostMultipliers == null || sunCostMultipliers.Length < 6) sunCostMultipliers = new[] { 1f, 1f, 0.9f, 0.8f, 0.7f, 0.5f };
        if (spawnRoutes == null || spawnRoutes.Length == 0)
            spawnRoutes = new[] { RandomZombieType.Default, RandomZombieType.Machine, RandomZombieType.Animal, RandomZombieType.Pea, RandomZombieType.Random, RandomZombieType.Snow, RandomZombieType.Air };
        if (spawnWavesPerTier <= 0) spawnWavesPerTier = 1;
        if (spawnMaxStage <= 0) spawnMaxStage = 5;
        if (airRouteStartStage <= 0) airRouteStartStage = 2;
        if (rangedRouteStartStage <= 0) rangedRouteStartStage = 2;
        if (healthPerRound <= 0f) healthPerRound = 0.1f;
        if (healthPerStage <= 0f) healthPerStage = 0.35f;
        if (speedPerStage <= 0f) speedPerStage = 0.05f;
        if (basicHealthMultiplier <= 0f) basicHealthMultiplier = 3f;
        if (giftChance <= 0f) giftChance = 0.15f;
        if (giftQualityWeights == null || giftQualityWeights.Length == 0) giftQualityWeights = new[] { 65, 25, 10, 0, 0 };
        if (secondStageGiftQualityWeights == null || secondStageGiftQualityWeights.Length == 0) secondStageGiftQualityWeights = new[] { 40, 35, 20, 5, 0 };
        if (laterStageGiftQualityWeights == null || laterStageGiftQualityWeights.Length == 0) laterStageGiftQualityWeights = new[] { 20, 30, 30, 15, 5 };
        if (bossCounts == null || bossCounts.Length == 0) bossCounts = new[] { 1, 2, 3, 4, 5 };
        if (bossHealthMultipliers == null || bossHealthMultipliers.Length == 0) bossHealthMultipliers = new[] { 1.5f, 2.2f, 3f, 4f, 5.5f };
        if (equipment == null || equipment.Count == 0)
        {
            equipment = new List<TravelRogueEquipmentData>
            {
                new TravelRogueEquipmentData { id = TravelRogueEquipmentId.TacticalKnife, name = "战术小刀", basic = true, damage = 0.25f },
                new TravelRogueEquipmentData { id = TravelRogueEquipmentId.TacticalHandCannon, name = "战术手炮", basic = true, speed = 0.25f },
                new TravelRogueEquipmentData { id = TravelRogueEquipmentId.LifeFlower, name = "生命之花", basic = true, health = 0.25f },
                new TravelRogueEquipmentData { id = TravelRogueEquipmentId.TacticalShield, name = "战术护盾", basic = true, damageReduction = 0.10f },
                new TravelRogueEquipmentData { id = TravelRogueEquipmentId.MiniSun, name = "迷你阳光", basic = true, sunCostReduction = 0.10f },
                new TravelRogueEquipmentData { id = TravelRogueEquipmentId.ChargedBattery, name = "充能电池", basic = true, cooldownReduction = 0.10f },
            };
        }
    }
}

