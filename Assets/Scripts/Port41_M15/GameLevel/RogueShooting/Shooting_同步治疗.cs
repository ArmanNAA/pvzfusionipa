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
    public class Shooting_同步治疗 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10028;
        public override string Description => "同步治疗：植物回复生命值时，使随机一个僵尸回复25%最大生命值，可过充";
        public override int Point => 300;

        public Shooting_同步治疗() { }

        public override void OnSelect(Board board)
        {
            ListenWithData(GameEvent.ZombieDeath, _ =>
            {
                var candidates = Lawnf.GetAllZombies().Where(z => z != null && z.theStatus != 1 && !z.isMindControlled && !TypeMgr.IsBossZombie(z.theZombieType)).ToList();
                if (candidates.Count == 0) return;
                var target = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                long heal = Lawnf.MultiplyPercent(target.TotalAllHealth, 25f);
                target.Recover(heal);
            });
        }
    }
}