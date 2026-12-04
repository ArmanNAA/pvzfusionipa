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
    public class Shooting_傲慢 : BaseCurse
    {
        public override AdvBuff BuffType => (AdvBuff)14002;
        public override string Description => "傲慢：当你的植物在僵尸上方时，额外造成30%伤害，当你的植物在僵尸下方时，少造成30%伤害，方位以屏幕上下判定";

        public Shooting_傲慢()
        {
        }
        public override void OnSelect(Board board)
        {
            ListenOnZombieTakeDamage(OnZombieTakeDamage);
        }
        private void OnZombieTakeDamage(DamageInfo info)
        {
            var board = Board.Instance;
            var z = info.zombie;
            if (board == null || z == null || z.theStatus == 1) return;
            var plants = Lawnf.GetPlants(info.thePlantType, board);
            if (plants == null || plants.Count == 0) return;

            double avgRow = plants.Average(a => a.thePlantRow);
            int delta = Lawnf.ToInt(Lawnf.MultiplyPercent(info.damage, 30f));
            if (delta <= 0) return;

            if (avgRow < z.theZombieRow)
            {
                z.ApplyDamage(DamageType.Shieldless, delta, (PlantType)(-1));
                board.damageReporter?.Report(info.thePlantType, delta, z.Position, null);
            }
            else if (avgRow > z.theZombieRow)
            {
                z.Recover(delta);
            }
        }
    }
}
