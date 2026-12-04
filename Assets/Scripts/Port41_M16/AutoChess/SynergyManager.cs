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
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine.U2D;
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
using AutoChess;
using RhythmGame;
using RhythmGameEditor;
using VarietyFX;
using PVPScaryPot;
using HuaLun;
using UI;

namespace AutoChess
{
    public class SynergyManager : MonoBehaviour
    {
        public class SynergyConfig
        {
        public SynergyType synergyType;
        public string displayName;
        public int[] thresholds;
        public float[] level1Bonus;
        public float[] level2Bonus;
        public float[] level3Bonus;
        public string bonusDescription;
        
        public SynergyConfig() { }
        
        public float[] GetBonus(int level)
        {
            switch (level)
            {
                case 1: return level1Bonus;
                case 2: return level2Bonus;
                case 3: return level3Bonus;
                default: return null;
            }
        }

        public int GetLevel(int count)
        {
            if (thresholds == null) return 0;
            int lvl = 0;
            for (int i = 0; i < thresholds.Length; i++) if (count >= thresholds[i]) lvl = i + 1;
            return lvl;
        }

        }

        private Dictionary<SynergyType, int> currentSynergies = new Dictionary<SynergyType, int>();
        private Dictionary<SynergyType, int> activeSynergies = new Dictionary<SynergyType, int>();
        private Dictionary<PlantType, PlantData> plantDatas = new Dictionary<PlantType, PlantData>();
        private Dictionary<SynergyType, SynergyConfig> synergyConfigs = new Dictionary<SynergyType, SynergyConfig>();

        public event Action OnAllSynergiesRefreshed;
        public event Action<SynergyType, int> OnSynergyActivated;
        public event Action<SynergyType, int> OnSynergyChanged;
        public event Action<SynergyType> OnSynergyDeactivated;
        public IReadOnlyDictionary<SynergyType, int> ActiveSynergies => activeSynergies;
        public IReadOnlyDictionary<SynergyType, int> CurrentSynergies => currentSynergies;
        public static SynergyManager Instance { get; private set; }

        public SynergyManager()
        {
        }
        public void AddPlant(Plant plant)
        {
            if (plant == null) return;
            RecalculateAllSynergies();
        }
        public ValueTuple<float, float, float> ApplySynergyBonuses(PlantData plant, float baseAttack, float baseHP, float baseArmor)
        {
            float atkMul = 1f, hpMul = 1f, armAdd = 0f;
            if (plant == null) return (baseAttack, baseHP, baseArmor);
            foreach (var synergy in plant.Synergy)
            {
                if (!activeSynergies.ContainsKey(synergy)) continue;
                var b = GetSynergyBonus(synergy);
                if (b != null && b.Length > 0)
                {
                    atkMul += b[0];
                    if (b.Length > 1) hpMul += b[1];
                    if (b.Length > 2) armAdd += b[2];
                }
            }
            return (baseAttack * atkMul, baseHP * hpMul, baseArmor + armAdd);
        }
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            InitializeSynergies();
        }
        private void CheckSynergyActivation(SynergyType synergyType)
        {
            int cnt = GetSynergyCount(synergyType);
            int lvl = synergyConfigs.TryGetValue(synergyType, out var cfg) && cfg != null
                ? cfg.GetLevel(cnt)
                : 0;
            activeSynergies.TryGetValue(synergyType, out var oldLvl);
            if (lvl > 0)
            {
                activeSynergies[synergyType] = lvl;
                if (oldLvl == 0) OnSynergyActivated?.Invoke(synergyType, lvl);
                else if (oldLvl != lvl) OnSynergyChanged?.Invoke(synergyType, lvl);
            }
        }
        private void CheckSynergyDeactivation(SynergyType synergyType)
        {
            int cnt = GetSynergyCount(synergyType);
            int lvl = synergyConfigs.TryGetValue(synergyType, out var cfg) && cfg != null
                ? cfg.GetLevel(cnt)
                : 0;
            if (lvl <= 0 && activeSynergies.Remove(synergyType))
                OnSynergyDeactivated?.Invoke(synergyType);
        }
        public void ClearAllSynergies()
        {
            currentSynergies.Clear();
            activeSynergies.Clear();
            OnAllSynergiesRefreshed?.Invoke();
        }
        public List<ValueTuple<string, int, int, string>> GetActiveSynergiesInfo()
        {
            var res = new List<ValueTuple<string, int, int, string>>();
            foreach (var kv in activeSynergies)
            {
                var cfg = GetSynergyConfig(kv.Key);
                res.Add((cfg?.displayName ?? kv.Key.ToString(), GetSynergyCount(kv.Key), kv.Value, cfg?.bonusDescription ?? ""));
            }
            return res;
        }
        public float[] GetSynergyBonus(SynergyType synergyType)
        {
            int lvl = GetSynergyLevel(synergyType);
            if (lvl <= 0) return null;
            if (synergyConfigs.TryGetValue(synergyType, out var cfg) && cfg != null)
                return cfg.GetBonus(lvl);
            return new[] { 0.1f * lvl, 0.15f * lvl, 5f * lvl };
        }
        public SynergyConfig GetSynergyConfig(SynergyType synergyType)
        {
            return synergyConfigs.TryGetValue(synergyType, out var cfg) ? cfg : null;
        }
        public int GetSynergyCount(SynergyType synergyType)
        {
            return currentSynergies.TryGetValue(synergyType, out var cnt) ? cnt : 0;
        }
        public string GetSynergyInfo()
        {
            var sb = new StringBuilder();
            foreach (var item in GetActiveSynergiesInfo())
                sb.AppendLine($"{item.Item1} ({item.Item2}) Lv.{item.Item3}");
            return sb.ToString();
        }
        public int GetSynergyLevel(SynergyType synergyType)
        {
            if (activeSynergies.TryGetValue(synergyType, out var lvl)) return lvl;
            return GetSynergyConfig(synergyType)?.GetLevel(GetSynergyCount(synergyType)) ?? 0;
        }
        private void InitializeSynergies()
        {
            InitializeSynergyConfigs();
        }
        private void RegisterSynergy(SynergyType st, string displayName, int[] thresholds, float[] l1, float[] l2, float[] l3, string desc)
        {
            synergyConfigs[st] = new SynergyConfig
            {
                synergyType = st,
                displayName = displayName,
                thresholds = thresholds,
                level1Bonus = l1,
                level2Bonus = l2,
                level3Bonus = l3,
                bonusDescription = desc
            };
        }

