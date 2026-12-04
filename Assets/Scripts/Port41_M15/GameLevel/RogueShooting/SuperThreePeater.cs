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
    public class SuperThreePeater : BaseConfig
    {
        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)919;
            public override string Title => "质变：百步穿杨";
            public override string Description => PlantName + "变为五线射手，子弹可无限穿透";
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperBuff() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12008);
            }
        }

        private class UniqueUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)919;
            public override string Title => "强化：红温";
            public override string Description => "红温伤害增幅提高60%";
            public override Quality Rarity => (Quality)2;
            public override bool Passive => true;

            public UniqueUpgrade() { }

            public override void OnGet()
            {
                ShootingManager.Instance?.GetNewPlant((PlantType)919);
            }
        }

        public override PlantType PlantType => (PlantType)919;
        public override string Role => "辅助";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new UniqueUpgrade(), new SuperBuff() };

        public SuperThreePeater() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(14, 1f, false, null);
            plant.ModifySpeed(3, 1f, false);
        }
    }
}