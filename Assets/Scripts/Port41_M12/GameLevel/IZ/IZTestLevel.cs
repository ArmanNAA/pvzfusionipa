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
    public class IZTestLevel : IZLevelData
    {
        protected override IZlevel Level => (IZlevel)1;
        public override string Name => "斗蛐蛐";
        public override int StartSun => 999999;
        public override int RedLine => 0;
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)35
        };

        public IZTestLevel()
        {
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.SetRedLine(RedLine);
            board.boardTag.isIZ = true;
            if (board.config != null)
            {
                board.config.minOriginalSpeed = 1.3f;
                board.config.maxOriginalSpeed = 1.3f;
            }
            board.theSun = StartSun;
            board.lockedDifficulty = -1;
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board != null && board.brainManager == null)
                board.brainManager = new BrainManager();
        }
    }
}
