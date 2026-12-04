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
    public class UltimateCorn : BaseConfig
    {
        private class ExtraDamageBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)943;
            public override string Title => "强化：撕裂";
            public override string Description => "黑洞会对附近的僵尸造成伤害，每拥有一个该词条，伤害比例增加100%";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;
            public override int MaxCount => 10;

            public ExtraDamageBuff() { }

            public override void OnGet()
            {
                SafeModify(p => p.AddShootingLevel(1));
            }
        }

        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)943;
            public override string Title => "质变：引力";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)12007, out var desc) ? desc : string.Empty;
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperBuff() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12007);
            }
        }

        public override PlantType PlantType => (PlantType)943;
        public override string Role => "辅助";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new ExtraDamageBuff(), new SuperBuff() };

        public UltimateCorn() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.AddSpeed(3f);
            TravelMgr.Instance?.GetUltiBuff((UltiBuff)4);
            Butter(plant);
        }
        private void Butter(Plant plant)
        {
            ButterAsync(plant).Forget();
        }
        private async UniTaskVoid ButterAsync(Plant plant)
        {
            if (plant == null) return;
            var token = plant.GetCancellationTokenOnDestroy();
            while (plant != null && !token.IsCancellationRequested)
            {
                var st = plant.GetExtraState();
                if (st != null) st.butterP = 2;
                await UniTask.Yield(PlayerLoopTiming.FixedUpdate, token);
            }
        }
    }
}