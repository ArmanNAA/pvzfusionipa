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

namespace GameLevel
{
    public class MinesweeperLevelData : ChallengeLevelData
    {
        protected override ChallengeLevel Level => (ChallengeLevel)178;
        public override int MaxWave => 10;
        public override string Name { get; set; } = "扫雷";
        public override SceneType SceneType => (SceneType)8;

        public MinesweeperLevelData() { }

        public override bool ClickCard(CardUI card)
        {
            if (card == null) return false;
            return card.theSeedType != 20 && card.theSeedType != 241 && card.theSeedType != 1244;
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.boardTag.disableInInterlude = true;
            board.boardTag.disableNormalSun = true;
            board.boardTag.disableSummonZombie = true;
            board.showPlantHealth = 1;
            if (!board.TryGetComponent<MinesweeperManager>(out var mgr))
                mgr = board.gameObject.AddComponent<MinesweeperManager>();
            mgr.autoGenerateOnStart = false; // Board startup generates the grid after its layout is ready.
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            InGameText.Instance?.ShowText("轻点罐子揭示，长按标记或取消标记。踩雷后本局结束。\n数字表示周围八格的雷数。标记数量相符时，轻点已揭示的数字可打开相邻未标记的罐子。", 20f, -400f);
            if (board != null && board.TryGetComponent<MinesweeperManager>(out var manager))
                manager.GenerateMinesweeper();
            if (InitBoard.Instance != null)
            {
                InitBoard.Instance.PreSelectCardInternal(241, allowDuplicates: false, overrideCost: 0);
                InitBoard.Instance.PreSelectCardInternal(1244, allowDuplicates: false, overrideCost: 0);
                InitBoard.Instance.PreSelectCardInternal(20, allowDuplicates: false, overrideCost: 100);
            }
        }

        public override void ReinforcePlant(Plant plant)
        {
            base.ReinforcePlant(plant);
            if (plant == null || !TypeMgr.IsPlantern((PlantType)plant.thePlantType)) return;
            var ms = MinesweeperManager.Instance;
            if (ms == null || ms.mineGrid == null) return;
            int rows = ms.mineGrid.GetLength(0);
            int cols = ms.mineGrid.GetLength(1);
            int count = 0;
            for (int c = plant.thePlantColumn - 2; c <= plant.thePlantColumn + 2; c++)
            {
                for (int r = plant.thePlantRow - 2; r <= plant.thePlantRow + 2; r++)
                {
                    if (r >= 0 && r < rows && c >= 0 && c < cols && ms.mineGrid[r, c])
                        count++;
                }
            }
            plant.thePlantMaxHealth = count;
            plant.thePlantHealth = count;
            plant.UpdateText();
        }
    }
}
