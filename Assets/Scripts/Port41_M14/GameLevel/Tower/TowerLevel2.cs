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
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

namespace GameLevel.Tower
{
    public class TowerLevel2 : TowerLevelData
    {
        protected override ChallengeLevel Level => (ChallengeLevel)199;
        public override SceneType SceneType => (SceneType)45;

        public TowerLevel2() { }

        protected override int GetRow(ZombieType zombieType, int wave)
        {
            if (wave < 30) return 7;
            if (wave < 50) return UnityEngine.Random.value < 0.5f ? 2 : 7;
            int[] rows = { 2, 5, 7 };
            return rows[UnityEngine.Random.Range(0, rows.Length)];
        }

        protected override void SetGirdType(Board board)
        {
            if (board == null || board.gridSystem == null) return;
            var bgRoot = board.transform.Find("Background") ?? board.transform;
            var multiMaps = bgRoot != null
                ? bgRoot.GetComponentsInChildren<GardenTerrain.DualGridTerrainMulti>(true)
                : System.Array.Empty<GardenTerrain.DualGridTerrainMulti>();
            bool matchedMulti = false;
            int cols = board.gridSystem.ColumnCount;
            int rows = board.gridSystem.RowCount;
            foreach (var tm in multiMaps)
            {
                if (tm == null || tm.logicMap == null || tm.waterLogicTile == null) continue;
                matchedMulti = true;
                for (int c = 0; c < cols; c++)
                {
                    for (int r = 0; r < rows; r++)
                    {
                        Vector3 pos = new Vector3(Lawnf.GetBoxXFromColumn(c), Lawnf.GetBoxYFromRow(r) + 0.5f, tm.logicMap.transform.position.z);
                        if (tm.logicMap.GetTile(tm.logicMap.WorldToCell(pos)) == tm.waterLogicTile)
                        {
                            var g = board.gridSystem.GetGrid(c, r);
                            if (g == null) continue;
                            SetTerrain(board, g, BoxType.Water);
                        }
                    }
                }
            }
            if (!matchedMulti)
                base.SetGirdType(board);
        }
    }
}
