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
    public class Shooting_斗转星移 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10029;
        public override string Description => "斗转星移：每5波，使你的植物移动到随机位置";
        public override int Point => 100;

        public Shooting_斗转星移() { }

        public override void OnSelect(Board board)
        {
            Listen(GameEvent.BoardWaveAdd, () =>
            {
                if (board == null || Board.Instance != board || board.theWave % 5 != 0
                    || board.createPlant == null || board.boxType == null) return;

                int columns = Mathf.Min(board.columnNum, board.boxType.GetLength(0));
                int rows = Mathf.Min(board.roadNum, board.boxType.GetLength(1));
                if (columns <= 0 || rows <= 0) return;
                foreach (var p in Lawnf.GetAllPlants(board))
                {
                    if (p == null) continue;
                    int newCol = UnityEngine.Random.Range(0, columns);
                    int newRow = UnityEngine.Random.Range(0, rows);
                    if (newCol == p.thePlantColumn && newRow == p.thePlantRow) continue;
                    if (board.createPlant.SetPlant(newCol, newRow, p.thePlantType, isFreeSet: true) != null)
                        p.Die();
                }
            });
        }
    }
}