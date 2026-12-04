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

public static class TravelRogueEquipmentCatalog
{
    public sealed class Recipe
    {
    public TravelRogueEquipmentId first;
    public TravelRogueEquipmentId second;
    public TravelRogueEquipmentId result;
    public string name;
    public string effect;
    public string ultimateEffect;
    
    public Recipe() { }
    
    }

    public static readonly IReadOnlyList<Recipe> Recipes;

    public static TravelRogueEquipmentData Build(TravelRogueConfig config, TravelRogueEquipmentId id, TravelRogueEquipmentData first, TravelRogueEquipmentData second)
    {
        var recipe = Find(id);
        if (recipe == null) return null;
        float mult = recipe.first == recipe.second ? 3f : 2f;
        float aDmg = first != null ? first.damage : 0f, bDmg = second != null ? second.damage : 0f;
        float aHp = first != null ? first.health : 0f, bHp = second != null ? second.health : 0f;
        float aSpd = first != null ? first.speed : 0f, bSpd = second != null ? second.speed : 0f;
        float aDr = first != null ? first.damageReduction : 0f, bDr = second != null ? second.damageReduction : 0f;
        float aSun = first != null ? first.sunCostReduction : 0f, bSun = second != null ? second.sunCostReduction : 0f;
        float aCd = first != null ? first.cooldownReduction : 0f, bCd = second != null ? second.cooldownReduction : 0f;
        var built = new TravelRogueEquipmentData
        {
            id = id,
            name = recipe.name,
            basic = false,
            damage = (aDmg + bDmg) * mult,
            health = (aHp + bHp) * mult,
            speed = (aSpd + bSpd) * mult,
            damageReduction = (aDr + bDr) * mult,
            sunCostReduction = (aSun + bSun) * mult,
            cooldownReduction = (aCd + bCd) * mult,
            effect = recipe.effect
        };
        return built;
    }
    public static string Effect(TravelRogueEquipmentData data, bool ultimate = false)
    {
        if (data == null) return string.Empty;
        var r = Find(data.id);
        if (r != null)
        {
            string s = ultimate && !string.IsNullOrEmpty(r.ultimateEffect) ? r.ultimateEffect : r.effect;
            if (!string.IsNullOrEmpty(s)) return s;
        }
        return data.effect ?? string.Empty;
    }
    public static Recipe Find(TravelRogueEquipmentId result)
    {
        if (Recipes == null) return null;
        for (int i = 0; i < Recipes.Count; i++)
            if (Recipes[i].result == result) return Recipes[i];
        return null;
    }
    public static bool IsCardPassive(TravelRogueEquipmentId id)
    {
        return id == TravelRogueEquipmentId.MiniSunII ||
               id == TravelRogueEquipmentId.ChargedBatteryII ||
               id == TravelRogueEquipmentId.NuclearBattery ||
               id == TravelRogueEquipmentId.SolarBattery;
    }
    public static List<int> KeptIndices(IReadOnlyList<TravelRogueEquipmentId> equipment)
    {
        var kept = new List<int>();
        if (equipment == null) return kept;
        int limit = Mathf.Min(3, equipment.Count);
        for (int i = 0; i < limit; i++) kept.Add(i);
        return kept;
    }
    public static Recipe Match(TravelRogueEquipmentId first, TravelRogueEquipmentId second)
    {
        if (Recipes == null) return null;
        for (int i = 0; i < Recipes.Count; i++)
        {
            var r = Recipes[i];
            if ((r.first == first && r.second == second) || (r.first == second && r.second == first))
                return r;
        }
        return null;
    }
    private static Recipe Pair(TravelRogueEquipmentId a, TravelRogueEquipmentId b, TravelRogueEquipmentId id, string name, string effect = null, string ultimateEffect = null)
    {
        return new Recipe
        {
            first = a,
            second = b,
            result = id,
            name = name,
            effect = effect ?? string.Empty,
            ultimateEffect = string.IsNullOrEmpty(ultimateEffect) ? (effect ?? string.Empty) : ultimateEffect
        };
    }

