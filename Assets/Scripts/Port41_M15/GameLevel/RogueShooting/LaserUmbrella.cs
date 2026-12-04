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
    public class LaserUmbrella : BaseConfig
    {
        private class ExplodeBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)937;
            public override string Title => "强化：能量";
            public override string Description => "能量上限+5000，能量恢复效率+300%，每次攻击额外附带等同于当前能量25%的伤害";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;
            public override int MaxCount => 10;

            public ExplodeBuff() { }

            public override void OnGet()
            {
                var p = Plant;
                if (p != null && p is global::LaserUmbrella lu)
                {
                    lu.maxTarget += 2;
                    p.AddAttributeCount(1);
                }
            }
        }

        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)937;
            public override string Title => "质变：光能盾牌";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)12006, out var desc) ? desc : string.Empty;
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperBuff() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12006);
            }
        }

        public override PlantType PlantType => (PlantType)937;
        public override string Role => "输出/辅助";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new SpeedBuff(PlantType), new ExplodeBuff(), new SuperBuff() };

        public LaserUmbrella() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(14, 1f, false, null);
            if (plant is global::LaserUmbrella lu) lu.maxTarget = Math.Max(lu.maxTarget + 2, 5);
        }
    }
}