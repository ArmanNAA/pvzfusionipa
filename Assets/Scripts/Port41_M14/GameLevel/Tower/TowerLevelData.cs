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
using System.IO;
using System.Text.RegularExpressions;

namespace GameLevel.Tower
{
    public class TowerLevelData : ChallengeLevelData
    {
        private readonly List<Corner> corners = new List<Corner>();

        protected override ChallengeLevel Level => (ChallengeLevel)196;
        public override int MaxWave => 100;
        public override string Name => "经典塔防：进化";
        public override SceneType SceneType => (SceneType)44;

        public TowerLevelData() { }

        private void AdjustPosition(Zombie zombie, Board board)
        {
            if (zombie == null || zombie.shadow == null || zombie.theStatus == TypeMgr.AirborneZombieStatus)
                return;

            int row = zombie.theZombieRow;
            int column = Lawnf.GetColumnFromX(zombie.shadow.transform.position.x);
            var entrance = corners.Where(corner => corner.LayoutRow == row)
                .OrderByDescending(corner => corner.LayoutColumn).FirstOrDefault();
            if (entrance == null && FindNearestDirt(board, column, row, out int pathColumn, out int pathRow))
                entrance = corners.Find(corner => corner.LayoutColumn == pathColumn && corner.LayoutRow == pathRow);
            if (entrance == null) return;

            if (entrance.LayoutRow != row)
            {
                zombie.theZombieRow = entrance.LayoutRow;
                board.createZombie.SetLayer(zombie.theZombieRow, zombie.gameObject);
            }
            zombie.AdjustPosition(zombie.gameObject, new Vector3(Lawnf.GetBoxXFromColumn(entrance.LayoutColumn),
                Lawnf.GetBoxYFromRow(entrance.LayoutRow), zombie.shadow.transform.position.z));
            Corner.FollowRoute(zombie, entrance, continueToHouse: true);
        }

        private void BoardWaveAdd()
        {
            var b = Board.Instance;
            if (b == null || TravelMgr.Instance == null) return;
            switch (b.theWave)
            {
                case 20:
                    TravelMgr.Instance.GetNormalBuff((AdvBuff)1001);
                    InGameText.Instance?.ShowText("卡牌的冷却加快了", 3f);
                    break;
                case 30:
                    TravelMgr.Instance.GetNormalBuff((AdvBuff)1003);
                    InGameText.Instance?.ShowText("获得词条：手套加速", 3f);
                    break;
                case 40:
                    TravelMgr.Instance.GetNormalBuff((AdvBuff)1004);
                    InGameText.Instance?.ShowText("模仿者的冷却加快了", 3f);
                    break;
                case 70:
                    if (TravelMgr.Instance.data != null)
                        TravelMgr.Instance.data.damageAmplification += 1f;
                    InGameText.Instance?.ShowText("全体植物伤害翻倍", 3f);
                    break;
            }
        }

        public override bool CustomSpawn(Board board)
        {
            if (board == null || CreateZombie.Instance == null) return false;
            var roster = InitZombieList.zombieList;
            int wave = board.theWave;
            if (roster == null || wave < 1 || wave >= roster.GetLength(1)) return false;
            board.boardEntity ??= new BoardEntity();
            for (int slot = 0; slot < roster.GetLength(0); slot++)
            {
                int id = roster[slot, wave];
                if (id < 0) continue;
                int row = GetRow((ZombieType)id, wave);
                var unit = CreateZombie.Instance.SetZombie(0, row, id, 9.9f, isIdle: false, ignoreTerrain: true);
                if (unit == null || !unit.TryGetComponent<Zombie>(out var zombie)) continue;
                board.boardEntity.AddWaveZombie(wave, zombie);
                board.zombieTotalHealth += zombie.CurrentAllHealth;
            }
            return true;
        }

