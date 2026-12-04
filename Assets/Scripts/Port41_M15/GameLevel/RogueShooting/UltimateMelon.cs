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
    public class UltimateMelon : BaseConfig
    {
        private class SuperUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)914;
            public override string Title => "质变：蒜毒骤发";
            public override string Description => "获得2级词条：蒜毒骤发";
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;
            public override bool CanAppear => !Lawnf.TravelUltimate((UltiBuff)13);

            public SuperUpgrade() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetUltiBuff((UltiBuff)13);
            }
        }

        private class UniqueUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)914;
            public override string Title => "强化：散射";
            public override string Description => PlantName + "连射、散射概率增加12%";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;
            public override int MaxCount => 5;

            public UniqueUpgrade() { }

            public override void OnGet()
            {
                if (ShootingManager.Instance != null && ShootingManager.Instance.TryGetPlant((PlantType)914, out var plant))
                    plant.AddAttributeCount(12);
            }
        }

        public override PlantType PlantType => (PlantType)914;
        public override string Role => "输出";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new SpeedBuff(PlantType), new UniqueUpgrade(), new SuperUpgrade(), new StarUpBuff((PlantType)914) };

        public UltimateMelon() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(14, 5f, false, null);
            plant.AddSpeed(1f);
        }
    }
}