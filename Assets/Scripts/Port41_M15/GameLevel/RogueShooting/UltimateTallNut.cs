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
    public class UltimateTallNut : BaseConfig
    {
        private class HolographicBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)913;
            public override string Title => "强化：分身";
            public override string Description => "每10秒（受速度增幅影响）\n在附近生成1个分身，上限1个\n多选提高上限";
            public override Quality Rarity => (Quality)2;

            public HolographicBuff() { }

            public override void OnGet()
            {
                SafeModify(p => p.AddShootingLevel(1));
            }
        }

        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)913;
            public override string Title => "质变：虚无黑曜";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)12024, out var desc) ? desc : string.Empty;
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;
            public override bool CanAppear => ShootingManager.Instance == null || ShootingManager.Instance.stage != 1 || (int)ShootingManager.Instance.scene1 != 31;

            public SuperBuff() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12024);
            }
        }

        public override PlantType PlantType => (PlantType)913;
        public override string Role => "防御";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new SpeedBuff(PlantType), new HolographicBuff(), new SuperBuff() };

        public UltimateTallNut() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            TallNutHoloAsync(plant).Forget();
        }
        private async UniTaskVoid TallNutHoloAsync(Plant plant)
            {
                if (plant == null) return;
                InGameText.Instance?.ShowText("黑高的自回血效率大幅提高，速度增幅可提高这一速度", 7f, -400f);
                var clones = new List<global::HolographicPlant>();
                var token = plant.GetCancellationTokenOnDestroy();
                while (plant != null && !token.IsCancellationRequested)
                {
                    await UniTask.Delay(6000, cancellationToken: token);
                    if (plant == null) return;
                    clones.RemoveAll(c => c == null);
                    int maxClones = 1 + Mathf.Max(0, plant.GetShootingLevel());
                    if (clones.Count < maxClones && CreatePlant.Instance != null)
                    {
                        var go = CreatePlant.Instance.SetPlant(Mathf.Min(8, plant.thePlantColumn + clones.Count + 1), plant.thePlantRow, (int)MixData.PlantType.HolographicPlant, isFreeSet: true);
                        if (go != null && go.TryGetComponent<global::HolographicPlant>(out var hp))
                        {
                            hp.HolographicType = PlantType;
                            clones.Add(hp);
                            InGameText.Instance?.ShowText("新的分身生成了", 3f, -400f);
                        }
                    }
                    plant.Recover(Mathf.RoundToInt(300f * Mathf.Max(1f, plant.thePlantSpeed)));
                }
            }
    }
}