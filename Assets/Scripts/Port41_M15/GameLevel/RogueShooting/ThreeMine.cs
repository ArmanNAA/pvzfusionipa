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
    public class ThreeMine : BaseConfig
    {
        private class ExplodeBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)1240;
            public override string Title => "质变：爆破";
            public override string Description => "发射的子弹升级为爆破子弹";
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public ExplodeBuff() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12003);
            }
        }

        private class UniqueUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)1240;
            public override string Title => "强化：持久";
            public override string Description => PlantName + "大招持续时间+5秒";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;

            public UniqueUpgrade() { }

            public override void OnGet()
            {
                if (ShootingManager.Instance != null && ShootingManager.Instance.TryGetPlant(ShowType, out var plant))
                    plant.AddAttributeFloat(5f);
            }
        }

        public override PlantType PlantType => (PlantType)1240;
        public override string Role => "输出";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new SpeedBuff(PlantType), new UniqueUpgrade(), new ExplodeBuff() };

        public ThreeMine() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(14, 19f, false, null);
        }
    }
}