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
    public class MelonNut : BaseConfig
    {
        private class HealthBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)1261;
            public override string Title => "强化：生命";
            public override string Description => "生命值上限+50%，其他植物受伤时，获得相当于5%伤害量的蓄能";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;
            public override int MaxCount => 10;

            public HealthBuff() { }

            public override void OnGet()
            {
                SafeModify(p => { p.ModifyHealth(13, 2.5f, true); p.AddAttributeFloat(0.05f); });
            }
        }

        private class SaveDamageBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)1261;
            public override string Title => "强化：蓄力";
            public override string Description => "蓄能获取效率增加+100%";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;

            public SaveDamageBuff() { }

            public override void OnGet()
            {
                SafeModify(p => p.AddShootingLevel(1));
            }
        }

        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)1261;
            public override string Title => "质变：谁劈了我的瓜？";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)12017, out var desc) ? desc : string.Empty;
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperBuff() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12017);
            }
        }

        public override PlantType PlantType => (PlantType)1261;
        public override string Role => "防御";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new HealthBuff(), new SaveDamageBuff(), new SuperBuff() };

        public MelonNut() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.AddAttributeFloat(0.25f);
            if (plant.TryGetComponent<Animator>(out var animator)) animator.SetFloat("Speed2", 2f);
        }
    }
}