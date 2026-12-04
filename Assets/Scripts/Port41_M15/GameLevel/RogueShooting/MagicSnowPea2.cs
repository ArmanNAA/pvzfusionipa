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
    public class MagicSnowPea2 : BaseConfig
    {
        private class SuperUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)5001;
            public override string Title => "质变：魔力升级";
            public override string Description => "获得词条：魔力升级II\n获得词条：举世无双";
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;

            public SuperUpgrade() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)1022);
            }
        }

        private class SuperUpgrade2 : BaseBuff
        {
            public override PlantType ShowType => (PlantType)5001;
            public override string Title => "质变：拿来吧你";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)12016, out var desc) ? desc : string.Empty;
            public override Quality Rarity => (Quality)3;
            public override float AppearWeight => 0.05f;
            public override int MaxCount => 1;
            public override bool Passive => true;

            public SuperUpgrade2() { }

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)12018);
                EventManager.RemoveListener(GameEvent.OnPlantCreate, OnSnowUpgradeCreate);
                EventManager.RemoveListener(GameEvent.BoardWaveAdd, OnSnowUpgradeWave);
                EventManager.RemoveListener(GameEvent.ZombieDeath, OnSnowUpgradeZombieDeath);
                EventManager.AddListener_obj(GameEvent.OnPlantCreate, OnSnowUpgradeCreate);
                EventManager.AddListener(GameEvent.BoardWaveAdd, OnSnowUpgradeWave);
                EventManager.AddListener_obj(GameEvent.ZombieDeath, OnSnowUpgradeZombieDeath);
            }
            private static void OnSnowUpgradeCreate(object obj)
            {
                if (obj is Plant p) p.thePlantMaxHealth += 3;
            }
            private static void OnSnowUpgradeWave()
            {
                var p = ShootingManager.Instance != null && ShootingManager.Instance.TryGetPlant((PlantType)902, out var mp) ? mp : null;
                var z = Lawnf.GetAllZombies().OrderByDescending(a => a != null ? a.TotalAllHealth : 0L).FirstOrDefault();
                if (p != null && z != null) p.thePlantMaxHealth += 100;
            }
            private static void OnSnowUpgradeZombieDeath(object obj)
            {
                if (obj is Zombie dz)
                {
                    var p = ShootingManager.Instance != null && ShootingManager.Instance.TryGetPlant((PlantType)902, out var mp) ? mp : null;
                    if (p != null && dz != null)
                        p.thePlantMaxHealth += Mathf.RoundToInt(dz.TotalAllHealth * 0.01f);
                }
            }

        }

        private class UniqueUpgrade : BaseBuff
        {
            public override PlantType ShowType => (PlantType)5001;
            public override string Title => "强化：解读";
            public override string Description => PlantName + "攻击僵尸时有4%概率施加一层“解读”标记。若弹射击中已标记的僵尸，则会消耗此标记，使本次弹射次数+1。多选每次提高4%概率";
            public override Quality Rarity => (Quality)2;
            public override float AppearWeight => 0.33f;

            public UniqueUpgrade() { }

            public override void OnGet()
            {
                SafeModify(p => p.AddShootingLevel(1));
            }
        }

        public override PlantType PlantType => (PlantType)5001;
        public override string Role => "输出";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new DamageBuff(PlantType), new SpeedBuff(PlantType), new UniqueUpgrade(), new SuperUpgrade(), new SuperUpgrade2() };

        public MagicSnowPea2() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(14, 4f, false, null);
        }
    }
}