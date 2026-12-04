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
    public class HypnoEmperor : BaseConfig
    {
        private class CountBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)900;
            public override string Title => "强化：数量";
            public override string Description => "每次召唤多生成一只僵尸";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;

            public CountBuff() { }

            public override void OnGet()
            {
                SafeModify(p => p.AddShootingLevel(1));
            }
        }

        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)900;
            public override string Title => "质变：精英";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)12012, out var desc) ? desc : string.Empty;
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;

            public SuperBuff() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12012);
            }
        }

        public override PlantType PlantType => (PlantType)900;
        public override string Role => "输出/辅助";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new SpeedBuff(PlantType), new CountBuff(), new SuperBuff() };

        public HypnoEmperor() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            TravelMgr.Instance?.GetNormalBuff((AdvBuff)0);
            TravelMgr.Instance?.GetNormalBuff((AdvBuff)1);
            if (plant is global::HyponoEmperor he)
                he.onSummon = z => { if (z != null) z.theSpeed *= 1.5f; };
        }
    }
}