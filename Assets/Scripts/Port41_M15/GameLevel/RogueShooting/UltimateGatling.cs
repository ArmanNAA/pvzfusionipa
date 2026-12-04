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
    public class UltimateGatling : BaseConfig
    {
        private class CherryCurse : CurseBuff
        {
            public override PlantType ShowType => (PlantType)901;
            public override string Title => "诅咒：争强好胜";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)15002, out var desc) ? desc : string.Empty;

            public CherryCurse() { }

            public override void OnGet()
            {
                RunCherryCurseAsync().Forget();
            }
            private static async UniTaskVoid RunCherryCurseAsync()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)15002);
                long initialDamage = 0;
                var b0 = Board.Instance;
                if (b0?.damageReporter?.ReportDic != null)
                    b0.damageReporter.ReportDic.TryGetValue((PlantType)901, out initialDamage);
                var token = b0 != null ? b0.GetCancellationTokenOnDestroy() : CancellationToken.None;
                while (!token.IsCancellationRequested)
                {
                    await UniTask.Delay(1000, cancellationToken: token);
                    if (token.IsCancellationRequested) return;
                    var b = Board.Instance;
                    if (b?.damageReporter?.ReportDic != null
                        && b.damageReporter.ReportDic.TryGetValue((PlantType)901, out var dmg)
                        && dmg > initialDamage + 300000000L)
                    {
                        TravelMgr.Instance?.GetNormalBuff((AdvBuff)15003);
                        TravelMgr.Instance?.data?.advBuffs?.Remove((AdvBuff)15002);
                        return;
                    }
                }
            }

        }

        private class SuperForceUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)901;
            public override string Title => "质变：力量";
            public override string Description => "获得词条力大砖飞：植物造成的樱桃爆炸伤害x3";
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperForceUpgrade() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetUltiBuff((UltiBuff)2);
            }
        }

        private class UniqueUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)901;
            public override string Title => "强化：弹道";
            public override string Description => PlantName + "每次攻击多发射一发子弹";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;

            public UniqueUpgrade() { }

            public override void OnGet()
            {
                if (ShootingManager.Instance != null && ShootingManager.Instance.TryGetPlant((PlantType)901, out var plant))
                    plant.AddAttributeCount(1);
            }
        }

        public override PlantType PlantType => (PlantType)901;
        public override string Role => "输出";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new SpeedBuff(PlantType), new UniqueUpgrade(), new SuperForceUpgrade(), new CherryCurse() };

        public UltimateGatling() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(14, 1f, false, null);
        }
    }
}