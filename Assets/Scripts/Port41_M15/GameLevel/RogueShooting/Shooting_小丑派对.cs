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
    public class Shooting_小丑派对 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10031;
        public override string Description => "小丑派对：僵尸血量低于5%时受击则立即自爆（对领袖和boss无效）";
        public override int Point => 250;

        public Shooting_小丑派对() { }

        public override void OnSelect(Board board)
        {
            ListenOnZombieTakeDamage(info =>
            {
                var z = info.zombie;
                if (z == null || z.theStatus == 1 || z.isMindControlled || TypeMgr.IsBossZombie(z.theZombieType)) return;
                if (z.CurrentAllHealth <= z.TotalAllHealth * 0.05f)
                {
                    Lawnf.ZombieExplode((Vector2)z.transform.position + new Vector2(0f, 0.7f), 2.2f, 500, true, false);
                    z.Die(2);
                }
            });
        }
    }
}