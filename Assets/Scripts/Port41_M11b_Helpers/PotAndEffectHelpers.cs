using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PlantType = MixData.PlantType;

public partial class Plant
{
    internal bool melonSputter;
}

public static class PotEffects
{
    public static void CabbagePotEffect(Plant plant, Bullet bullet = null)
    {
        if (plant == null || plant.board == null || plant.board.boardTag.isChess) return;
        float original = PlantDataManager.GetPlantData(plant.thePlantType).attackInterval;
        if (original <= 0f) original = plant.thePlantAttackInterval;
        float target = Pot.CabbagePotInterval(plant);
        if (target > 0f)
            CabbagePotEffect(plant, plant.thePlantColumn, plant.thePlantRow, original, target);
    }

    public static void CabbagePotEffect(Plant plant, int column, int row, float originalValue, float targetValue)
    {
        if (plant != null)
            plant.thePlantAttackInterval = HasPot(plant, column, row, PlantType.CabbagePot) ? targetValue : originalValue;
    }

    public static void MelonPotEffect(Plant plant, Bullet bullet = null)
    {
        if (plant == null) return;
        MelonPotEffect(plant, plant.thePlantColumn, plant.thePlantRow);
        if (bullet is Bullet_melon melon)
            melon.MelonPotAtLaunch = plant.melonSputter;
    }

    public static void MelonPotEffect(Plant plant, int column, int row)
    {
        if (plant != null)
            plant.melonSputter = HasPot(plant, column, row, PlantType.MelonPot);
    }

    public static void CornPotEffect(Plant plant, Bullet bullet = null)
    {
        if (plant != null) CornPotEffect(plant, plant.thePlantColumn, plant.thePlantRow, 4, 2);
    }

    public static void CornPotEffect(Plant plant, int column, int row, int originalValue, int targetValue)
    {
        if (plant == null) return;
        var cell = (plant.board ?? Board.Instance)?.gridSystem?.GetGrid(column, row);
        if (cell == null) return;
        var state = plant.GetExtraState();
        foreach (Plant occupant in cell.plants)
        {
            if (occupant == null || occupant.thePlantHealth <= 0) continue;
            if (occupant.thePlantType == (int)PlantType.SuperCaltropPot)
            {
                state.butterP = Lawnf.TravelAdvanced(AdvBuff.滑滑梯) ? 1 : targetValue;
                return;
            }
            if (occupant.thePlantType == (int)PlantType.CornPot)
            {
                state.butterP = targetValue;
                return;
            }
        }
        state.butterP = originalValue;
    }

    internal static bool HasPot(Plant plant, int column, int row, PlantType type)
    {
        var cell = (plant.board ?? Board.Instance)?.gridSystem?.GetGrid(column, row);
        if (cell == null) return false;
        foreach (Plant occupant in cell.plants)
            if (occupant != null && occupant.thePlantHealth > 0 && occupant.thePlantType == (int)type)
                return true;
        return false;
    }
}

public class EffectManager : MonoBehaviour
{
    public static void SetEffect(Plant plant, string effectName, float duration = 0f)
    {
        if (plant == null || string.IsNullOrEmpty(effectName)) return;
        if (Enum.TryParse<EffectType>(effectName, true, out var et))
        {
            SetEffect(plant, (int)et, duration);
            return;
        }
        var effects = plant.GetEffects();
        if (effects != null && !effects.ContainsKey(EffectType.Curse))
            ApplyCurse(plant, duration > 0f ? duration : 1f, false);
        if (duration > 0f) plant.Recover(1);
    }
    public static void SetEffect(Plant plant, float time, float intensity)
    {
        if (plant == null) return;
        float speedDelta = Mathf.Clamp(intensity * 0.05f, -0.5f, 1.5f);
        if (!Mathf.Approximately(speedDelta, 0f)) plant.AddSpeed(speedDelta);
        if (time > 0f)
        {
            var effects = plant.GetEffects();
            if (effects != null && !effects.ContainsKey(EffectType.Wet))
                effects[EffectType.Wet] = new WetEffect(plant, time);
        }
    }
    public static void SetEffect(Plant plant, EffectType effectType, float duration = 0f) => SetEffect(plant, (int)effectType, duration);
    public static bool SetEffect(Plant plant, EffectType effectType, float duration, float value)
    {
        if (plant == null || plant.thePlantHealth <= 0 || duration <= 0f) return false;

        var effects = plant.GetEffects();
        switch (effectType)
        {
            case EffectType.Fragile_plant:
                effects[effectType] = new PlantFragileEffect(plant, duration, value);
                return true;
            case EffectType.Curse:
                ApplyCurse(plant, value, false);
                return true;
            case EffectType.CherryFastShoot:
                if (effects.TryGetValue(effectType, out var current) && current is CherryFastShoot cherry)
                {
                    cherry.Refresh(duration, value);
                    return true;
                }

                var speedEffect = new CherryFastShoot(plant, duration, value);
                effects[effectType] = speedEffect;
                speedEffect.OnStart();
                return true;
            default:
                return false;
        }
    }

