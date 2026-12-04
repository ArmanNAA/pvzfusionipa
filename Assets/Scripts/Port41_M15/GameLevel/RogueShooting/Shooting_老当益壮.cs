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
    public class Shooting_老当益壮 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10020;
        public override string Description => "老当益壮：关卡波次增加时，有概率出现一些特别的读报僵尸，概率随波次提高";
        public override int Point => 300;

        public Shooting_老当益壮() { }

        public override void OnSelect(Board board)
        {
            Listen(GameEvent.BoardWaveAdd, () =>
            {
                if (board == null || CreateZombie.Instance == null) return;
                float chance = Mathf.Clamp(board.theWave * 0.01f, 0.05f, 0.95f);
                if (UnityEngine.Random.value > chance) return;
                int cnt = UnityEngine.Random.Range(1, Mathf.Max(2, board.theWave / 10 + 1));
                for (int i = 0; i < cnt; i++)
                {
                    int row = UnityEngine.Random.Range(0, Mathf.Max(1, board.roadNum));
                    var go = CreateZombie.Instance.SetZombie(0, row, (int)ShootingManager.GetZombieType(board.theWave), 9.9f, false);
                    if (go != null && go.TryGetComponent<Zombie>(out var nz))
                    {
                        Lawnf.SetZombieHealth(nz, 1f + board.theWave * 0.05f);
                        nz.theSpeed *= 1.5f;
                    }
                }
            });
        }
    }
}