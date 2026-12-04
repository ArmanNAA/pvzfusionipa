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
    public class UltimateBigGatling : BaseConfig
    {
        private class HealthUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)927;
            public override string Title => "强化：再生";
            public override string Description => PlantName + "生命偷取+50%";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;
            public override int MaxCount => 10;

            public HealthUpgrade() { }

            public override void OnGet()
            {
                if (ShootingManager.Instance != null && ShootingManager.Instance.TryGetPlant((PlantType)927, out var plant))
                    plant.AddAttributeFloat(0.5f);
            }
        }

        private class PierceBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)927;
            public override string Title => "强化：弹射";
            public override string Description => "的子弹命中僵尸时额外造成多次伤害，每次伤害对小范围内的敌方随机单体造成相当于子弹伤害100%的伤害" + PlantName + "子弹弹射数量+1\n";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;
            public override int MaxCount => 10;

            public PierceBuff() { }

            public override void OnGet()
            {
                if (ShootingManager.Instance != null && ShootingManager.Instance.TryGetPlant((PlantType)927, out var plant))
                    plant.AddShootingLevel(1);
            }
        }

        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)927;
            public override string Title => "质变：迸发";
            public override string Description => "炮台在释放大招过程中额外释放4次火爆辣椒效果，每次造成50段伤害，每次伤害对敌方随机单体造成等同于炮台10000%攻击力的伤害";
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperBuff() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12001);
            }
        }

        public override PlantType PlantType => (PlantType)927;
        public override string Role => "输出";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new HealthUpgrade(), new SuperBuff(), new PierceBuff() };

        public UltimateBigGatling() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(14, 0.5f, false, null);
            plant.AddSpeed(1f);
            EventManager.RemoveListenerOnZombieTakeDamage(OnZombieTakeDamage);
            EventManager.AddListenerOnZombieTakeDamage(OnZombieTakeDamage);
        }
        private void OnZombieTakeDamage(DamageInfo damageInfo)
        {
            if (damageInfo.thePlantType != PlantType || damageInfo.zombie == null || damageInfo.zombie.theStatus == 1) return;
            var p = Plant;
            if (p == null) return;
            float bonusPct = 50f * (1f + p.GetShootingLevel() * 0.03f);
            int extra = Mathf.RoundToInt(damageInfo.damage * 0.01f * bonusPct);
            if (extra > 0) damageInfo.zombie.ApplyDamage(DamageType.Shieldless, extra, (PlantType)(-1));
        }
    }
}