    static TravelRogueEquipmentCatalog()
    {
        Recipes = new List<Recipe>
        {
            Pair(TravelRogueEquipmentId.TacticalKnife, TravelRogueEquipmentId.TacticalKnife, TravelRogueEquipmentId.TacticalKnifeII, "战术小刀Ⅱ", "全队植物攻击力随阶段小幅提升"),
            Pair(TravelRogueEquipmentId.TacticalHandCannon, TravelRogueEquipmentId.TacticalHandCannon, TravelRogueEquipmentId.TacticalHandCannonII, "战术手炮Ⅱ", "攻速越战越快（每10秒+5%）"),
            Pair(TravelRogueEquipmentId.LifeFlower, TravelRogueEquipmentId.LifeFlower, TravelRogueEquipmentId.LifeFlowerII, "生命之花Ⅱ", "全场每件该装备为植物提供额外生命光环"),
            Pair(TravelRogueEquipmentId.TacticalShield, TravelRogueEquipmentId.TacticalShield, TravelRogueEquipmentId.TacticalShieldII, "战术护盾Ⅱ", "免疫碾压秒杀并提升护盾上限"),
            Pair(TravelRogueEquipmentId.MiniSun, TravelRogueEquipmentId.MiniSun, TravelRogueEquipmentId.MiniSunII, "迷你阳光Ⅱ", "每回合首张携带或同系列卡牌0阳光种植"),
            Pair(TravelRogueEquipmentId.ChargedBattery, TravelRogueEquipmentId.ChargedBattery, TravelRogueEquipmentId.ChargedBatteryII, "充能电池Ⅱ", "每回合首次使用卡牌无冷却"),
            Pair(TravelRogueEquipmentId.TacticalKnife, TravelRogueEquipmentId.TacticalHandCannon, TravelRogueEquipmentId.RapidDamage, "迅射叠伤", "战斗中每10秒+8%攻击力"),
            Pair(TravelRogueEquipmentId.TacticalKnife, TravelRogueEquipmentId.LifeFlower, TravelRogueEquipmentId.BloodScythe, "嗜血镰刀", "每秒将僵尸所受伤害的1%平分给所有植物，每株最多恢复最大生命的10%。", "每秒将僵尸所受伤害的2%平分给所有植物，每株最多恢复最大生命的20%。"),
            Pair(TravelRogueEquipmentId.TacticalKnife, TravelRogueEquipmentId.TacticalShield, TravelRogueEquipmentId.WarGodShield, "战神护盾", "受击后进入狂暴，短时间提升150%攻击力"),
            Pair(TravelRogueEquipmentId.TacticalKnife, TravelRogueEquipmentId.MiniSun, TravelRogueEquipmentId.LightSword, "光明之剑", "持有时全队暴击率额外提升"),
            Pair(TravelRogueEquipmentId.TacticalKnife, TravelRogueEquipmentId.ChargedBattery, TravelRogueEquipmentId.ElectromagneticBlade, "电磁之刃", "卡牌品质越高额外攻击与冷却收益越高"),
            Pair(TravelRogueEquipmentId.TacticalHandCannon, TravelRogueEquipmentId.LifeFlower, TravelRogueEquipmentId.SupportHandCannon, "支援手炮", "每秒将僵尸所受伤害的1%平分为护盾，每株每次最多获得最大生命的10%，护盾上限为1000乘以当前轮次。", "每秒将僵尸所受伤害的2%平分为护盾，每株每次最多获得最大生命的20%，护盾上限为1000乘以当前轮次。"),
            Pair(TravelRogueEquipmentId.TacticalHandCannon, TravelRogueEquipmentId.TacticalShield, TravelRogueEquipmentId.MultifunctionShield, "多功能盾牌", "前排高减伤、后排高攻速（按列动态分配）"),
            Pair(TravelRogueEquipmentId.TacticalHandCannon, TravelRogueEquipmentId.MiniSun, TravelRogueEquipmentId.LightPistol, "光明手枪", "恢复生命时触发高额攻速爆发"),
            Pair(TravelRogueEquipmentId.TacticalHandCannon, TravelRogueEquipmentId.ChargedBattery, TravelRogueEquipmentId.NuclearBattery, "核能电池", "卡牌冷却额外减半"),
            Pair(TravelRogueEquipmentId.LifeFlower, TravelRogueEquipmentId.TacticalShield, TravelRogueEquipmentId.HealingFlower, "治疗之花", "大幅提高受到的治疗效果并周期回复生命"),
            Pair(TravelRogueEquipmentId.LifeFlower, TravelRogueEquipmentId.MiniSun, TravelRogueEquipmentId.LifeLight, "生命之光", "周期性产生阳光与额外治疗波"),
            Pair(TravelRogueEquipmentId.LifeFlower, TravelRogueEquipmentId.ChargedBattery, TravelRogueEquipmentId.AbsoluteHeat, "绝对热量", "周期性赋予僵尸红温并持续回复生命"),
            Pair(TravelRogueEquipmentId.TacticalShield, TravelRogueEquipmentId.MiniSun, TravelRogueEquipmentId.SunShield, "阳光护盾", "受击时消耗少量阳光将伤害降至1点"),
            Pair(TravelRogueEquipmentId.TacticalShield, TravelRogueEquipmentId.ChargedBattery, TravelRogueEquipmentId.ForceFieldShield, "能量护盾", "为周围3×3植物分担伤害并降低同行受击伤害"),
            Pair(TravelRogueEquipmentId.MiniSun, TravelRogueEquipmentId.ChargedBattery, TravelRogueEquipmentId.SolarBattery, "太阳能电池", "阳光消耗+30%，冷却额外-30%"),
        };
    }
}

