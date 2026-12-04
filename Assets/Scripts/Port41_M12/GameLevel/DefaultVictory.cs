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
    public class DefaultVictory : BoardVictory
    {
        public override VictoryType VictoryType => (VictoryType)0;

        public DefaultVictory()
        {
        }
        protected override bool Check(Board board)
        {
            if (board == null) return false;
            if (board.theMaxWave <= 0 && !board.boardTag.isScaryPot) return false;
            return board.theWave >= board.theMaxWave && board.enermyCount <= 0 && Lawnf.GetScaryPotNum(board) == 0;
        }
    }
}
