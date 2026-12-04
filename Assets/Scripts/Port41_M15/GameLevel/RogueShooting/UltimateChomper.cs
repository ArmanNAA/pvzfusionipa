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
    public class UltimateChomper : BaseConfig
    {
        private class SuperUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)903;
            public override string Title => "质变：噬化万军";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)12032, out var desc) ? desc : string.Empty;
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperUpgrade() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12032);
            }
        }

        private class UniqueUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)903;
            public override string Title => "强化：百分比伤害";
            public override string Description => PlantName + "百分比伤害+5%";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;

            public UniqueUpgrade() { }

            public override void OnGet()
            {
                if (ShootingManager.Instance != null && ShootingManager.Instance.TryGetPlant((PlantType)903, out var plant))
                    plant.AddAttributeCount(25);
            }
        }

        public override PlantType PlantType => (PlantType)903;
        public override string Role => "输出/防御";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new SpeedBuff(PlantType), new UniqueUpgrade(), new SuperUpgrade(), new StarUpBuff((PlantType)903) };

        public UltimateChomper() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(14, 3f, false, null);
        }
    }
}