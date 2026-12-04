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
    public class GoldMelon : BaseConfig
    {
        private class SuperUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)1142;
            public override string Title => "质变：人人有份";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)12018, out var desc) ? desc : string.Empty;
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperUpgrade() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12018);
            }
        }

        private class UniqueUpgrage : BaseBuff
        {
            public override PlantType ShowType => (PlantType)1142;
            public override string Title => "强化：财富";
            public override string Description => "每次攻击多掉落一枚钱币";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;

            public UniqueUpgrage() { }

            public override void OnGet()
            {
                SafeModify(p => p.AddShootingLevel(1));
            }
        }

        public override PlantType PlantType => (PlantType)1142;
        public override string Role => "输出";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new SpeedBuff(PlantType), new UniqueUpgrage(), new SuperUpgrade() };

        public GoldMelon() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(PlantDamageAdder.Shooting, 21f, false, null);
            plant.thePlantAttackInterval = 1f;
            EventManager.RemoveListener(GameEvent.OnPlantShoot, ShootGiveMoney);
            EventManager.AddListener_obj(GameEvent.OnPlantShoot, ShootGiveMoney);
            DelayedGoldCoinsAsync(plant).Forget();
        }
        private async UniTaskVoid DelayedGoldCoinsAsync(Plant plant)
        {
            var token = plant != null ? plant.GetCancellationTokenOnDestroy() : CancellationToken.None;
            for (int i = 0; i < 10; i++)
            {
                await UniTask.Delay(1000, cancellationToken: token);
                if (plant == null || boardInvalid(plant)) return;
                if (CreateItem.Instance != null)
                    CreateItem.Instance.SetCoin(plant.thePlantColumn, plant.thePlantRow, 0, 0, plant.transform.position);
            }
        }
        private static bool boardInvalid(Plant p) => p == null || p.thePlantHealth <= 0 || Board.Instance == null;
        private void ShootGiveMoney(object obj)
        {
            if (obj is Plant p && p.thePlantType == 1142 && ShootingManager.Instance != null && CreateItem.Instance != null)
            {
                var q = ShootingManager.Instance.GetRandomQuality();
                int coinType = q == Quality.iridescent || q == Quality.diamond ? 1 : (q == Quality.gold ? 0 : 0);
                CreateItem.Instance.SetCoin(p.thePlantColumn, p.thePlantRow, coinType, 0, p.transform.position);
                for (int i = 0; i < p.GetShootingLevel(); i++)
                    CreateItem.Instance.SetCoin(p.thePlantColumn, p.thePlantRow, 0, 0, p.transform.position);
            }
        }
    }
}