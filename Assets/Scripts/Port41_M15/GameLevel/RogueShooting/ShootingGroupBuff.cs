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

namespace GameLevel.RogueShooting
{
    public class ShootingGroupBuff
    {
        private static readonly Dictionary<string, int> BaseWeights = new Dictionary<string, int>
        {
            { "木桩", 100 }, { "烈阳", 100 }, { "战锤", 100 }, { "裂空", 100 },
            { "明月", 100 }, { "硬化", 100 }, { "交易", 50 }, { "宝藏", 50 },
            { "全能", 50 }, { "系统", 25 }, { "业火", 100 }, { "光棱", 100 },
            { "天罚", 100 }, { "铁卫", 100 }, { "慎行", 100 },
        };
        private static readonly Dictionary<string, int> Weights = new Dictionary<string, int>
        {
            { "木桩", 100 }, { "烈阳", 100 }, { "战锤", 100 }, { "裂空", 100 },
            { "明月", 100 }, { "硬化", 100 }, { "交易", 100 }, { "宝藏", 100 },
            { "业火", 100 }, { "光棱", 100 }, { "天罚", 100 }, { "全能", 100 },
            { "铁卫", 100 }, { "慎行", 100 }, { "系统", 100 },
        };
        private static readonly HashSet<string> endlessDisabledGroups = new HashSet<string> { "系统" };
        private static readonly int BuffCount = Weights.Count;
        private static readonly Dictionary<string, AdvBuff[]> NameToBuffs = BuildNameToBuffs();

        private static bool IsEndless => ShootingManager.Instance != null && ShootingManager.Instance.endless;

        private static Dictionary<string, AdvBuff[]> BuildNameToBuffs()
        {
            var dict = new Dictionary<string, AdvBuff[]>();
            foreach (string name in Weights.Keys)
            {
                if (Enum.TryParse<AdvBuff>($"Shooting_{name}1", out var b1)
                    && Enum.TryParse<AdvBuff>($"Shooting_{name}2", out var b2)
                    && Enum.TryParse<AdvBuff>($"Shooting_{name}3", out var b3)
                    && Enum.TryParse<AdvBuff>($"Shooting_{name}Max", out var bMax))
                {
                    dict[name] = new[] { b1, b2, b3, bMax };
                }
            }
            return dict;
        }

        public ShootingGroupBuff()
        {
        }
        private static bool CanReceiveTacticMax(AdvBuff buffMax)
        {
            var sm = ShootingManager.Instance;
            if (sm == null) return true;
            return sm.IsTacticMaxUnlocked(buffMax);
        }
        private static int CountAcquiredBuffs(string name)
        {
            if (string.IsNullOrEmpty(name) || !NameToBuffs.TryGetValue(name, out var arr)) return 0;
            int cnt = 0;
            for (int i = 0; i < arr.Length; i++)
                if (Lawnf.TravelAdvanced(arr[i])) cnt++;
            return cnt;
        }
        internal static bool IsDisabledInCurrentRun(AdvBuff buff)
        {
            if (!IsEndless) return false;
            foreach (string group in endlessDisabledGroups)
            {
                if (NameToBuffs.TryGetValue(group, out var arr) && arr.Contains(buff))
                    return true;
            }
            return false;
        }
        private static float GetAdjustedWeight(string name)
        {
            if (string.IsNullOrEmpty(name) || !NameToBuffs.TryGetValue(name, out var arr)) return 0f;
            if (IsEndless && endlessDisabledGroups.Contains(name)) return 0f;
            if (Lawnf.TravelAdvanced(arr[3])) return 0f;
            if (CountAcquiredBuffs(name) == 3 && !CanReceiveTacticMax(arr[3])) return 0f;
            float weight = BaseWeights.TryGetValue(name, out var w) ? w : 100f;
            int otherGroups = Mathf.Max(1, BuffCount - 1);
            return CountAcquiredBuffs(name) switch
            {
                0 => weight,
                1 => weight * otherGroups / 2f,
                2 => weight * otherGroups / 3f,
                3 => weight * otherGroups / 7f,
                _ => 0f,
            };
        }
        private static Dictionary<string, int> GetAvailableWeights()
        {
            var res = new Dictionary<string, int>();
            foreach (var name in NameToBuffs.Keys)
            {
                int w = (int)GetAdjustedWeight(name);
                if (w > 0) res[name] = w;
            }
            return res;
        }
        public static void RegisterGeneralBuff(MultipleChoiceMenu menu, ShootingManager manager)
        {
            if (menu == null || manager == null || UnityEngine.Random.value >= 0.15f * manager.LuckyMultiplier)
                return;
            var avail = GetAvailableWeights();
            if (avail.Count == 0) return;

            if (UnityEngine.Random.value < 0.05f * manager.LuckyMultiplier)
            {
                menu.RegisterOption("通用战术", "从多个选项中自选一种战术词条", () =>
                {
                    menu.actionOnExit += () => ShowGeneralBuffMenu(manager);
                }, frameType: Quality.diamond);
                return;
            }

            RegisterGeneralBuffGroup(menu, NameToBuffs[RollGroup(avail)]);
        }

        private static string RollGroup(Dictionary<string, int> available)
        {
            int roll = UnityEngine.Random.Range(0, available.Values.Sum());
            foreach (var entry in available)
            {
                roll -= entry.Value;
                if (roll < 0) return entry.Key;
            }
            return available.Keys.First();
        }

        private static void RegisterGeneralBuffGroup(MultipleChoiceMenu menu, AdvBuff[] tiers,
            ShootingManager submenuOwner = null)
        {
            int tier = Array.FindIndex(tiers, buff => !Lawnf.TravelAdvanced(buff));
            if (tier < 0 || (tier == 3 && !CanReceiveTacticMax(tiers[tier]))) return;
            AdvBuff picked = tiers[tier];
            string full = TravelMgr.Instance != null ? TravelMgr.Instance.GetText(picked) : picked.ToString();
            string title = Lawnf.Before(full, "：");
            string desc = Lawnf.After(full, "：");
            if (string.IsNullOrEmpty(title)) title = picked.ToString();
            if (string.IsNullOrEmpty(desc)) desc = full;
            menu.RegisterOption(title, desc, () =>
            {
                if (submenuOwner != null)
                {
                    if (!submenuOwner.IsActiveBuffMenu(menu)) return;
                    menu.PopMenu();
                }
                TravelMgr.Instance?.GetNormalBuff(picked);
            }, frameType: tier == 3 ? Quality.diamond : Quality.gold);
        }

        private static void ShowGeneralBuffMenu(ShootingManager manager)
        {
            var available = GetAvailableWeights();
            if (available.Count == 0 || manager == null || !manager.TryOpenBuffMenu(out var menu)) return;
            for (int i = 0; i < 3 && available.Count > 0; i++)
            {
                string name = RollGroup(available);
                available.Remove(name);
                RegisterGeneralBuffGroup(menu, NameToBuffs[name], manager);
            }
            menu.SetCancelable(false);
            menu.SetRefreshable(false);
            menu.RegisterWindow(Mathf.Max(1, menu.OptionCount));
        }
    }
}
