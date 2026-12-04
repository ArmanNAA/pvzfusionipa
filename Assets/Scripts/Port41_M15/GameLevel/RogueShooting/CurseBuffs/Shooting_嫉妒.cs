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

namespace GameLevel.RogueShooting.CurseBuffs
{
    public class Shooting_嫉妒 : BaseCurse
    {
        public override AdvBuff BuffType => (AdvBuff)14003;
        public override string Description => "嫉妒：当僵尸血量高于50%时，额外造成30%伤害，当僵尸血量低于50%时，少造成30%伤害";

        public Shooting_嫉妒()
        {
        }
        public override void OnSelect(Board board)
        {
            ListenOnZombieTakeDamage(OnZombieTakeDamage);
        }
        private void OnZombieTakeDamage(DamageInfo info)
        {
            var z = info.zombie;
            if (z == null || z.theStatus == 1) return;
            int delta = Lawnf.ToInt(Lawnf.MultiplyPercent(info.damage, 30f));
            if (delta <= 0) return;

            if (z.CurrentAllHealth < z.TotalAllHealth / 2)
            {
                z.Recover(delta);
            }
            else
            {
                z.ApplyDamage(DamageType.Shieldless, delta, (PlantType)(-1));
                Board.Instance?.damageReporter?.Report(info.thePlantType, delta, z.Position, null);
            }
        }
    }
}
