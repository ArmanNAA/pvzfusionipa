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

public class TravelRoguePlant : MonoBehaviour
{
    private static SpriteRenderer[] syncArrowRenderers;
    public TravelRoguePlantData data;
    private Plant plant;
    private TextMeshPro badge;
    private Transform syncArrow;
    private SpriteRenderer[] syncIconRenderers;
    private bool syncIconHighlighted;
    private Vector3 syncIconScale;
    private float appliedSpeedBonus;
    private float baseTakenMultiplier;
    private float appliedHealthBonus;
    private int badgeQuality;
    private int badgeRow;

    public float DamageTakenMultiplier => baseTakenMultiplier > 0f ? baseTakenMultiplier : 1f;
    public Plant Plant => plant;

    public TravelRoguePlant()
    {
    }
    public static void Apply(Plant plant, TravelRoguePlantData snapshot)
    {
        if (plant == null || snapshot == null) return;
        if (!plant.TryGetComponent<TravelRoguePlant>(out var tp))
            tp = plant.gameObject.AddComponent<TravelRoguePlant>();
        tp.plant = plant;
        tp.data = snapshot.Copy();
        tp.data.RecordType((PlantType)plant.thePlantType);
        tp.EnsureSyncArrow();
        tp.RefreshStats();
    }
    public int FilterDamage(int damage)
    {
        if (damage <= 0) return damage;
        float mult = DamageTakenMultiplier;
        if (TravelRogueEquipmentRuntime.Instance != null)
            mult *= TravelRogueEquipmentRuntime.Instance.TakenMultiplier(this);
        if (TravelRogueManager.Instance != null)
            mult *= TravelRogueManager.Instance.InvestmentPlantTakenMultiplier(this);
        int scaled = Mathf.Max(1, Mathf.RoundToInt(damage * mult));
        if (TravelRogueEquipmentRuntime.Instance != null)
            scaled = TravelRogueEquipmentRuntime.Instance.BeforeDamage(this, scaled);
        return Mathf.Max(0, scaled);
    }
    public static bool HasCrushProtection(Plant plant)
    {
        if (plant == null || !plant.TryGetComponent<TravelRoguePlant>(out var tp)) return false;
        return tp.data?.equipment != null && tp.data.equipment.Contains(TravelRogueEquipmentId.TacticalShieldII);
    }
    public static bool HasEnergyShield(Plant plant)
    {
        if (plant == null || !plant.TryGetComponent<TravelRoguePlant>(out var tp)) return false;
        return tp.data?.equipment != null && tp.data.equipment.Contains(TravelRogueEquipmentId.ForceFieldShield);
    }
    private void EnsureSyncArrow()
    {
        if (syncArrow != null) return;
        var sprite = Resources.Load<Sprite>("image/arrow");
        if (sprite == null) return;
        var node = new GameObject("TravelRogueSyncTarget");
        syncArrow = node.transform;
        syncArrow.SetParent(transform, false);
        syncArrow.localPosition = new Vector3(0f, .8f, -.25f);
        syncArrow.localScale = Vector3.one * (.62f / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
        var marker = node.AddComponent<SpriteRenderer>();
        marker.sprite = sprite;
        marker.sortingLayerName = "UI";
        marker.sortingOrder = 90;
        node.SetActive(false);
    }

    public bool IsPointerOnSyncIcon(Vector2 worldPosition)
    {
        return syncArrow != null && syncArrow.gameObject.activeInHierarchy && SyncIconDistance(worldPosition) <= 0.65f;
    }
    private void LateUpdate()
    {
        if (syncArrow == null || plant == null) return;
        bool show = TravelRogueManager.Instance != null &&
                    TravelRogueManager.Instance.HeldPlantSyncSnapshot != null &&
                    data != null && plant.thePlantHealth > 0 &&
                    data.CanSynchronize((PlantType)plant.thePlantType, TravelRogueManager.Instance.HeldPlantSyncSnapshot);
        if (syncArrow.gameObject.activeSelf != show)
            syncArrow.gameObject.SetActive(show);
    }
    public static Color QualityColor(int quality)
    {
        switch (Mathf.Clamp(quality, 1, 6))
        {
            case 2: return new Color(0.38f, 0.88f, 0.45f, 1f);
            case 3: return new Color(0.28f, 0.65f, 1f, 1f);
            case 4: return new Color(0.75f, 0.42f, 1f, 1f);
            case 5: return new Color(1f, 0.78f, 0.18f, 1f);
            case 6: return new Color(1f, 0.28f, 0.28f, 1f);
            default: return Color.white;
        }
    }
    private void RefreshBadge()
    {
        if (data == null || plant == null) return;
        badgeQuality = data.quality;
        badgeRow = plant.thePlantRow;
        if (badge != null)
        {
            badge.text = $"★{data.quality}";
            badge.color = QualityColor(data.quality);
        }
    }
    public void RefreshStats()
    {
        if (plant == null) plant = GetComponent<Plant>();
        if (plant == null || data == null) return;
        var cfg = TravelRogueConfig.Instance;
        int qIdx = Mathf.Clamp(data.quality - 1, 0, 5);
        float qDmg = (cfg != null && cfg.damageMultipliers != null && qIdx < cfg.damageMultipliers.Length) ? cfg.damageMultipliers[qIdx] : 1f;
        float qHp = (cfg != null && cfg.healthMultipliers != null && qIdx < cfg.healthMultipliers.Length) ? cfg.healthMultipliers[qIdx] : 1f;
        float qSpd = (cfg != null && cfg.speedBonuses != null && qIdx < cfg.speedBonuses.Length) ? cfg.speedBonuses[qIdx] : 0f;

        float eqDmg = 0f, eqHpMul = 1f, eqSpd = 0f;
        baseTakenMultiplier = 1f;
        if (data.equipment != null && cfg != null)
        {
            for (int i = 0; i < data.equipment.Count; i++)
            {
                var eqId = data.equipment[i];
                var ed = cfg.Equipment(eqId);
                if (ed == null) continue;
                string src = (data.equipmentSources != null && i < data.equipmentSources.Count) ? data.equipmentSources[i] : null;
                float scale = TravelRogueManager.Instance != null ? TravelRogueManager.Instance.PlantEquipmentScale(data, src) : 1f;
                eqDmg += ed.damage * scale;
                eqHpMul *= 1f + ed.health * scale;
                eqSpd += ed.speed * scale;
                baseTakenMultiplier *= Mathf.Max(0.1f, 1f - Mathf.Clamp01(ed.damageReduction) * scale);
                if (eqId == TravelRogueEquipmentId.ElectromagneticBlade)
                    eqDmg += 0.08f * Mathf.Clamp(data.quality, 1, 6) * scale;
            }
        }
        float rtAtk = (TravelRogueEquipmentRuntime.Instance != null && TravelRogueEquipmentRuntime.Instance.InCombat)
            ? TravelRogueEquipmentRuntime.Instance.AttackBonus(this) : 0f;
        float rtSpd = TravelRogueEquipmentRuntime.Instance != null
            ? TravelRogueEquipmentRuntime.Instance.SpeedBonus(this) : 0f;
        float invDmg = TravelRogueManager.Instance != null ? TravelRogueManager.Instance.InvestmentPlantDamageBonus(this) : 0f;
        float priDmg = TravelRogueManager.Instance != null ? TravelRogueManager.Instance.PrismaticPlantDamageBonus(this) : 0f;
        float invHp = TravelRogueManager.Instance != null ? TravelRogueManager.Instance.InvestmentPlantHealthMultiplier(this) : 1f;
        float priHp = TravelRogueManager.Instance != null ? TravelRogueManager.Instance.PrismaticPlantHealthMultiplier(this) : 1f;

        plant.ModifyDamage(PlantDamageAdder.TravelRogueQuality, qDmg - 1f);
        plant.ModifyDamage(PlantDamageAdder.TravelRogueEquipment, eqDmg + rtAtk);
        plant.ModifyDamage(PlantDamageAdder.TravelRogueHex, invDmg + priDmg);

        float targetHpDelta = Mathf.Clamp(qHp * eqHpMul * invHp * priHp - 1f, -0.8f, 8f);
        if (Mathf.Abs(targetHpDelta - appliedHealthBonus) > 0.001f)
        {
            plant.ModifyHealth(PlantHealthAdder.TravelRogue, targetHpDelta, true);
            appliedHealthBonus = targetHpDelta;
        }
        TravelRogueEquipmentRuntime.Instance?.RefreshHealthAura(plant);

        float targetSpd = (1f + qSpd) * (1f + eqSpd + rtSpd) - 1f;
        float spdDelta = targetSpd - appliedSpeedBonus;
        if (Mathf.Abs(spdDelta) > 0.001f)
        {
            plant.AddSpeed(spdDelta);
            appliedSpeedBonus = targetSpd;
        }
        RefreshBadge();
    }
    public bool Synchronize(PlantType type, TravelRoguePlantData snapshot)
    {
        if (data == null || !data.Synchronize(type, snapshot)) return false;
        RefreshStats();
        return true;
    }
    public float SyncIconDistance(Vector2 worldPosition)
    {
        if (syncArrow == null) return float.MaxValue;
        return Vector2.Distance(worldPosition, syncArrow.position);
    }
}
