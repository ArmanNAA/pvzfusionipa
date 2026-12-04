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
    public class UltimateSpruce : BaseConfig
    {
        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)947;
            public override string Title => "质变：固甲摧锋";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)12019, out var desc) ? desc : string.Empty;
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperBuff() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12019);
            }
        }

        private class UniqueBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)947;
            public override string Title => "强化：延时";
            public override string Description => "子弹飞行时间+1秒，每飞行1秒，造成的伤害增加10%";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;

            public UniqueBuff() { }

            public override void OnGet()
            {
                SafeModify(p => p.AddShootingLevel(1));
            }
        }

        public override PlantType PlantType => (PlantType)947;
        public override string Role => "输出";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new SpeedBuff(PlantType), new UniqueBuff(), new SuperBuff() };

        public UltimateSpruce() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(14, 1f, false, null);
        }
    }
}