        private void InitializeSynergyConfigs()
        {
            if (synergyConfigs.Count > 0) return;
            int[] oneTier = { 2 };
            int[] twoTiers = { 2, 4 };
            int[] threeTiers = { 2, 4, 6 };
            RegisterSynergy(SynergyType.None, "无", Array.Empty<int>(), new[] { 0f }, new[] { 0f }, new[] { 0f }, "无效果");
            RegisterSynergy(SynergyType.列车同行, "列车同行", threeTiers, new[] { 10f }, new[] { 20f }, new[] { 35f }, "前台植物攻击力+10%/20%/35%");
            RegisterSynergy(SynergyType.银河学者, "银河学者", threeTiers, new[] { 15f }, new[] { 30f }, new[] { 50f }, "技能伤害+15%/30%/50%");
            RegisterSynergy(SynergyType.盛会之星, "盛会之星", twoTiers, new[] { 10f, 0.1f }, new[] { 20f, 0.2f }, new[] { 30f, 0.3f }, "暴击率/暴击伤害+10%/20%/30%");
            RegisterSynergy(SynergyType.昼之半神, "昼之半神", oneTier, new[] { 100f }, new[] { 250f }, new[] { 500f }, "最大生命值+100/250/500");
            RegisterSynergy(SynergyType.夜之半神, "夜之半神", oneTier, new[] { 15f }, new[] { 30f }, new[] { 50f }, "攻击速度+15%/30%/50%");
            RegisterSynergy(SynergyType.巡海游侠, "巡海游侠", twoTiers, new[] { 20f }, new[] { 40f }, new[] { 70f }, "追击子弹伤害+20%/40%/70%");
            RegisterSynergy(SynergyType.公司, "公司", oneTier, new[] { 1f }, new[] { 2f }, new[] { 3f }, "击杀敌人金币+1/2/3");
            RegisterSynergy(SynergyType.仙舟, "仙舟", twoTiers, new[] { 0.1f }, new[] { 0.2f }, new[] { 0.35f }, "大招充能速度+10%/20%/35%");
            RegisterSynergy(SynergyType.狼狩, "狼狩", twoTiers, new[] { 10f }, new[] { 20f }, new[] { 35f }, "移动速度+10%/20%/35%");
            RegisterSynergy(SynergyType.贝洛伯格, "贝洛伯格", twoTiers, new[] { 15f }, new[] { 30f }, new[] { 50f }, "护甲+15/30/50");
            RegisterSynergy(SynergyType.星间旅人, "星间旅人", oneTier, new[] { 10f }, new[] { 20f }, new[] { 35f }, "全体伤害+10%/20%/35%");
            RegisterSynergy(SynergyType.星核猎手, "星核猎手", oneTier, new[] { 0.1f }, new[] { 0.2f }, new[] { 0.35f }, "暴击伤害+10%/20%/35%");
            RegisterSynergy(SynergyType.战技点_吞咽, "战技点 吞咽", twoTiers, new[] { 10f }, new[] { 20f }, new[] { 35f }, "吞噬伤害+10%/20%/35%");
            RegisterSynergy(SynergyType.减益, "减益", twoTiers, new[] { 5f }, new[] { 10f }, new[] { 15f }, "敌人攻击力-5%/10%/15%");
            RegisterSynergy(SynergyType.追击_追踪子弹, "追击 追踪子弹", threeTiers, new[] { 1f }, new[] { 2f }, new[] { 3f }, "追击子弹数量+1/2/3");
            RegisterSynergy(SynergyType.击破_快速射击, "击破 快速射击", twoTiers, new[] { 10f }, new[] { 20f }, new[] { 35f }, "攻击速度+10%/20%/35%");
            RegisterSynergy(SynergyType.护盾, "护盾", threeTiers, new[] { 50f }, new[] { 100f }, new[] { 200f }, "全体护盾+50/100/200");
            RegisterSynergy(SynergyType.持续伤害, "持续伤害", twoTiers, new[] { 5f }, new[] { 10f }, new[] { 15f }, "持续伤害+5%/10%/15%");
            RegisterSynergy(SynergyType.群攻, "群攻", twoTiers, new[] { 10f }, new[] { 20f }, new[] { 35f }, "范围伤害+10%/20%/35%");
            RegisterSynergy(SynergyType.燃血, "燃血", oneTier, new[] { 20f }, new[] { 40f }, new[] { 70f }, "低血量伤害+20%/40%/70%");
            RegisterSynergy(SynergyType.能量_金咖啡豆, "能量 金咖啡豆", oneTier, new[] { 10f }, new[] { 20f }, new[] { 35f }, "能量获取+10%/20%/35%");
            RegisterSynergy(SynergyType.治疗, "治疗", twoTiers, new[] { 10f }, new[] { 20f }, new[] { 35f }, "治疗效果+10%/20%/35%");
            RegisterSynergy(SynergyType.量子同频_冷却, "量子同频 冷却", oneTier, new[] { 10f }, new[] { 20f }, new[] { 30f }, "冷却缩减+10%/20%/30%");
        }
        private static readonly Dictionary<int, List<SynergyType>> PlantSynergies =
            AutoChessCatalogPlants.CreateAll60()
                .GroupBy(plant => (int)plant.PlantType)
                .ToDictionary(group => group.Key, group => group.First().Synergy);

        public void RecalculateAllSynergies()
        {
            currentSynergies.Clear();
            var board = GetComponent<Board>();
            if (board != null && board == Board.Instance)
            {
                foreach (var plant in Lawnf.GetAllPlants(board))
                {
                    if (plant == null || !plant.isActiveAndEnabled || plant.thePlantRow == 0
                        || !PlantSynergies.TryGetValue(plant.thePlantType, out var synergies)) continue;
                    foreach (var synergy in synergies)
                    {
                        if (synergy == SynergyType.None) continue;
                        currentSynergies[synergy] = GetSynergyCount(synergy) + 1;
                    }
                }
            }
            foreach (var syn in new List<SynergyType>(currentSynergies.Keys))
            {
                CheckSynergyActivation(syn);
                CheckSynergyDeactivation(syn);
            }
            foreach (var syn in new List<SynergyType>(activeSynergies.Keys))
                if (!currentSynergies.ContainsKey(syn)) CheckSynergyDeactivation(syn);
            OnAllSynergiesRefreshed?.Invoke();
        }
        public void RemovePlant(Plant plant)
        {
            if (plant == null) return;
            RecalculateAllSynergies();
        }
    }
}
