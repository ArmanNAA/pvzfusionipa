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
    public class SnowGatlingPuff : BaseConfig
    {
        private class SlowBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)908;
            public override string Title => "强化：减速";
            public override string Description => "僵尸的基础速度降低10%";
            public override Quality Rarity => (Quality)2;
            public override bool Passive => true;

            public SlowBuff() { }

            public override void OnGet()
            {
                ShootingManager.Instance?.GetNewPlant((PlantType)908);
            }
        }

        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)908;
            public override string Title => "质变：伙伴一起";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)12031, out var desc) ? desc : string.Empty;
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperBuff() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12019);
                EventManager.RemoveListener(GameEvent.OnPlantShoot, OnPlantShoot);
                EventManager.AddListener_obj(GameEvent.OnPlantShoot, OnPlantShoot);
            }
            private static void OnPlantShoot(object obj)
            {
                if (obj is Plant p && p.thePlantType == 908 && CreateBullet.Instance != null)
                {
                    var pos = p.transform.position + new Vector3(0.5f, -0.2f, 0f);
                    var go = CreateBullet.Instance.SetBullet(pos.x, pos.y, p.thePlantRow, 2, 0);
                    if (go != null && go.TryGetComponent<Bullet>(out var b))
                        b.theBulletDamage = Mathf.Max(20, p.attackDamage);
                    GameAPP.PlaySound(1, 0.5f);
                }
            }

        }

        public override PlantType PlantType => (PlantType)908;
        public override string Role => "辅助";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new SlowBuff(), new SuperBuff() };

        public SnowGatlingPuff() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.AddSpeed(1f);
            TravelMgr.Instance?.GetNormalBuff((AdvBuff)10);
        }
    }
}