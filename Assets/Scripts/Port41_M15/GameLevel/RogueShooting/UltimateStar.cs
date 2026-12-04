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
    public class UltimateStar : BaseConfig
    {
        private class StarCurse : CurseBuff
        {
            public override PlantType ShowType => (PlantType)909;
            public override string Title => "诅咒：壹肆叁柒";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)15000, out var desc) ? desc : string.Empty;

            public StarCurse() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)15000);
            }
        }

        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)909;
            public override string Title => "质变：幸运星";
            public override string Description => "大帝每60秒将会进行一次抽奖，死亡后重新计时，奖励品质会被幸运影响";
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperBuff() { }

            public override void OnGet()
            {
                AwardUpdate();
            }
            private void AwardUpdate() => AwardUpdateAsync().Forget();
            private async UniTaskVoid AwardUpdateAsync()
            {
                var plant = Plant;
                if (plant == null) return;
                var token = plant.GetCancellationTokenOnDestroy();
                while (plant != null && !token.IsCancellationRequested)
                {
                    await UniTask.Delay(6000, cancellationToken: token);
                    if (plant == null || ShootingManager.Instance == null) return;
                    var q = ShootingManager.Instance.GetRandomQuality();
                    var td = TravelMgr.Instance != null ? TravelMgr.Instance.data : null;
                    if (q == Quality.iridescent)
                    {
                        if (td != null) { td.damageAmplification += 0.3f; td.moreLuckyStrike += 0.5f; }
                        InGameText.Instance?.ShowText("大帝抽到了钻石奖：全体植物伤害增幅+30%，幸运一击伤害+50%", 3f, -400f);
                    }
                    else if (q == Quality.diamond)
                    {
                        if (td != null) { td.moreLuckyStrike += 0.5f; }
                        InGameText.Instance?.ShowText("大帝抽到了钻石奖：幸运一击率+20%，幸运一击伤害+50%", 3f, -400f);
                    }
                    else if (q == Quality.gold)
                    {
                        ShootingManager.Instance.QuickShowBuff();
                        InGameText.Instance?.ShowText("大帝抽到了黄金奖：立即获得一次选词条的机会", 3f, -400f);
                    }
                    else if (q == Quality.silver)
                    {
                        ShootingManager.Instance.refreshCount++;
                        InGameText.Instance?.ShowText("大帝抽到了白银奖：刷新次数+1", 3f, -400f);
                    }
                    else
                    {
                        Board.Instance?.AddLightLevel(1);
                        InGameText.Instance?.ShowText("大帝抽到了木头奖：全场光照等级+1", 3f, -400f);
                    }
                    GameAPP.PlaySound(UnityEngine.Random.Range(0, 3));
                }
            }

        }

        private class UniqueUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)909;
            public override string Title => "强化：多功能";
            public override string Description => PlantName + "每轮攻击额外发射一轮多功能杨桃子弹";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;

            public UniqueUpgrade() { }

            public override void OnGet()
            {
                SafeModify(p => p.AddShootingLevel(1));
            }
        }

        public override PlantType PlantType => (PlantType)909;
        public override string Role => "输出";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new SpeedBuff(PlantType), new UniqueUpgrade(), new StarUpBuff((PlantType)909), new SuperBuff(), new StarCurse() };

        public UltimateStar() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(14, 6f, false, null);
        }
    }
}