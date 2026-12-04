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
    public class UltimateBigChomper : BaseConfig
    {
        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)951;
            public override string Title => "质变：吞噬";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)12009, out var desc) ? desc : string.Empty;
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperBuff() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12009);
            }
        }

        private class UniqueUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)951;
            public override string Title => "强化：范围";
            public override string Description => PlantName + "范围+1";
            public override Quality Rarity => (Quality)2;

            public UniqueUpgrade() { }

            public override void OnGet()
            {
                if (ShootingManager.Instance != null && ShootingManager.Instance.TryGetPlant((PlantType)951, out var plant))
                    plant.AddAttributeFloat(2f);
            }
        }

        public override PlantType PlantType => (PlantType)951;
        public override string Role => "防御";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new SpeedBuff(PlantType), new UniqueUpgrade(), new SuperBuff() };

        public UltimateBigChomper() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant is global::Chomper c) c.swallowMaxCountDown = 2f;
        }
    }
}