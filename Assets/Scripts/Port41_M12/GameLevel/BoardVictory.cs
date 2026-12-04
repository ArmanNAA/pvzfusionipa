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
    public abstract class BoardVictory
    {
        public int CheckCount { get; set; }
        public Action Victiory { get; set; }
        public virtual VictoryType VictoryType { get; set; }

        protected BoardVictory()
        {
        }
        protected virtual bool Check(Board board)
        {
            return false;
        }
        public void OnUpdate(Board board)
        {
            if (board == null || board.over || board.droppedAwardOrOver) return;
            if (!Check(board)) return;
            board.over = board.droppedAwardOrOver = true;
            if (Victiory != null)
                Victiory.Invoke();
            else
                Lawnf.SetAward(board, Vector2.zero, false, false);
            if (LevelManager.TryGetLevelData(out var levelData) && levelData != null)
                levelData.OnBoardWin(board);
            board.boardStatistics?.GameOver(GameResult.Victory);
        }
        public void Win()
        {
            Win(Board.Instance);
        }

        public static void Win(Board b)
        {
            if (b == null || b.over || b.droppedAwardOrOver) return;
            b.over = b.droppedAwardOrOver = true;
            b.boardStatistics?.GameOver(GameResult.Victory);
            Lawnf.SetAward(b, Vector2.zero, false, false);
        }
    }
}
