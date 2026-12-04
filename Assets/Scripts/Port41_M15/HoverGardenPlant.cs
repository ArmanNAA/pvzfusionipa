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

public class HoverGardenPlant : MonoBehaviour
{
    public HoverGardenPlantData Data;
    public Plant Plant;
    public float WorkRate;
    private int lastColumn;
    private int lastRow;
    private bool loopingFire;
    private HoverGardenManager owner;

    public float AnimationWorkSpeed
    {
        get
        {
            if (Data == null || Data.kind != HoverGardenKind.Combat) return 1f;
            return WorkRate;
        }
    }
    public bool ShowsWorkProgress => Data != null && (Data.kind == HoverGardenKind.Sun || Data.kind == HoverGardenKind.Nursery || (Plant != null && Plant.thePlantType == (int)PlantType.WallNut));
    public string WorkName
    {
        get
        {
            if (Data == null || Data.kind == HoverGardenKind.Sun) return "产光";
            if (Data.kind == HoverGardenKind.Nursery) return "育种";
            return Plant != null && Plant.thePlantType == (int)PlantType.WallNut ? "修复" : "攻击";
        }
    }
    public float WorkProgress
    {
        get
        {
            if (Data == null) return 0f;
            if (Data.pending != null) return 1f;
            var cfg = HoverGardenConfig.Instance;
            int qIdx = Mathf.Clamp(Data.quality - 1, 0, 4);
            if (Data.kind == HoverGardenKind.Sun)
            {
                float interval = cfg != null && cfg.sunIntervals != null && qIdx < cfg.sunIntervals.Length && cfg.sunIntervals[qIdx] > 0f ? cfg.sunIntervals[qIdx] : 5f;
                return Mathf.Clamp01(Data.work / interval);
            }
            if (Data.kind == HoverGardenKind.Nursery)
            {
                float workNeed = cfg != null ? cfg.RecipeWork(Data.recipe) : 5f;
                return Mathf.Clamp01(Data.work / Mathf.Max(0.05f, workNeed));
            }
            if (Plant != null && Plant.thePlantType == (int)PlantType.WallNut)
            {
                float repair = cfg != null && cfg.nutRepairWorkSeconds > 0f ? cfg.nutRepairWorkSeconds : 5f;
                return Mathf.Clamp01(Data.work / repair);
            }
            return 0f;
        }
    }

    public HoverGardenPlant()
    {
    }
    public static HoverGardenPlant Apply(Plant plant, HoverGardenPlantData snapshot)
    {
        if (plant == null) return null;
        if (!plant.TryGetComponent<HoverGardenPlant>(out var state) || state == null)
            state = plant.gameObject.AddComponent<HoverGardenPlant>();
        state.Plant = plant;
        plant.hoverGardenPlant = state;
        state.Data = snapshot != null ? snapshot.Copy() : new HoverGardenPlantData();
        int health = plant.thePlantHealth;
        bool wasDamaged = health < plant.thePlantMaxHealth;
        state.RefreshStats();
        if (wasDamaged)
            plant.thePlantHealth = Mathf.Min(health, plant.thePlantMaxHealth);

        var mgr = plant.GetComponentInParent<HoverGardenManager>();
        if (mgr == null) mgr = HoverGardenManager.Instance;
        if (mgr != null)
        {
            state.owner = mgr;
            mgr.RegisterPlant(state);
        }
        return state;
    }
    private void OnDestroy()
    {
        if (owner != null) owner.UnregisterPlant(this);
    }
    public void RefreshStats()
    {
        if (Plant == null || Data == null) return;
        var config = HoverGardenConfig.Instance;
        if (config == null) return;

        int quality = Mathf.Clamp(Data.quality - 1, 0, 4);
        float damage = QualityMultiplier(config.damageMultipliers, quality);
        float health = QualityMultiplier(config.healthMultipliers, quality);
        var tuning = config.plantOverrides?.FirstOrDefault(entry =>
            entry != null && entry.plant == (PlantType)Plant.thePlantType);
        if (tuning != null)
        {
            var baseStats = PlantDataManager.GetPlantData((PlantType)Plant.thePlantType);
            if (tuning.damage > 0f && baseStats.attackDamage > 0f)
                damage *= tuning.damage / baseStats.attackDamage;
            if (tuning.health > 0f && baseStats.plantHealth > 0f)
                health *= tuning.health / baseStats.plantHealth;
            if (tuning.attackInterval > 0f)
            {
                float previous = Plant.thePlantAttackInterval;
                Plant.thePlantAttackInterval = Mathf.Max(config.minimumAttackInterval, tuning.attackInterval);
                if (previous > 0f)
                    Data.attackCountdown *= Plant.thePlantAttackInterval / previous;
            }
        }

        var state = Plant.GetExtraState();
        if (damage != 1f || state.damageAdders.ContainsKey((int)PlantDamageAdder.HoverGarden))
            Plant.ModifyDamage(PlantDamageAdder.HoverGarden, damage - 1f);
        if (health != 1f || state.healthAdders.ContainsKey((int)PlantHealthAdder.HoverGarden))
            Plant.ModifyHealth(PlantHealthAdder.HoverGarden, health - 1f);
    }

