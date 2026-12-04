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
    public class Shooting_人才下沉 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10019;
        public override string Description => "人才下沉：从第51波开始，每一波开始时会随机刷新5只第1波至50波才会出现的僵尸，但他获得10倍血量加成和1倍独立速度增幅";
        public override int Point => 250;

        public Shooting_人才下沉() { }

        public override void OnSelect(Board board)
        {
            Listen(GameEvent.BoardWaveAdd, () =>
            {
                if (board == null || board.theWave < 50 || CreateZombie.Instance == null) return;
                for (int i = 0; i < 5; i++)
                {
                    int row = UnityEngine.Random.Range(0, Mathf.Max(1, board.roadNum));
                    int zType = (int)ShootingManager.GetZombieType(Mathf.Max(1, board.theWave - 50));
                    var go = CreateZombie.Instance.SetZombie(0, row, zType, 9.9f, false);
                    if (go != null && go.TryGetComponent<Zombie>(out var z))
                    {
                        Lawnf.SetZombieHealth(z, 10f);
                        z.theSpeed *= 2f;
                    }
                }
            });
        }
    }
}