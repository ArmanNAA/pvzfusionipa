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
    public class Shooting_闪电突袭 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10024;
        public override string Description => "闪电突袭：每一波刷新僵尸后，随机3只僵尸获得100%独立速度增幅";
        public override int Point => 400;

        public Shooting_闪电突袭() { }

        public override void OnSelect(Board board)
        {
            Listen(GameEvent.BoardWaveAdd, () =>
            {
                var candidates = Lawnf.GetAllZombies(board).Where(z => z != null && z.GetColumn() >= (board != null ? board.columnNum - 1 : 8)).ToList();
                if (candidates.Count == 0) return;
                var z = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                if (z != null) z.theSpeed *= 2f;
            });
        }
    }
}