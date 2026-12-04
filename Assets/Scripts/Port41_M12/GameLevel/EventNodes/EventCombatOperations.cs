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
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;

namespace GameLevel.EventNodes
{
    public static class EventCombatOperations
    {
        public static float ColumnX(float column, int legacyColumn)
        {
            float col = (column > -10f && column < 100f) ? column : legacyColumn;
            float x0 = Mouse.Instance != null ? Mouse.Instance.GetBoxXFromColumn(0) : Lawnf.GetBoxXFromColumn(0);
            float x1 = Mouse.Instance != null ? Mouse.Instance.GetBoxXFromColumn(1) : Lawnf.GetBoxXFromColumn(1);
            float step = Mathf.Abs(x1 - x0) > 0.001f ? (x1 - x0) : 1.35f;
            return x0 + col * step;
        }
        public static float FractionalColumn(float x)
        {
            float x0 = Mouse.Instance != null ? Mouse.Instance.GetBoxXFromColumn(0) : Lawnf.GetBoxXFromColumn(0);
            float x1 = Mouse.Instance != null ? Mouse.Instance.GetBoxXFromColumn(1) : Lawnf.GetBoxXFromColumn(1);
            float step = Mathf.Abs(x1 - x0) > 0.001f ? (x1 - x0) : 1.35f;
            return (x - x0) / step;
        }
        public static float GetStat(Zombie zombie, EventZombieStat stat)
        {
            if (zombie == null) return 0f;
            switch (stat)
            {
                case EventZombieStat.攻击力: return zombie.theAttackDamage;
                case EventZombieStat.一类防具血量: return zombie.theFirstArmorHealth;
                case EventZombieStat.二类防具血量: return zombie.theSecondArmorHealth;
                case EventZombieStat.基础移速: return zombie.theSpeed;
                case EventZombieStat.体型: return zombie.transform.localScale.x;
                case EventZombieStat.本体血量: return zombie.theHealth;
                case EventZombieStat.本体最大血量: return zombie.theMaxHealth;
                default: return 0f;
            }
        }
        public static float GetStatus(Zombie zombie, EventZombieStatus status)
        {
            if (zombie == null) return 0f;
            switch (status)
            {
                case EventZombieStatus.寒冷秒数: return Mathf.Max(0f, zombie.theSlowCountDown);
                case EventZombieStatus.红温: return zombie.isJalaed ? 1f : 0f;
                case EventZombieStatus.余烬: return zombie.HasBuff((int)EffectType.Ember) ? 1f : 0f;
                case EventZombieStatus.中毒秒数: return zombie.PoisonTime;
                case EventZombieStatus.蒜值: return zombie.PoisonLevel;
                case EventZombieStatus.水草值: return zombie.HasBuff((int)EffectType.Kelp) ? 1f : 0f;
                case EventZombieStatus.冻结值: return zombie.freezeLevel;
                case EventZombieStatus.冻结秒数: return Mathf.Max(0f, zombie.theFreezeCountDown);
                case EventZombieStatus.传送秒数: return zombie.HasBuff((int)EffectType.Portal) ? 1f : 0f;
                default: return 0f;
            }
        }
        public static bool SetStat(Zombie zombie, EventZombieStat stat, float value)
        {
            if (zombie == null) return false;
            switch (stat)
            {
                case EventZombieStat.攻击力:
                    zombie.theAttackDamage = Mathf.Max(0, Mathf.RoundToInt(value));
                    return true;
                case EventZombieStat.一类防具血量:
                {
                    int hp = Mathf.Max(0, Mathf.RoundToInt(value));
                    zombie.theFirstArmorHealth = hp;
                    if (hp > zombie.theFirstArmorMaxHealth) zombie.theFirstArmorMaxHealth = hp;
                    return true;
                }
                case EventZombieStat.二类防具血量:
                {
                    int hp = Mathf.Max(0, Mathf.RoundToInt(value));
                    zombie.theSecondArmorHealth = hp;
                    if (hp > zombie.theSecondArmorMaxHealth) zombie.theSecondArmorMaxHealth = hp;
                    return true;
                }
                case EventZombieStat.基础移速:
                    zombie.theSpeed = Mathf.Clamp(value, 0f, 100f);
                    zombie.theOriginSpeed = zombie.theSpeed;
                    return true;
                case EventZombieStat.体型:
                {
                    float s = Mathf.Clamp(value, 0.1f, 5f);
                    float sy = zombie.transform.localScale.y != 0f ? Mathf.Sign(zombie.transform.localScale.y) * s : s;
                    float sx = zombie.transform.localScale.x != 0f ? Mathf.Sign(zombie.transform.localScale.x) * s : s;
                    zombie.transform.localScale = new Vector3(sx, sy, 1f);
                    return true;
                }
                case EventZombieStat.本体血量:
                    zombie.theHealth = Mathf.Clamp(value, 1f, Mathf.Max(1f, zombie.theMaxHealth));
                    return true;
                case EventZombieStat.本体最大血量:
                    zombie.theMaxHealth = Mathf.Max(1, Mathf.RoundToInt(value));
                    zombie.theHealth = Mathf.Min(zombie.theHealth, zombie.theMaxHealth);
                    return true;
                default:
                    return false;
            }
        }
        public static bool SetStatus(Zombie zombie, EventZombieStatus status, float value)
        {
            if (zombie == null) return false;
            switch (status)
            {
                case EventZombieStatus.寒冷秒数:
                    if (value > 0f) zombie.SetCold(value);
                    else { zombie.theSlowCountDown = 0f; zombie.coldSpeed = 1f; }
                    return true;
                case EventZombieStatus.红温:
                    if (value > 0f) zombie.SetJalaed();
                    else zombie.ClearJalaed();
                    return true;
                case EventZombieStatus.余烬:
                    if (value > 0f) zombie.SetEmbered();
                    else zombie.RemoveBuff((int)EffectType.Ember);
                    return true;
                case EventZombieStatus.中毒秒数:
                    return zombie.SetPoisonTime(value);
                case EventZombieStatus.蒜值:
                    zombie.PoisonLevel = (int)value;
                    return true;
                case EventZombieStatus.水草值:
                    if (value > 0f) EffectManager.SetEffect(zombie, EffectType.Kelp, value);
                    else zombie.ClearKelp();
                    return true;
                case EventZombieStatus.冻结值:
                    if (value > 0f) zombie.AddfreezeLevel(Mathf.RoundToInt(value));
                    else zombie.freezeLevel = 0;
                    return true;
                case EventZombieStatus.冻结秒数:
                    if (value > 0f) zombie.SetFreeze(value);
                    else zombie.ClearFreeze();
                    return true;
                case EventZombieStatus.传送秒数:
                    if (value > 0f) { zombie.AddBuff((int)EffectType.Portal); EffectManager.SetEffect(zombie, (int)EffectType.Portal, value); }
                    else zombie.RemoveBuff((int)EffectType.Portal);
                    return true;
                default:
                    return false;
            }
        }
    }
}
