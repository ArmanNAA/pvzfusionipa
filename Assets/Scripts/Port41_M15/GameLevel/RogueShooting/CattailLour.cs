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
    public class CattailLour : BaseConfig
    {
        private class FlySupply : BaseBuff
        {
            public override PlantType ShowType => (PlantType)926;
            public override string Title => "强化：小队";
            public override string Description => "每3秒自动生成一个僚机，攻速加成可缩短这个间隔";
            public override Quality Rarity => (Quality)2;

            public FlySupply() { }

            public override void OnGet()
            {
                var p = Plant;
                if (p != null)
                {
                    p.AddShootingLevel(1);
                    p.attributeCountdown = Mathf.Min(p.attributeCountdown <= 0f ? 0.5f : p.attributeCountdown, 0.5f);
                }
            }
        }

        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)926;
            public override string Title => "质变：弹药";
            public override string Description => "获得词条：特制弹药、一针见血";
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperBuff() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)16);
            }
        }

        public override PlantType PlantType => (PlantType)926;
        public override string Role => "输出";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new SpeedBuff(PlantType), new FlySupply(), new SuperBuff() };

        public CattailLour() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(14, 1f, false, null);
        }
    }
}