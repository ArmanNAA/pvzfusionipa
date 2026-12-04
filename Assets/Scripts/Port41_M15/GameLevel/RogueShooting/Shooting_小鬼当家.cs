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
    public class Shooting_小鬼当家 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10034;
        public override string Description => "小鬼当家：非boss僵尸的生命值和体型降低30%，但速度提高100%";
        public override int Point => 500;

        public Shooting_小鬼当家() { }

        public override void OnSelect(Board board)
        {
            ListenWithData(GameEvent.OnZombieSpawn, obj =>
            {
                if (obj is Zombie z && !TypeMgr.IsBossZombie(z.theZombieType))
                {
                    z.theSpeed *= 1.5f;
                    z.transform.localScale *= 0.7f;
                    z.AdjustPosition();
                    Lawnf.SetZombieHealth(z, 0.5f);
                }
            });
        }
    }
}