    public static void SetEffect(Zombie zombie, EffectType effectType, float duration = 0f) => SetEffect(zombie, (int)effectType, duration);
    public static void SetEffect(Plant plant, int effectId, float duration = 0f)
    {
        if (plant == null) return;
        var et = (EffectType)effectId;
        var effects = plant.GetEffects();
        float dur = duration > 0f ? duration : 4f;
        switch (et)
        {
            case EffectType.Recover:
                plant.Recover(Mathf.Max(10, Mathf.RoundToInt(dur * 15f)));
                break;
            case EffectType.Fragile_plant:
                SetEffect(plant, et, dur, 1f);
                break;
            case EffectType.CherryFastShoot:
                SetEffect(plant, et, dur, 0.5f);
                break;
            case EffectType.LotusFastShoot:
                plant.AddSpeed(0.35f);
                break;
            case EffectType.Wet:
                plant.AddSpeed(-0.15f);
                break;
            case EffectType.Curse:
                ApplyCurse(plant, duration > 0f ? duration : 1f, false);
                break;
            default:
                if (effects != null && !effects.ContainsKey(et))
                    effects[et] = new PlantRecoverEffect(plant, dur);
                break;
        }
    }
    public static bool SetFixedCurse(Plant plant, float value)
    {
        if (plant == null || value < 0f) return false;
        if (value > 0f)
        {
            ApplyCurse(plant, value, true);
            return true;
        }

        if (plant.GetEffects().TryGetValue(EffectType.Curse, out var effect))
            effect.OnRemove();
        return true;
    }

    private static void ApplyCurse(Plant plant, float value, bool fixedValue)
    {
        var effect = new PlantCurseEffect(plant, value, fixedValue);
        plant.GetEffects()[EffectType.Curse] = effect;
        effect.OnStart();
    }

    public static void SetEffect(Zombie zombie, int effectId, float duration = 0f)
    {
        if (zombie == null || zombie.theStatus == 1) return;
        var et = (EffectType)effectId;
        float dur = duration > 0f ? duration : 4f;
        switch (et)
        {
            case EffectType.Portal:
                zombie.SetPortaled(dur);
                break;
            case EffectType.Cold:
                zombie.SetCold(dur);
                break;
            case EffectType.Jala:
                zombie.SetJalaed();
                break;
            case EffectType.Freeze:
                zombie.SetFreeze(dur);
                break;
            case EffectType.IceDoomFreeze:
                zombie.SetIceDoomFreeze(dur);
                break;
            case EffectType.Poison:
                zombie.SetPoison(dur);
                break;
            case EffectType.Butter:
                zombie.Buttered(dur);
                break;
            case EffectType.Kelp:
                zombie.SetKelped(dur);
                break;
            case EffectType.Love:
                zombie.SetMindControl();
                break;
            case EffectType.Launch:
                zombie.AddBuff(effectId);
                zombie.Launch(dur);
                break;
            case EffectType.Ember:
                zombie.SetEmbered();
                break;
            case EffectType.ZombieCurse:
                zombie.AddBuff(effectId);
                zombie.SetCold(dur);
                break;
            default:
                zombie.AddBuff(effectId);
                break;
        }
    }
    public static T SetEffect<T>(Component target) where T : Component
    {
        if (target == null) return null;
        return target.TryGetComponent<T>(out var effect) ? effect : target.gameObject.AddComponent<T>();
    }
}

public class HealthSlider : MonoBehaviour, IPointerClickHandler, IEventSystemHandler, IPointerEnterHandler, IPointerExitHandler
{
    public GameObject fillObject;
    public Image outLine;
    public Image healthFill;
    public Image shieldFill;
    public Image curseFill;
    public Image progressFill;
    public Plant follow;
    public TextMeshProUGUI fillText;
    public TextMeshProUGUI healthText;
    public VerticalLayoutGroup layout;
    public RectTransform healthTextContainer;
    public Vector2 offset;
    public float progressMaxValue = 1f;

    public float HealthValue { get => healthFill != null ? healthFill.fillAmount : 0f; set { if (healthFill != null) healthFill.fillAmount = value; } }
    public float ShieldValue { get => shieldFill != null ? shieldFill.fillAmount : 0f; set { if (shieldFill != null) shieldFill.fillAmount = value; } }
    public float ProgressFill { get => progressFill != null ? progressFill.fillAmount : 0f; set { if (progressFill != null) progressFill.fillAmount = value; } }

    public TextMeshProUGUI RegisterText(Color color, Func<string> getText, Vector2? size = null)
    {
        if (healthText != null)
        {
            healthText.color = color;
            if (getText != null) healthText.text = getText();
        }
        return healthText;
    }

    public void Show(int type) { if (fillObject != null) fillObject.SetActive(type >= 0); }
    public void OnPointerClick(PointerEventData eventData)
    {
        if (GameAPP.config != null && GameAPP.config.disableHealthToData) return;
        if (GameAPP.theGameStatus != 0 || follow == null) return;
        if (UIResourcesLoader.Push<PlantDataMenu>(UIType.PlantDataMenu, out var menu) != null && menu != null)
        {
            menu.plant = follow;
        }
        Time.timeScale = 0f;
        GameAPP.theGameStatus = 1;
        CursorChange.SetDefaultCursor();
        if (outLine != null) outLine.color = Color.black;
        GameAPP.PlaySound(29, 0.5f, 1.0f);
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (GameAPP.config != null && GameAPP.config.disableHealthToData) return;
        if (GameAPP.theGameStatus != 0 || follow == null) return;
        CursorChange.SetClickCursor();
        if (outLine != null) outLine.color = Color.white;
    }
    public void OnPointerExit(PointerEventData eventData)
    {
        if (GameAPP.config != null && GameAPP.config.disableHealthToData) return;
        if (GameAPP.theGameStatus != 0 || follow == null) return;
        CursorChange.SetDefaultCursor();
        if (outLine != null) outLine.color = Color.black;
    }
}
