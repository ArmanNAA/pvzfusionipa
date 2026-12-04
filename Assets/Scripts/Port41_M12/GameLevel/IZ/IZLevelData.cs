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
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;

namespace GameLevel.IZ
{
    public abstract class IZLevelData : LevelData
    {
        protected virtual IZlevel Level => default(IZlevel);
        public override int LevelNumber => (int)Level;
        public override LevelType LevelType => LevelType.IZ;
        public override bool Passed => UIMgr.IsLevelComplete((int)LevelType.IZ, (int)Level);
        public virtual int RedLine => 4;
        public int PlantLayoutSeed { get; private set; }
        public virtual List<CollapseRule> Rules { get; set; } = new List<CollapseRule>();
        public override SceneType SceneType => (SceneType)25;
        public override int StartSun => 150;

        protected IZLevelData()
        {
        }

        private void InitPlants(Board board)
        {
            var rules = Rules;
            if (board.createPlant == null || rules == null || rules.Count == 0) return;

            int columns = board.config?.redLineColumn ?? RedLine;
            int rows = board.roadNum;
            if (columns < 1 || columns > board.columnNum || rows < 1)
            {
                Debug.LogError($"I, Zombie level {LevelNumber} has invalid layout dimensions {columns} x {rows}.");
                return;
            }

            PlantLayoutSeed = UnityEngine.Random.Range(0, int.MaxValue);
            if (!PlantWaveFunctionCollapse.TryGenerate(columns, rows, rules, PlantLayoutSeed, out var layout, out var error))
            {
                Debug.LogError($"I, Zombie level {LevelNumber} could not generate layout from seed {PlantLayoutSeed}. {error}");
                return;
            }

            for (int column = 0; column < columns; column++)
            {
                for (int row = 0; row < rows; row++)
                {
                    int type = (int)layout[column, row];
                    if (type == -1) continue;
                    if (type < 0 || !GameAPP.plantPrefab.TryGetValue(type, out var prefab) || prefab == null)
                    {
                        Debug.LogError($"I, Zombie level {LevelNumber} layout contains unavailable plant {type}.");
                        return;
                    }
                }
            }

            for (int column = 0; column < columns; column++)
            {
                for (int row = 0; row < rows; row++)
                {
                    int type = (int)layout[column, row];
                    if (type == -1) continue;
                    if (board.createPlant.SetPlant(column, row, type, isFreeSet: true) == null)
                        Debug.LogError($"I, Zombie level {LevelNumber} could not place plant {type} at ({column}, {row}).");
                }
            }
        }

        public override void ReinforcePlant(Plant plant)
        {
            base.ReinforcePlant(plant);
            if (plant is PotatoMine)
                plant.attributeCountdown = 0.01f;
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.isIZ = true;
            board.boardTag.isIZ = true;
            board.boardTag.disableSelectCard = true;
            board.boardTag.disableSummonZombie = true;
            board.boardTag.disableInInterlude = true;
            board.theSun = StartSun;
            board.SetRedLine(RedLine);
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board == null) return;
            if (board.SceneLayout != null)
                BrainMgr.EnsurePuzzleBrains(board);

            if (Level != IZlevel.Test && !LevelManager.IsPreviewBoard(board))
                board.boardVicotry = new IZVictory(board.GetComponentInChildren<BrainMgr>(true));

            InitPlants(board);
            IZBottomMenu.Instance?.QuickSelect();
        }
    }
}
