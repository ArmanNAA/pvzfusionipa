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
    public class IZVictory : BoardVictory
    {
        private readonly BrainMgr authoredBrains;
        private readonly bool checkExhaustion;
        private bool hadResources;

        public override VictoryType VictoryType => VictoryType.IZVictory;

        public IZVictory() { }

        internal IZVictory(BrainMgr authoredBrains)
        {
            this.authoredBrains = authoredBrains;
            checkExhaustion = true;
        }

        protected override bool Check(Board board)
        {
            if (board == null) return false;
            // The authored BrainMgr issues its own trophy after the last brain is eaten.
            bool usesAuthoredBrains = !ReferenceEquals(authoredBrains, null);
            bool cleared = !usesAuthoredBrains && board.brainManager?.brains?.Count == 0;
            if (cleared || !checkExhaustion || board != Board.Instance || !M16WorldPointer.CanPlay
                || GameAPP.developerMode || board.droppedAwardOrOver || board.isEveStart || board.isEveStarted)
                return cleared;

            if (board.theSun > 0 || board.zombieArray.Any(IsLivingZombie))
            {
                hadResources = true;
                return false;
            }

            // Authored automatic levels can start at zero sun before their first zombie is spawned.
            if (!hadResources || !HasRemainingBrain(board, usesAuthoredBrains)
                || board.coinArray.Any(IsCollectibleSun) || HasFreeZombieCard(board))
                return false;

            board.over = true;
            board.droppedAwardOrOver = true;
            board.boardStatistics?.GameOver(GameResult.Defeat);
            UIMgr.EnterLoseMenu();
            return false;
        }

        private bool HasRemainingBrain(Board board, bool usesAuthoredBrains)
        {
            if (!usesAuthoredBrains) return board.brainManager?.brains?.Count > 0;
            return authoredBrains != null && authoredBrains.brains.Any(entry =>
                entry != null && entry.activeInHierarchy && entry.TryGetComponent<IZEBrains>(out var brain)
                && brain.theHealth > 0);
        }

        private static bool IsLivingZombie(GameObject entry)
        {
            return entry != null && entry.TryGetComponent<Zombie>(out var zombie)
                && zombie.theStatus != 1 && zombie.theHealth > 0f;
        }

        private static bool IsCollectibleSun(GameObject entry)
        {
            return entry != null && entry.TryGetComponent<Coin>(out var coin)
                && (ItemType)coin.theCoinType is ItemType.NormalSun or ItemType.BigSun or ItemType.SmallSun or ItemType.LittleSun;
        }

        private static bool HasFreeZombieCard(Board board)
        {
            return board.theInGameUI != null && board.theInGameUI.GetComponentsInChildren<IZECard>().Any(card =>
                card.theZombieType >= 0 && card.theZombieCost <= 0);
        }
    }
}
