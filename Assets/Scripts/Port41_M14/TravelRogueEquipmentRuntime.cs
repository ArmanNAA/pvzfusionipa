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

public class TravelRogueEquipmentRuntime : MonoBehaviour
{
    private Board board;
    private bool wasInCombat;
    private float refreshTimer;
    private TravelMgr globalTravel;
    private TravelData globalTravelData;
    private float appliedLuckyStrike;
    private float appliedDamageAmplification;
    private readonly List<TravelRoguePlant> activePlants = new List<TravelRoguePlant>();
    private readonly Dictionary<string, int> lightSwordSources = new Dictionary<string, int>();

    private TravelRogueEquipmentBattleState Battle
    {
        get
        {
            var r = Run;
            if (!OwnsCurrentBoard || r == null) return null;
            if (r.equipmentBattle == null) r.equipmentBattle = new TravelRogueEquipmentBattleState();
            return r.equipmentBattle;
        }
    }
    private bool OwnsCurrentBoard => Instance == this && board != null && board == Board.Instance && TravelRogueManager.IsLevel;
    public bool InCombat => OwnsCurrentBoard && Run?.phase == TravelRoguePhase.Combat;
    public static TravelRogueEquipmentRuntime Instance { get; private set; }
    private TravelRogueRunData Run => TravelRogueManager.Run;

