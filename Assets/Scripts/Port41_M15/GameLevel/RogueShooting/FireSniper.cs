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
    public class FireSniper : BaseConfig
    {
        private class SuperUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)1167;
            public override string Title => "质变：烈焰迸发";
            public override string Description => PlantName + "的火墙顶点数加2";
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperUpgrade() { }

            public override void OnGet()
            {
                SafeModify(p => { if (p is global::FireSniper fs) fs.restPointCount += 2; });
            }
        }

        private class UniqueUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)1167;
            public override string Title => "强化：密集火焰";
            public override string Description => PlantName + "的火墙密度+3\n需要重新手动建立火墙";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;

            public UniqueUpgrade() { }

            public override void OnGet()
            {
                SafeModify(p => { if (p is global::FireSniper fs) fs.AddWallCount(); });
            }
        }

        public override PlantType PlantType => (PlantType)1167;
        public override string Role => "输出";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new SpeedBuff(PlantType), new UniqueUpgrade(), new SuperUpgrade() };

        public FireSniper() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            if (plant is global::FireSniper fs) fs.restPointCount += 2;
            plant.ModifyDamage(14, 1f, false, null);
            plant.thePlantAttackInterval = 1f;
        }
    }
}