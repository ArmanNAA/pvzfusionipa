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
    public class NuclearSquash : BaseConfig
    {
        private class DuringBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)965;
            public override string Title => "强化：王从天降";
            public override string Description => "辐射持续时间+1秒";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;

            public DuringBuff() { }

            public override void OnGet()
            {
                if (ShootingManager.Instance != null && ShootingManager.Instance.TryGetPlant((PlantType)965, out var plant))
                    plant.AddShootingLevel(1);
            }
        }

        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)965;
            public override string Title => "质变：专武登场";
            public override string Description => "获得一个窝瓜南瓜，小窝瓜的爆炸范围增加，专属词条可增加小窝瓜的伤害";
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;
            public override bool Passive => true;

            public SuperBuff() { }

            public override void OnGet()
            {
                ShootingManager.Instance?.GetNewPlant((PlantType)1202);
            }
        }

        public override PlantType PlantType => (PlantType)965;
        public override string Role => "输出";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DuringBuff() };

        public NuclearSquash() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(14, -0.85f, false, null);
        }
    }
}