        private bool FindNearestDirt(Board board, int zCol, int zRow, out int targetCol, out int targetRow)
        {
            targetCol = zCol;
            targetRow = zRow;
            if (board?.gridSystem == null) return false;
            int bestDist = int.MaxValue;
            for (int c = 0; c < board.gridSystem.ColumnCount; c++)
            {
                for (int r = 0; r < board.gridSystem.RowCount; r++)
                {
                    var g = board.gridSystem.GetGrid(c, r);
                    if (g != null && (g.boxType == BoxType.Dirt || g.boxType == BoxType.Dirt_water))
                    {
                        int d = Mathf.Abs(c - zCol) + Mathf.Abs(r - zRow);
                        if (d < bestDist) { bestDist = d; targetCol = c; targetRow = r; }
                    }
                }
            }
            return bestDist < int.MaxValue;
        }

        private static readonly int[] Entrances = { 5, 6, 1, 10 };

        protected virtual int GetRow(ZombieType zombieType, int wave)
        {
            int count = wave < 30 ? 2 : wave < 50 ? 3 : 4;
            return Entrances[UnityEngine.Random.Range(0, count)];
        }

        private static readonly int[][] WavePools =
        {
            new[] { 0 },
            new[] { 0, 2, 5 },
            new[] { 0, 2, 4, 5, 8, 3 },
            new[] { 2, 4, 5, 82, 6, 3 },
            new[] { 2, 4, 82, 81, 10, 6, 26, 9, 38 },
            new[] { 2, 4, 82, 81, 10, 6, 26, 9, 66, 38 },
            new[] { 4, 21, 81, 10, 26, 66, 38 },
            new[] { 4, 21, 15, 10, 40, 109, 39, 66 },
            new[] { 21, 15, 10, 40, 303, 39, 256 },
            new[] { 21, 15, 10, 321, 303, 39, 256 },
            new[] { 21, 15, 10, 321, 303, 39, 30, 256 },
            new[] { 21, 15, 307, 321, 303, 39, 30 },
            new[] { 21, 15, 307, 321, 303, 336, 30 },
            new[] { 21, 15, 307, 321, 304, 336 },
            new[] { 21, 307, 322, 304, 336, 337 },
            new[] { 127, 322, 304, 233, 337 },
            new[] { 127, 322, 304, 233, 337 },
            new[] { 127, 322, 305, 233, 338 },
            new[] { 127, 323, 305, 233, 338 },
        };