    private static float QualityMultiplier(float[] multipliers, int quality)
    {
        return multipliers != null && quality < multipliers.Length && multipliers[quality] > 0f
            ? multipliers[quality] : 1f;
    }

    public void RefundShovel()
    {
        if (Plant == null || Data == null) return;
        var mgr = owner != null ? owner : HoverGardenManager.Instance;
        var cfg = HoverGardenConfig.Instance;
        if (mgr == null || cfg == null) return;
        int basePrice = Data.purchaseCost > 0 ? Data.purchaseCost : cfg.Price(Data.kind, Data.quality);
        mgr.DropSun(Plant, cfg.Refund(basePrice));
    }
    public void Tick(float delta)
    {
        if (Plant == null || Data == null || Plant.thePlantHealth <= 0 || delta <= 0f) return;
        var mgr = owner != null ? owner : HoverGardenManager.Instance;
        var cfg = HoverGardenConfig.Instance;
        if (mgr == null || cfg == null) return;

        Data.coffee = Mathf.Max(0f, Data.coffee - delta);
        Data.coffeeCooldown = Mathf.Max(0f, Data.coffeeCooldown - delta);
        if (Data.coffee <= 0f) Data.coffeeQuality = 0;

        float manual = mgr.FocusedPlant == this ? mgr.ManualWorkSpeed : 0f;
        float automatic = mgr.PotSpeed(Plant.thePlantColumn, Plant.thePlantRow);
        float coffee = Data.coffee > 0f ? mgr.CoffeeSpeed(Data.coffeeQuality) : 1f;
        WorkRate = Data.replanting > 0f ? 0f : Mathf.Max(0f, (manual + automatic) * coffee);
        Data.replanting = Mathf.Max(0f, Data.replanting - delta);
        if (mgr.Run != null)
        {
            mgr.Run.manualWork += manual * delta;
            mgr.Run.automaticWork += automatic * delta;
        }
        lastColumn = Plant.thePlantColumn;
        lastRow = Plant.thePlantRow;

        int qIdx = Mathf.Clamp(Data.quality - 1, 0, 4);
        if (Data.kind == HoverGardenKind.Nursery)
        {
            if (Data.pending != null)
            {
                if (mgr.TryStorePlant(Data.pending))
                {
                    Data.hasPending = false;
                    Data.pending = null;
                }
                else
                {
                    Data.hasPending = true;
                    return;
                }
            }
            Data.hasPending = false;
            float efficiency = QualityMultiplier(cfg.nurseryEfficiencies, qIdx);
            float target = cfg.RecipeWork(Data.recipe);
            Data.work += delta * WorkRate * efficiency;
            if (Data.work >= target)
            {
                Data.work = Mathf.Min(target, Data.work - target);
                Data.nurseryProducts++;
                var card = mgr.ProducePlant(Data.quality, Data.recipe, Data.nurseryProducts);
                if (card != null && !mgr.TryStorePlant(card))
                {
                    Data.pending = card;
                    Data.hasPending = true;
                }
            }
        }
        else if (Data.kind == HoverGardenKind.Sun)
        {
            float target = cfg.sunIntervals != null && qIdx < cfg.sunIntervals.Length && cfg.sunIntervals[qIdx] > 0f ? cfg.sunIntervals[qIdx] : 5f;
            Data.work += delta * WorkRate;
            if (Data.work >= target)
            {
                Data.work -= target;
                mgr.DropSun(Plant, mgr.ProductionSunAmount(this));
            }
        }
        else if (Data.kind == HoverGardenKind.Combat)
        {
            if (Plant.thePlantType == (int)PlantType.WallNut)
            {
                if (Plant.thePlantHealth >= Plant.thePlantMaxHealth) return;
                Data.work += delta * WorkRate;
                float repairSec = Mathf.Max(0.2f, cfg.nutRepairWorkSeconds > 0f ? cfg.nutRepairWorkSeconds : 5f);
                if (Data.work >= repairSec)
                {
                    Data.work -= repairSec;
                    int heal = Mathf.Max(1, Mathf.RoundToInt(Plant.thePlantMaxHealth * Mathf.Clamp01(cfg.nutRepairHealthRatio > 0f ? cfg.nutRepairHealthRatio : 0.1f)));
                    Plant.thePlantHealth = Mathf.Min(Plant.thePlantMaxHealth, Plant.thePlantHealth + heal);
                }
            }
            else
            {
                TickAttack();
            }
        }
    }
    public void TickAttack()
    {
        if (Plant == null || Data == null || WorkRate <= 0f) return;
        var cfg = HoverGardenConfig.Instance;
        float dt = Time.deltaTime * WorkRate;
        Data.attackCountdown = Mathf.Max(0f, Data.attackCountdown - dt);
        if (Data.attackCountdown <= 0f && Plant.CanHoverGardenShoot())
        {
            float minInterval = cfg != null && cfg.minimumAttackInterval > 0f ? cfg.minimumAttackInterval : 0.15f;
            Data.attackCountdown = Mathf.Max(minInterval, Plant.thePlantAttackInterval > 0f ? Plant.thePlantAttackInterval : 1.5f);
            if (Plant.TryGetComponent<Animator>(out var anim) && anim != null)
                anim.SetTrigger("shoot");
        }
    }
}
