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
    public abstract class SuperIZLevelData : ChallengeLevelData
    {
        protected SuperIZLevelData()
        {
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.isIZ = true;
            board.boardTag.isIZ = true;
            board.boardTag.disableSelectCard = true;
            board.boardTag.disableSummonZombie = true;
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board == null) return;
            board.isIZ = true;
            board.boardVicotry = new IZVictory();
            if (board.brainManager == null) board.brainManager = new BrainManager { board = board };
            if (board.brainManager.brains == null || board.brainManager.brains.Count == 0)
            {
                board.brainManager.board = board;
                board.brainManager.SetBrains();
            }
            if (board.theInGameUI == null && GameAPP.canvasUp != null)
            {
                InitBoard.MountLevelHud(board, GameAPP.canvasUp.transform);
            }
            TravelMgr.Instance?.GetNormalBuff((AdvBuff)1000);
            var cardRoot = board.theInGameUI != null ? board.theInGameUI : board.gameObject;
            foreach (var card in cardRoot.GetComponentsInChildren<IZECard>(true))
            {
                card.onSetZombie = zombie =>
                {
                    if (board == null || board != Board.Instance || board.over || zombie == null || zombie.board != board)
                        return;

                    Mouse.Instance?.MoveZombie(zombie, Lawnf.GetBoxXFromColumn(11), zombie.theZombieRow);
                    if (TypeMgr.IsLeaderZombie(zombie.theZombieType)) return;
                    for (int row = 0; row < board.roadNum; row++)
                    {
                        if (row == zombie.theZombieRow) continue;
                        board.createZombie?.SetZombie(0, row, (int)zombie.theZombieType, zombie.transform.position.x);
                    }
                };
            }
            if (board.TryGetComponent<InitBoard>(out var intro))
                intro.CompleteDedicatedHudIntro();
        }
    }
}
