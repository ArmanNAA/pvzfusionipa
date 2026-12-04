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
    public class ThreeSquash : BaseConfig
    {
        public override PlantType PlantType => (PlantType)1047;
        public override string Role => "辅助";
        public override List<BaseBuff> Buffs => new List<BaseBuff> { new UpgradeBuff((PlantType)1047, (PlantType)919) };

        public ThreeSquash() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
            plant.ModifyDamage(14, 9f, false, null);
            EventManager.RemoveListenerOnZombieTakeDamage(OnZombieTakeDamage);
            EventManager.AddListenerOnZombieTakeDamage(OnZombieTakeDamage);
        }
        private void OnZombieTakeDamage(DamageInfo damageInfo)
        {
            if ((int)damageInfo.thePlantType != 1047) return;
            if (damageInfo.zombie != null && damageInfo.zombie.theStatus != 1)
            {
                int extra = Lawnf.ToInt(Lawnf.MultiplyPercent(damageInfo.damage, 30f));
                if (extra > 0) damageInfo.zombie.ApplyDamage(DamageType.Shieldless, extra, (PlantType)(-1));
            }
        }
    }
}