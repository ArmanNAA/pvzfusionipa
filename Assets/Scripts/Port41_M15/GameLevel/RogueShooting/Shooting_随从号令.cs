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
    public class Shooting_随从号令 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10032;
        public override string Description => "随从号令：每一波僵尸刷新时，令全场僵尸提高20%生命值和20%速度";
        public override int Point => 300;

        public Shooting_随从号令() { }

        public override void OnSelect(Board board)
        {
            ListenWithData(GameEvent.SpawnOver, _ =>
            {
                foreach (var z in Lawnf.GetAllZombies(board))
                {
                    if (z != null && z.theStatus != 1 && !z.isMindControlled)
                    {
                        Lawnf.SetZombieHealth(z, 1.2f);
                        z.theSpeed *= 1.2f;
                    }
                }
            });
        }
    }
}