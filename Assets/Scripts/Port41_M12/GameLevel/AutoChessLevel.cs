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
    public class AutoChessLevel : ChallengeLevelData
    {
        public override int CardCount => 12;
        protected override ChallengeLevel Level => (ChallengeLevel)188;
        public override int MaxWave { get; set; } = 100;
        public override string Name => "货币战争";
        public override SceneType SceneType => (SceneType)0;

        public AutoChessLevel() { }

        public override bool ClickCard(CardUI card)
        {
            var shop = AutoChess.ShopManager.Instance;
            var ui = InGameUI.Instance;
            if (card == null || card is SpecialCard || shop == null || ui == null) return false;

            int index = ui.Cards.IndexOf(card);
            if (index < 0) return false;
            shop.PurchasePlant(index);
            return true;
        }

        private void FillGraves(Board board)
        {
            if (board == null) return;
            int cols = board.boardTag.isBigMap ? 12 : 9;
            for (int c = 0; c < cols; c++)
            {
                GridItem.SetGridItem(c, 1, 7);
                GridItem.SetGridItem(c, 2, 7);
                GridItem.SetGridItem(c, 3, 7);
            }
        }

        private void InitZombieRows()
        {
            var b = Board.Instance;
            if (b == null || b.disAllowSetZombie == null) return;
            for (int r = 0; r < b.disAllowSetZombie.Length; r++)
            {
                bool poolLane = (b.roadType != null && r < b.roadType.Length && b.roadType[r] == 1);
                b.disAllowSetZombie[r] = r == 0 || poolLane;
            }
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            // The round controller owns victory. Legacy waves must not
            // interpret the first chess opponent's defeat as a level trophy.
            board.theMaxWave = MaxWave;
            board.cardCountLimit = CardCount;
            board.boardTag.disableInInterlude = true;
            board.boardTag.disableMower = true;
            board.boardTag.disableNormalSun = true;
            board.boardTag.disableSummonZombie = true;
            TravelMgr.Instance?.GetNormalBuff(1000);
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board == null || board.GetComponent<AutoChess.RoundManager>() != null) return;
            if (board.TryGetComponent<M16BoardPreview>(out _) && GameAPP.theBoardLevel == -1)
            {
                // The title entry mounts the Day lawn as a preview. Enable its normal board update
                // and generate this challenge's waves before the round controller starts.
                GameAPP.theBoardType = (int)LevelType.Challenge;
                GameAPP.theBoardLevel = (int)Level;
                InitZombieList.InitZombie(GameAPP.theBoardType, GameAPP.theBoardLevel);
            }
            StartAutoChess(board);
            InitZombieRows();
            FillGraves(board);
        }

        public override void ReinforcePlant(Plant plant) { }
        public override void ReinforceZombie(Zombie zombie) { }

        public void StartAutoChess(Board board)
        {
            if (board == null) return;
            Debug.Log("[AutoChessLevel] ========== 手动启动自走棋系统 ==========");
            var go = board.gameObject;
            if (go.GetComponent<AutoChess.EconomyManager>() == null) go.AddComponent<AutoChess.EconomyManager>();
            if (go.GetComponent<AutoChess.ShopManager>() == null) go.AddComponent<AutoChess.ShopManager>();
            if (go.GetComponent<AutoChess.SynergyManager>() == null) go.AddComponent<AutoChess.SynergyManager>();
            if (!go.TryGetComponent<AutoChess.RoundManager>(out _))
            {
                go.AddComponent<AutoChess.RoundManager>();
                // The menu enters on the stock Day artwork. Preserve the
                // mode's custom framing once its live round controller exists.
                BoardViewportController.RefreshModeFraming(board);
            }
            if (go.GetComponent<AutoChess.AutoChessUI>() == null) go.AddComponent<AutoChess.AutoChessUI>();
            if (go.GetComponent<AutoChess.AutoChessSaveSystem>() == null) go.AddComponent<AutoChess.AutoChessSaveSystem>();
        }
    }
}
