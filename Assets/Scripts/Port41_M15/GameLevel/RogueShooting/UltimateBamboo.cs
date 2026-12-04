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
    public class UltimateBamboo : BaseConfig
    {
        private class DefenceBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)980;
            public override string Title => "强化：坚韧";
            public override string Description => "坚韧增加30%\n坚韧越高，撞击僵尸后使僵尸受到的伤害越高，自身受到的伤害越低";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;
            public override int MaxCount => 10;

            public DefenceBuff() { }

            public override void OnGet()
            {
                SafeModify(p => p.AddShootingLevel(1));
            }
        }

        private class HealthBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)980;
            public override string Title => "强化：生命";
            public override string Description => "生命值上限+50%";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;
            public override int MaxCount => 10;

            public HealthBuff() { }

            public override void OnGet()
            {
                SafeModify(p => p.ModifyHealth(13, 2.5f, true));
            }
        }

        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)980;
            public override string Title => "质变：大运";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)12015, out var desc) ? desc : string.Empty;
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperBuff() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12029);
                BambooFlyAsync().Forget();
            }
            private async UniTaskVoid BambooFlyAsync()
            {
                var plant = Plant;
                if (plant == null) return;
                var token = plant.GetCancellationTokenOnDestroy();
                while (plant != null && !token.IsCancellationRequested)
                {
                    await UniTask.Yield(PlayerLoopTiming.FixedUpdate, token);
                }
            }

        }

        public override PlantType PlantType => (PlantType)980;
        public override string Role => "防御";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new SpeedBuff(PlantType), new DefenceBuff(), new HealthBuff(), new SuperBuff() };

        public UltimateBamboo() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(14, 1f, false, null);
        }
    }
}