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
    public class Shooting_领袖危机 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10004;
        public override string Description => "领袖危机：从第50波开始，旗帜波时将刷新随机领袖";
        public override int Point => 150;

        public Shooting_领袖危机() { }

        public override void OnSelect(Board board)
        {
            Listen(GameEvent.BoardWaveAdd, () =>
            {
                if (board == null || board.theWave % 10 != 0 || CreateZombie.Instance == null) return;
                var sm = ShootingManager.Instance;
                if (sm == null || (sm.difficulty <= 1 && board.theWave < 50)) return;
                var pool = sm.leaders;
                if (pool == null || pool.Count == 0) return;
                var zt = pool[UnityEngine.Random.Range(0, pool.Count)];
                int row = UnityEngine.Random.Range(0, Mathf.Max(1, board.roadNum));
                CreateZombie.Instance.SetZombie(0, row, (int)zt, 9.9f, false);
            });
        }
    }
}