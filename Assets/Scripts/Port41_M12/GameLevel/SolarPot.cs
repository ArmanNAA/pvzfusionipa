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
    public class SolarPot : TravelAdvantureLevelData
    {
        protected override TravelAdvanture Level => (TravelAdvanture)15;
        public override int MaxWave => 20;
        public override SceneType SceneType => (SceneType)23;
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)45, (ZombieType)31, (ZombieType)112 };

        public SolarPot()
        {
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board?.config != null) board.config.startTip = "金盆 + 向日葵";
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board != null) board.theSun += board.theSun;
            if (board != null && CreatePlant.Instance != null)
            {
                for (int r = 0; r < board.roadNum; r++)
                    for (int c = 0; c < 3; c++)
                        CreatePlant.Instance.SetPlant(c, r, 27);
            }
        }
    }
}