        public ZombieType GetZombieType(int wave, int waveToAdd = 5)
        {
            int tier = Mathf.Clamp(wave / Mathf.Max(1, waveToAdd), 0, WavePools.Length - 1);
            var pool = WavePools[tier];
            return (ZombieType)pool[UnityEngine.Random.Range(0, pool.Length)];
        }

        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(11f, -5f, -200f);
                if (cam.orthographic) cam.orthographicSize = 12f;
            }
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.boardTag.isTowerDefence = true;
            board.boardTag.disableMower = true;
            board.theSun = 2000;
            TravelMgr.Instance?.GetNormalBuff((AdvBuff)1006);
            TravelMgr.Instance?.GetDebuff((TravelDebuff)1006);
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board == null) return;
            SetGirdType(board);
            SetDirt(board);
            ReInitZombies();
            board.StartCoroutine(ShowClassicLibrary(board));
            EventManager.RemoveListener(GameEvent.OnZombieSpawn, OnZombieSpawn);
            EventManager.AddListener_obj(GameEvent.OnZombieSpawn, OnZombieSpawn, board);
            EventManager.RemoveListener(GameEvent.BoardWaveAdd, BoardWaveAdd);
            EventManager.AddListener(GameEvent.BoardWaveAdd, BoardWaveAdd, board);
        }

        private void OnZombieSpawn(object obj)
        {
            if (obj is Zombie zombie && zombie != null && !zombie.isMindControlled
                && zombie.board != null && zombie.board == Board.Instance)
                AdjustPosition(zombie, zombie.board);
        }

        private static IEnumerator ShowClassicLibrary(Board board)
        {
            while (board == Board.Instance && (SeedLibrary.Instance == null || SeedLibrary.Instance.board != board))
                yield return null;
            if (board != Board.Instance) yield break;
            var library = SeedLibrary.Instance;
            library.SetNormalCards().Forget();
            library.SetColorfulCards().Forget();
            library.ShowCards("NormalCards");
        }

        private void ReInitZombies()
        {
            var roster = InitZombieList.zombieList;
            if (roster == null) return;
            for (int wave = 1; wave <= MaxWave && wave < roster.GetLength(1); wave++)
                for (int slot = 0; slot < roster.GetLength(0); slot++)
                    if (roster[slot, wave] >= 0) roster[slot, wave] = (int)GetZombieType(wave);
        }

        private void SetDirt(Board board)
        {
            if (board?.gridSystem == null) return;
            corners.Clear();
            foreach (var corner in board.GetComponentsInChildren<Corner>(true))
            {
                if (!corner.HasLayoutCell) continue;
                corners.Add(corner);
                int column = corner.LayoutColumn;
                int row = corner.LayoutRow;
                SetRoadCell(board, column, row);

                var next = corner.next;
                if (next == null || !next.HasLayoutCell) continue;
                if (column != next.LayoutColumn && row != next.LayoutRow)
                {
                    Debug.LogWarning($"{corner.name} 与 {next.name} 非直线连接，跳过");
                    continue;
                }

                int columnStep = Math.Sign(next.LayoutColumn - column);
                int rowStep = Math.Sign(next.LayoutRow - row);
                while (column != next.LayoutColumn || row != next.LayoutRow)
                {
                    column += columnStep;
                    row += rowStep;
                    SetRoadCell(board, column, row);
                }
            }
            if (corners.Count > 0) return;

            for (int c = 0; c < board.gridSystem.ColumnCount; c++)
            {
                for (int r = 0; r < board.gridSystem.RowCount; r++)
                {
                    var g = board.gridSystem.GetGrid(c, r);
                    if (g == null) continue;
                    if (g.boxType == BoxType.Dirt || g.boxType == BoxType.Dirt_water)
                    {
                        var cornerObj = new GameObject($"Corner_{c}_{r}");
                        cornerObj.transform.SetParent(board.transform, false);
                        cornerObj.transform.position = new Vector3(Lawnf.GetBoxXFromColumn(c), Lawnf.GetBoxYFromRow(r), 0f);
                        var corner = cornerObj.AddComponent<Corner>();
                        corner.LayoutColumn = c;
                        corner.LayoutRow = r;
                        corners.Add(corner);
                    }
                }
            }
        }

        private static void SetRoadCell(Board board, int column, int row)
        {
            var grid = board.gridSystem.GetGrid(column, row);
            if (grid == null) return;
            SetTerrain(board, grid, grid.boxType is BoxType.Water or BoxType.Dirt_water ? BoxType.Dirt_water : BoxType.Dirt);
        }

        protected static void SetTerrain(Board board, BoardGrid grid, BoxType type)
        {
            int column = grid.theColumn, row = grid.theRow;
            grid.boxType = type;
            board.boxType[column, row] = (int)type;
            if (board.SceneLayout?.ContainsCell(column, row) == true)
                board.SceneLayout.SetTerrain(column, row, type);
        }

        protected virtual void SetGirdType(Board board)
        {
            var bgRoot = board?.transform.Find("Background") ?? board?.transform;
            if (bgRoot == null || board.gridSystem == null) return;
            foreach (var terrain in bgRoot.GetComponentsInChildren<GardenTerrain.DualGridTerrain>(true))
            {
                var logic = terrain.logicMap;
                if (logic == null || terrain.soil == null) continue;
                for (int c = 0; c < board.gridSystem.ColumnCount; c++)
                {
                    for (int r = 0; r < board.gridSystem.RowCount; r++)
                    {
                        Vector3 pos = new Vector3(Lawnf.GetBoxXFromColumn(c), Lawnf.GetBoxYFromRow(r) + 0.5f, logic.transform.position.z);
                        if (logic.GetTile(logic.WorldToCell(pos)) == terrain.soil)
                            SetRoadCell(board, c, r);
                    }
                }
            }
        }
    }
}
