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
    public class ObsidianWallNut : BaseConfig
    {
        private class ShootBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)931;
            public override string Title => "质变：发射";
            public override string Description => "每次攻击在每行发射一发保龄球";
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public ShootBuff() { }

            public override void OnGet()
            {
                if (ShootingManager.Instance != null && ShootingManager.Instance.TryGetPlant(ShowType, out var plant))
                    plant.SetPlantStatus((PlantStatus)25);
            }
        }

        private class ShootCountBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)931;
            public override string Title => "强化：保龄球";
            public override string Description => "保龄球发射数量+1";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;

            public ShootCountBuff() { }

            public override void OnGet()
            {
                if (ShootingManager.Instance != null && ShootingManager.Instance.TryGetPlant(ShowType, out var plant))
                    plant.AddAttributeCount(1);
            }
        }

        public override PlantType PlantType => (PlantType)931;
        public override string Role => "输出/防御";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new SpeedBuff(PlantType), new ShootCountBuff(), new ShootBuff() };

        public ObsidianWallNut() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            TravelMgr.Instance?.GetNormalBuff((AdvBuff)21);
            UniqueUpdate(plant);
        }
        private void UniqueUpdate(Plant plant)
        {
            UniqueUpdateAsync(plant).Forget();
        }
        private async UniTaskVoid UniqueUpdateAsync(Plant plant)
        {
            if (plant == null) return;
            var token = plant.GetCancellationTokenOnDestroy();
            float timer = 1.5f;
            while (plant != null && !token.IsCancellationRequested)
            {
                timer -= Time.deltaTime * Mathf.Max(0.25f, plant.GetAttributeSpeed());
                if (timer <= 0f)
                {
                    timer = 1.5f;
                    int cnt = 1 + Mathf.Max(0, plant.GetAttributeCount());
                    if (plant.GetPlantStatus() == (PlantStatus)25)
                        CreateLoonNut2(plant, cnt);
                    else
                        CreateLoonNut(plant, cnt);
                }
                await UniTask.Yield(PlayerLoopTiming.FixedUpdate, token);
            }
        }
        private void CreateLoonNut(Plant plant, int count) => CreateLoonAsync(plant, count, 3000).Forget();
        private void CreateLoonNut2(Plant plant, int count) => CreateLoonAsync(plant, count, 3600).Forget();
        private async UniTaskVoid CreateLoonAsync(Plant plant, int count, int health)
        {
            if (plant == null) return;
            var token = plant.GetCancellationTokenOnDestroy();
            for (int i = 0; i < count; i++)
            {
                await UniTask.Delay(200, cancellationToken: token);
                if (plant == null) return;
                LoonManager.GetLoon(plant.thePlantRow);
            }
        }
    }
}