    public TravelRogueEquipmentRuntime()
    {
    }
    private int ActiveEquipmentCount(TravelRogueEquipmentId id, bool includeUltimate = false)
    {
        CollectPlants();
        int total = 0;
        for (int i = 0; i < activePlants.Count; i++)
            total += Count(activePlants[i], id, includeUltimate);
        return total;
    }
    private void ApplyHealthAura(Plant plant, int stacks)
    {
        if (plant == null || plant.thePlantHealth <= 0) return;
        float bonus = Mathf.Max(0f, stacks * 0.1f);
        plant.ModifyHealth(PlantHealthAdder.TravelRogueEquipmentAura, bonus, true);
    }
    public float AttackBonus(TravelRoguePlant plant)
    {
        if (plant == null || plant.Plant == null || plant.Plant.board != board || !InCombat) return 0f;
        float bonus = TimedBonus(plant, TravelRogueEquipmentId.RapidDamage, 0.08f);
        int rageStacks = Count(plant, TravelRogueEquipmentId.WarGodShield, true);
        if (rageStacks > 0 && Battle != null && State(plant).rageUntil > Battle.time)
            bonus += 1.5f * rageStacks;
        return bonus;
    }
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        board = GetComponent<Board>();
        if (board == null) board = Board.Instance;
        EventManager.AddListener_obj(GameEvent.OnPlantDeath, OnPlantDeath, this);
        EventManager.AddListener_obj(GameEvent.OnPlantInjured, OnPlantInjured, this);
        EventManager.AddListener_obj(GameEvent.OnPlantRecover, OnPlantRecovered, this);
        EventManager.AddListener_obj(GameEvent.OnZombieDamaged, OnZombieDamaged, this);
    }
    public int BeforeDamage(TravelRoguePlant plant, int damage)
    {
        if (!OwnsCurrentBoard || plant == null || plant.Plant == null || plant.Plant.board != board || damage <= 1) return damage;
        int sunShield = Count(plant, TravelRogueEquipmentId.SunShield, true);
        if (sunShield > 0)
        {
            var b = board != null ? board : Board.Instance;
            int cost = Count(plant, TravelRogueEquipmentId.SunShield, false) < sunShield ? 25 : 50;
            if (b != null && b.theSun >= cost)
            {
                b.theSun -= cost;
                return 1;
            }
        }
        return damage;
    }
    private void ClearGlobalStats()
    {
        if (globalTravelData != null)
        {
            globalTravelData.moreLuckyStrike = Mathf.Max(0f, globalTravelData.moreLuckyStrike - appliedLuckyStrike);
            globalTravelData.damageAmplification = Mathf.Max(0f, globalTravelData.damageAmplification - appliedDamageAmplification);
        }
        appliedLuckyStrike = 0f;
        appliedDamageAmplification = 0f;
    }
    private void CollectPlants()
    {
        activePlants.Clear();
        var b = board != null ? board : Board.Instance;
        if (b == null || b.plantArray == null) return;
        for (int i = 0; i < b.plantArray.Length; i++)
        {
            var go = b.plantArray[i];
            if (go == null) continue;
            var tp = go.GetComponent<TravelRoguePlant>();
            if (tp != null && tp.Plant != null && tp.Plant.thePlantHealth > 0)
                activePlants.Add(tp);
        }
    }
    private static int Count(TravelRoguePlant plant, TravelRogueEquipmentId id, bool includeUltimate = false)
    {
        if (plant == null || plant.data == null || plant.data.equipment == null) return 0;
        int total = 0;
        for (int i = 0; i < plant.data.equipment.Count; i++)
        {
            if (plant.data.equipment[i] == id)
                total += includeUltimate ? EquipmentPower(plant, i) : 1;
        }
        return total;
    }
    private void EnsureBattle()
    {
        var r = Run;
        if (r == null) return;
        if (r.equipmentBattle == null || r.equipmentBattle.node != r.nodeIndex)
        {
            r.equipmentBattle = new TravelRogueEquipmentBattleState
            {
                node = r.nodeIndex,
                rowWards = new List<TravelRogueEquipmentRowWard>()
            };
        }
        else if (r.equipmentBattle.rowWards == null)
        {
            r.equipmentBattle.rowWards = new List<TravelRogueEquipmentRowWard>();
        }
    }
    private static int EquipmentPower(TravelRoguePlant plant, int index)
    {
        if (plant == null || plant.data == null || plant.data.equipment == null || index < 0 || index >= plant.data.equipment.Count)
            return 1;
        var eq = plant.data.equipment[index];
        string src = (plant.data.equipmentSources != null && index < plant.data.equipmentSources.Count) ? plant.data.equipmentSources[index] : null;
        float scale = TravelRogueManager.Instance != null ? TravelRogueManager.Instance.PlantEquipmentScale(plant.data, src) : 1f;
        return Mathf.Max(1, Mathf.RoundToInt(scale));
    }
    private void HealCapped(TravelRoguePlant target, float amount, float cap, bool retainFraction = false)
    {
        if (target == null || target.Plant == null || target.Plant.thePlantHealth <= 0 || amount <= 0f) return;
        var st = State(target);
        var plant = target.Plant;
        float multiplier = HealingMultiplier(plant);
        float total = Mathf.Min(cap, amount * multiplier + (retainFraction && st != null ? st.healRemainder : 0f));
        int whole = Mathf.FloorToInt(total + 0.00001f);
        if (st != null) st.healRemainder = retainFraction ? Mathf.Max(0f, total - whole) : 0f;
        int heal = Mathf.Min(whole, plant.thePlantMaxHealth - plant.thePlantHealth);
        if (heal > 0) plant.Recover(Mathf.RoundToInt(heal / multiplier));
    }
    public float HealingMultiplier(Plant plant)
    {
        if (!OwnsCurrentBoard || plant == null || plant.board != board) return 1f;
        float mult = TravelRogueManager.Instance != null ? TravelRogueManager.Instance.InvestmentHealingMultiplier() : 1f;
        if (plant.TryGetComponent<TravelRoguePlant>(out var tp))
        {
            int hf = Count(tp, TravelRogueEquipmentId.HealingFlower, true);
            if (hf > 0) mult *= 1f + 0.35f * hf;
        }
        return Mathf.Max(0.1f, mult);
    }
    private void OnDestroy()
    {
        ClearGlobalStats();
        EventManager.RemoveListener(GameEvent.OnPlantDeath, OnPlantDeath);
        EventManager.RemoveListener(GameEvent.OnPlantInjured, OnPlantInjured);
        EventManager.RemoveListener(GameEvent.OnPlantRecover, OnPlantRecovered);
        EventManager.RemoveListener(GameEvent.OnZombieDamaged, OnZombieDamaged);
        if (Instance == this) Instance = null;
    }
    private void OnPlantDeath(object value)
    {
        if (value is Plant p && p.TryGetComponent<TravelRoguePlant>(out var tp))
            activePlants.Remove(tp);
    }
    private void OnPlantInjured(object value)
    {
        if (!InCombat) return;
        Plant p = value as Plant;
        if (p == null || p.board != board || !p.TryGetComponent<TravelRoguePlant>(out var tp)) return;
        EnsureBattle();
        if (Battle == null) return;
        if (Count(tp, TravelRogueEquipmentId.WarGodShield, true) > 0)
            State(tp).rageUntil = Battle.time + 5f;
        int ward = Count(tp, TravelRogueEquipmentId.ForceFieldShield, false);
        int ultWard = Mathf.Max(0, Count(tp, TravelRogueEquipmentId.ForceFieldShield, true) - ward);
        if (ward > 0)
        {
            if (Battle.rowWards == null) Battle.rowWards = new List<TravelRogueEquipmentRowWard>();
            Battle.rowWards.Add(new TravelRogueEquipmentRowWard
            {
                row = p.thePlantRow,
                stacks = ward,
                ultimateStacks = ultWard,
                until = Battle.time + 6f
            });
        }
    }
    private void OnPlantRecovered(object value)
    {
        if (!InCombat) return;
        Plant p = value as Plant;
        if (p == null || p.board != board || !p.TryGetComponent<TravelRoguePlant>(out var tp)) return;
        if (Count(tp, TravelRogueEquipmentId.LightPistol, true) > 0 && Battle != null)
        {
            var st = State(tp);
            st.pistolUntil = Battle.time + 5f;
            st.pistolStacks = Mathf.Min(8, st.pistolStacks + 1);
            tp.RefreshStats();
        }
    }
    private void OnZombieDamaged(object value)
    {
        if (!InCombat || !(value is DamageInfo info) || info.damage <= 0
            || info.zombie == null || info.zombie.board != board) return;
        EnsureBattle();
        var battle = Battle;
        if (battle == null || info.zombie.isMindControlled) return;
        CollectPlants();
        int scythes = activePlants.Sum(p => Count(p, TravelRogueEquipmentId.BloodScythe, true));
        int cannons = activePlants.Sum(p => Count(p, TravelRogueEquipmentId.SupportHandCannon, true));
        if (scythes > 0)
        {
            if (battle.pendingHealDamage <= 0) battle.healReady = battle.time + 1f;
            battle.pendingHealDamage += (double)info.damage * scythes;
        }
        if (cannons > 0)
        {
            if (battle.pendingSupportDamage <= 0) battle.supportReady = battle.time + 1f;
            battle.pendingSupportDamage += (double)info.damage * cannons;
        }
    }
    public void RefreshGlobalStats()
    {
        if (!OwnsCurrentBoard || Run == null) return;
        globalTravel = TravelMgr.Instance;
        var currentData = globalTravel != null ? globalTravel.data : null;
        if (!ReferenceEquals(globalTravelData, currentData))
        {
            ClearGlobalStats();
            globalTravelData = currentData;
        }
        int lightSwordStacks = ActiveEquipmentCount(TravelRogueEquipmentId.LightSword, true);
        float wantLucky = 0.08f * lightSwordStacks;
        if (globalTravelData != null)
        {
            globalTravelData.moreLuckyStrike = Mathf.Max(0f, globalTravelData.moreLuckyStrike - appliedLuckyStrike + wantLucky);
            appliedLuckyStrike = wantLucky;
        }
    }
    public void RefreshHealthAura(Plant plant)
    {
        if (!OwnsCurrentBoard || plant == null || plant.board != board) return;
        int stacks = ActiveEquipmentCount(TravelRogueEquipmentId.LifeFlowerII, true);
        ApplyHealthAura(plant, stacks);
    }
    private void SettleDamageRecovery(List<TravelRoguePlant> plants)
    {
        var battle = Battle;
        if (battle == null || plants.Count == 0) return;
        if (battle.pendingHealDamage > 0 && battle.time >= battle.healReady)
        {
            int scythes = plants.Sum(p => Count(p, TravelRogueEquipmentId.BloodScythe, true));
            float share = (float)(battle.pendingHealDamage * 0.01 / plants.Count);
            battle.pendingHealDamage = 0;
            if (scythes > 0)
                foreach (var target in plants)
                    HealCapped(target, share, target.Plant.thePlantMaxHealth * 0.1f * scythes, true);
        }
        if (battle.pendingSupportDamage > 0 && battle.time >= battle.supportReady)
        {
            int cannons = plants.Sum(p => Count(p, TravelRogueEquipmentId.SupportHandCannon, true));
            int pieces = plants.Sum(p => Count(p, TravelRogueEquipmentId.SupportHandCannon));
            float share = (float)(battle.pendingSupportDamage * 0.01 / plants.Count);
            battle.pendingSupportDamage = 0;
            if (cannons == 0) return;
            float shieldLimit = (Run.nodeIndex + 1) * 1000f * pieces;
            foreach (var target in plants)
            {
                var plant = target.Plant;
                var state = State(target);
                float cap = Mathf.Min(plant.thePlantMaxHealth * 0.1f * cannons, Mathf.Max(0f, shieldLimit - plant.shieldHealth));
                float amount = Mathf.Min(cap, share + state.shieldRemainder);
                int whole = Mathf.FloorToInt(amount + 0.00001f);
                state.shieldRemainder = Mathf.Max(0f, amount - whole);
                if (whole > 0) plant.GetShield(whole);
            }
        }
    }
    public float SpeedBonus(TravelRoguePlant plant)
    {
        if (plant == null || plant.Plant == null || plant.Plant.board != board || !InCombat) return 0f;
        float bonus = TimedBonus(plant, TravelRogueEquipmentId.TacticalHandCannonII, 0.05f);
        int multi = Count(plant, TravelRogueEquipmentId.MultifunctionShield, true);
        if (multi > 0)
        {
            float colRatio = Mathf.Clamp01(1f - plant.Plant.thePlantColumn / 8f);
            bonus += colRatio * 0.5f * multi;
        }
        int pistol = Count(plant, TravelRogueEquipmentId.LightPistol, true);
        if (pistol > 0 && Battle != null)
        {
            var st = State(plant);
            if (st.pistolUntil > Battle.time)
                bonus += 0.25f * Mathf.Max(1, st.pistolStacks) * pistol;
        }
        return bonus;
    }
    private TravelRogueEquipmentPlantState State(TravelRoguePlant plant)
    {
        if (plant == null || plant.data == null) return null;
        int node = Run != null ? Run.nodeIndex : 0;
        if (plant.data.combat == null || plant.data.combat.node != node)
            plant.data.combat = new TravelRogueEquipmentPlantState { node = node };
        return plant.data.combat;
    }
    public float TakenMultiplier(TravelRoguePlant plant)
    {
        if (!OwnsCurrentBoard || plant == null || plant.Plant == null || plant.Plant.board != board) return 1f;
        float mult = 1f;
        int multi = Count(plant, TravelRogueEquipmentId.MultifunctionShield, true);
        if (multi > 0)
        {
            float colRatio = Mathf.Clamp01(plant.Plant.thePlantColumn / 8f);
            mult *= Mathf.Max(0.2f, 1f - colRatio * 0.5f * multi);
        }
        if (Battle != null && Battle.rowWards != null)
        {
            for (int i = 0; i < Battle.rowWards.Count; i++)
            {
                var w = Battle.rowWards[i];
                if (w != null && w.row == plant.Plant.thePlantRow && w.until > Battle.time)
                    mult *= Mathf.Pow(0.7f, w.stacks) * Mathf.Pow(0.4f, w.ultimateStacks);
            }
        }
        return Mathf.Max(0.1f, mult);
    }
    public void Tick(float deltaTime)
    {
        if (!InCombat || Run == null)
        {
            wasInCombat = false;
            return;
        }
        EnsureBattle();
        var battle = Battle;
        if (!wasInCombat)
        {
            wasInCombat = true;
            RefreshGlobalStats();
        }
        if (battle != null)
        {
            battle.time += Mathf.Max(0f, deltaTime);
            if (battle.rowWards != null)
                battle.rowWards.RemoveAll(w => w == null || w.until <= battle.time);
        }
        refreshTimer += deltaTime;
        if (refreshTimer >= 0.5f)
        {
            refreshTimer = 0f;
            CollectPlants();
            for (int i = 0; i < activePlants.Count; i++)
            {
                var tp = activePlants[i];
                if (tp == null || tp.Plant == null) continue;
                int lifeLight = Count(tp, TravelRogueEquipmentId.LifeLight, true);
                if (lifeLight > 0)
                {
                    var st = State(tp);
                    if (battle != null && battle.time >= st.lifeReady)
                    {
                        st.lifeReady = battle.time + 8f;
                        int sunGain = 25 * lifeLight;
                        if (board != null) board.theSun += sunGain;
                        HealCapped(tp, tp.Plant.thePlantMaxHealth * 0.08f * lifeLight, tp.Plant.thePlantMaxHealth, true);
                    }
                }
                int healFlower = Count(tp, TravelRogueEquipmentId.HealingFlower, true);
                if (healFlower > 0 && battle != null)
                {
                    HealCapped(tp, tp.Plant.thePlantMaxHealth * 0.03f * healFlower * 0.5f, tp.Plant.thePlantMaxHealth, true);
                }
                int absHeat = Count(tp, TravelRogueEquipmentId.AbsoluteHeat, true);
                if (absHeat > 0 && battle != null && battle.time >= battle.absoluteHeatReady)
                {
                    battle.absoluteHeatReady = battle.time + 5f;
                    var b = board != null ? board : Board.Instance;
                    if (b != null && b.zombieArray != null)
                    {
                        foreach (var zgo in b.zombieArray)
                        {
                            if (zgo != null && zgo.TryGetComponent<Zombie>(out var z) && !z.isMindControlled)
                                z.SetJalaed();
                        }
                    }
                }
                tp.RefreshStats();
            }
            if (battle != null && (battle.pendingHealDamage > 0 || battle.pendingSupportDamage > 0))
                SettleDamageRecovery(activePlants);
        }
    }
    private float TimedBonus(TravelRoguePlant plant, TravelRogueEquipmentId id, float cap)
    {
        int cnt = Count(plant, id, true);
        if (cnt <= 0 || Battle == null) return 0f;
        int steps = Mathf.FloorToInt(Battle.time / 10f);
        return Mathf.Min(cap * 10f, steps * cap) * cnt;
    }
    private void Update()
    {
        if (!TravelRogueManager.IsLevel) return;
        if (GameAPP.theGameStatus == 0)
            Tick(Time.deltaTime);
    }

    public static void TryRedirectShieldDamage(Plant victim, ref int damage)
    {
        if (victim == null || damage <= 1) return;
        var b = victim.board != null ? victim.board : Board.Instance;
        if (b == null || b.plantArray == null) return;
        for (int i = 0; i < b.plantArray.Length; i++)
        {
            var go = b.plantArray[i];
            if (go == null) continue;
            var carrier = go.GetComponent<Plant>();
            if (carrier == null || carrier == victim || carrier.thePlantHealth <= 1) continue;
            if (Mathf.Abs(carrier.thePlantRow - victim.thePlantRow) <= 1 &&
                Mathf.Abs(carrier.thePlantColumn - victim.thePlantColumn) <= 1 &&
                TravelRoguePlant.HasEnergyShield(carrier))
            {
                int transferred = damage / 2;
                if (transferred > 0)
                {
                    carrier.thePlantHealth = Mathf.Max(1, carrier.thePlantHealth - transferred);
                    damage -= transferred;
                }
                return;
            }
        }
    }
}

