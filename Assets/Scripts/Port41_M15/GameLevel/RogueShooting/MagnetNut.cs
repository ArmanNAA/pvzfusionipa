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
    public class MagnetNut : BaseConfig
    {
        private class BaseUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)1279;
            public override string Title => "进化：究极";
            public override string Description => "磁力坚果的基础伤害x3";
            public override Quality Rarity => (Quality)1;
            public override int MaxCount => 1;

            public BaseUpgrade() { }

            public override void OnGet()
            {
                SafeModify(p => p.SetPlantStatus((PlantStatus)25));
            }
        }

        private class BulletCurse : CurseBuff
        {
            public override PlantType ShowType => (PlantType)1279;
            public override string Title => "诅咒：千锤百炼";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)15006, out var desc) ? desc : string.Empty;

            public BulletCurse() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)15006);
            }
        }

        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)1279;
            public override string Title => "质变：杀戮光环";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)12022, out var desc) ? desc : string.Empty;
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperBuff() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12022);
            }
        }

        private class UniqueUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)1279;
            public override string Title => "强化：杀戮";
            public override string Description => "子弹旋转半径提高12%，旋转速度提高80%";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;

            public UniqueUpgrade() { }

            public override void OnGet()
            {
                SafeModify(p => p.AddShootingLevel(1));
            }
        }

        public override PlantType PlantType => (PlantType)1279;
        public override string Role => "输出/辅助";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new BaseUpgrade(), new DamageBuff(PlantType), new SpeedBuff(PlantType), new UniqueUpgrade(), new SuperBuff(), new BulletCurse() };

        public MagnetNut() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            if (plant is global::MagnetNut mn) mn.maxBulletCount = Math.Max(mn.maxBulletCount, 1000);
            MagnetNutRoutineAsync(plant).Forget();
        }
        private async UniTaskVoid MagnetNutRoutineAsync(Plant plant)
        {
            if (plant == null) return;
            var token = plant.GetCancellationTokenOnDestroy();
            while (plant != null && !token.IsCancellationRequested)
            {
                await UniTask.Delay(500, cancellationToken: token);
                if (plant == null) return;
                if (plant is global::MagnetNut mn && (mn.Full || mn.GetPlantStatus() == (PlantStatus)25) && CreateBullet.Instance != null)
                {
                    var target = Lawnf.GetNearestZombie(plant.transform.position, plant.thePlantRow, 14f);
                    if (target != null && target.theStatus != 1)
                    {
                        var go = CreateBullet.Instance.SetBullet(plant.transform.position.x + 0.3f, plant.transform.position.y + 0.3f, plant.thePlantRow, 0, 0);
                        if (go != null && go.TryGetComponent<Bullet>(out var b))
                            b.theBulletDamage = Mathf.RoundToInt(3.14159f * 100f * (1f + plant.GetAttributeFloat()));
                    }
                }
            }
        }
    }
}