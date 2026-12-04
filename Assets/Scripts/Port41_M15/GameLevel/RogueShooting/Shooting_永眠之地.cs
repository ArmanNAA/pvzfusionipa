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
    public class Shooting_永眠之地 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10023;
        public override string Description => "永眠之地：开局场上获得三列墓碑，旗帜波时，墓碑将会召唤本波僵尸";
        public override int Point => 200;

        public Shooting_永眠之地() { }

        public override void OnSelect(Board board)
        {
            if (board == null || Board.Instance != board || board.boxType == null
                || (GameAPP.board != null && GameAPP.board != board.gameObject)) return;

            int columns = Mathf.Min(board.columnNum, board.boxType.GetLength(0));
            int rows = Mathf.Min(board.roadNum, board.boxType.GetLength(1));
            for (int row = 0; row < rows; row++)
            {
                for (int column = columns - 1; column >= Mathf.Max(0, columns - 3); column--)
                    GridItem.Spawn(column, row, (int)GridItemType.Grave);
            }
            Listen(GameEvent.BoardWaveAdd, () => OnWaveAdd(board));
        }
        private static void OnWaveAdd(Board board)
        {
            if (board == null || Board.Instance != board || board.theWave % 10 != 0 || board.griditemArray == null) return;
            foreach (var go in board.griditemArray)
            {
                if (go != null && go.TryGetComponent<Grave>(out var g))
                    g.SetZombie();
            }
        }
    }
}