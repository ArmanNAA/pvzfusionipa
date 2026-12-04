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
    public abstract class GeneralBuff : BaseBuff
    {
        protected PlantType plantType;
        protected Quality randomQuality;

        public float GrantedAmount { get; protected set; }
        public override int MaxCount => 1000;
        public override Quality Rarity => randomQuality;
        public override PlantType ShowType => plantType;

        protected GeneralBuff()
        {
        }

        public void ForceSetQuality(Quality quality)
        {
            randomQuality = quality;
        }

        protected ValueTuple<float, float> GetAmountRange(float baseAmount)
        {
            var sm = ShootingManager.Instance;
            if (Rarity == Quality.random)
            {
                float min = sm != null ? sm.GetQualityValue(baseAmount, Quality.Default) : baseAmount;
                float max = sm != null ? sm.GetQualityValue(baseAmount, Quality.diamond) : baseAmount * 5f;
                return new ValueTuple<float, float>(min, max);
            }
            float val = sm != null ? sm.GetQualityValue(baseAmount, Rarity) : baseAmount;
            return new ValueTuple<float, float>(val, val);
        }

        internal static string FormatExpectedDamageGain(float currentMultiplier, float addedMultiplier)
        {
            float safeCurrent = Mathf.Abs(currentMultiplier) > 0.0001f ? currentMultiplier : 1f;
            return string.Format("期望收益：{0:0.##}%总伤害加成", (addedMultiplier / safeCurrent) * 100f);
        }

        protected string DescribeBonus(float baseAmount, float currentBonus, string bonusName)
        {
            var range = GetAmountRange(baseAmount);
            float avg = (range.Item1 + range.Item2) * 0.5f;
            string gainText = Rarity == Quality.random ? "随机" : string.Format("{0:F0}%", avg * 100f);
            string expected = FormatExpectedDamageGain(1f + currentBonus, avg);
            return string.Format("{0}获得{1}{2}\n当前增幅：{3:F0}%\n{4}",
                Lawnf.GetName(ShowType), gainText, bonusName, currentBonus * 100f, expected);
        }
    }
}
