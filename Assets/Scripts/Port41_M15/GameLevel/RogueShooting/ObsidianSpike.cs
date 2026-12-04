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
    public class ObsidianSpike : BaseConfig
    {
        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)906;
            public override string Title => "质变：流血";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)12014, out var desc) ? desc : string.Empty;
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperBuff() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12014);
            }
        }

        private class UniqueUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)906;
            public override string Title => "强化：增生";
            public override string Description => "获得两株地刺王在周围，地刺王拥有相当于玄钢地刺王100%的独立伤害增幅和100%的速度增幅，基础攻击力为玄钢地刺王的75%，地刺王的属性根据场地上冰火植物数量来决定";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.165f;
            public override int MaxCount => 4;

            public UniqueUpgrade() { }

            public override void OnGet()
            {
                SafeModify(p => p.AddShootingLevel(2));
            }
        }

        public override PlantType PlantType => (PlantType)906;
        public override string Role => "输出/辅助";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new SpeedBuff(PlantType), new UniqueUpgrade(), new SuperBuff() };

        public ObsidianSpike() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(14, 10f, false, null);
            plant.thePlantAttackInterval = Mathf.Max(0.4f, plant.thePlantAttackInterval);
            OtherUpdate(plant);
        }
        private void OtherUpdate(Plant plant)
        {
            OtherUpdateAsync(plant).Forget();
        }
        private async UniTaskVoid OtherUpdateAsync(Plant plant)
        {
            if (plant == null) return;
            var token = plant.GetCancellationTokenOnDestroy();
            var spawned = new List<Plant>();
            var slots = GetClockwiseSpiralPositions(new Vector2Int(plant.thePlantColumn, plant.thePlantRow), 8);
            while (plant != null && !token.IsCancellationRequested)
            {
                spawned.RemoveAll(p => p == null);
                int maxSpikes = 1 + Mathf.Max(0, plant.GetShootingLevel());
                if (spawned.Count < maxSpikes && CreatePlant.Instance != null && slots.Count > 0)
                {
                    var pos = slots[spawned.Count % slots.Count];
                    var go = CreatePlant.Instance.SetPlant(pos.x, pos.y, (int)PlantType, isFreeSet: true);
                    if (go != null && go.TryGetComponent<Plant>(out var np))
                    {
                        np.ModifyDamage(14, 10f, false, null);
                        spawned.Add(np);
                    }
                }
                await UniTask.Delay(750, cancellationToken: token);
            }
        }
        private List<Vector2Int> GetClockwiseSpiralPositions(Vector2Int center, int count)
        {
            var res = new List<Vector2Int>();
            var dirs = new[] { new Vector2Int(0, -1), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0) };
            Vector2Int cur = center;
            int stepLen = 1, dirIdx = 0;
            while (res.Count < count)
            {
                for (int r = 0; r < 2 && res.Count < count; r++)
                {
                    var d = dirs[dirIdx % 4];
                    for (int s = 0; s < stepLen && res.Count < count; s++)
                    {
                        cur += d;
                        if (cur.x >= 0 && cur.x < 9 && cur.y >= 0 && cur.y < 6)
                            res.Add(cur);
                    }
                    dirIdx++;
                }
                stepLen++;
            }
            return res;
        }
    }
}