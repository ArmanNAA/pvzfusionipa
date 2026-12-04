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
    public class UltimateHypno : BaseConfig
    {
        private class BombEffect : BaseBuff
        {
            public override PlantType ShowType => (PlantType)924;
            public override string Title => "质变：定时炸弹";
            public override string Description => "获得词条：定时炸弹";
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public BombEffect() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)2009);
            }
        }

        private class HypnoEffect : BaseBuff
        {
            public override PlantType ShowType => (PlantType)924;
            public override string Title => "质变：普度众生";
            public override string Description => "获得词条：普度众生";
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public HypnoEffect() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetUltiBuff((UltiBuff)18);
            }
        }

        private class MindContolledBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)924;
            public override string Title => "强化：魅惑";
            public override string Description => "魅惑概率提高7.5%";
            public override Quality Rarity => (Quality)2;

            public MindContolledBuff() { }

            public override void OnGet()
            {
                if (ShootingManager.Instance != null && ShootingManager.Instance.TryGetPlant((PlantType)924, out var plant))
                    plant.AddAttributeFloat(0.075f);
            }
        }

        public override PlantType PlantType => (PlantType)924;
        public override string Role => "输出/辅助";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new SpeedBuff(PlantType), new MindContolledBuff(), new HypnoEffect(), new BombEffect() };

        public UltimateHypno() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            ReinforceHypnoAsync(plant).Forget();
        }
        private async UniTaskVoid ReinforceHypnoAsync(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(14, 1f, false, null);
            TravelMgr.Instance?.GetUltiBuff((UltiBuff)16);
            var token = plant.GetCancellationTokenOnDestroy();
            while (plant != null && !token.IsCancellationRequested)
            {
                plant.SetPlantStatus(PlantStatus.UltimateHypno_Charge3);
                plant.attributeCountdown = 10000000f;
                await UniTask.Yield(PlayerLoopTiming.FixedUpdate, token);
            }
        }
    }
}