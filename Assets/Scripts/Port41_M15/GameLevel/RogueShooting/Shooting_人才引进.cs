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
    public class Shooting_人才引进 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10007;
        public override string Description => "人才引进：从第8波开始，在关卡的前50波中，每一波开始时会随机刷新一只第38波至88波才会出现的僵尸";
        public override int Point => 400;

        public Shooting_人才引进() { }

        public override void OnSelect(Board board)
        {
            Listen(GameEvent.BoardWaveAdd, () =>
            {
                if (board == null || board.theWave < 8 || board.theWave >= 50 || CreateZombie.Instance == null) return;
                int row = UnityEngine.Random.Range(0, Mathf.Max(1, board.roadNum));
                int zType = (int)ShootingManager.GetZombieType(board.theWave + 30);
                CreateZombie.Instance.SetZombie(0, row, zType, 9.9f, false);
            });
        }
    }
}