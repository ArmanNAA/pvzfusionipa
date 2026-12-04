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
    public class NightSnow1 : NightSnowLevelData
    {
        public override int LevelNumber => 10;
        public override int MaxWave => 10;
        public override string Name => "雪夜：第一关";
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)92, (ZombieType)97 };

        public NightSnow1() { }
        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board == null) return;
            EventManager.AddListener(GameEvent.BoardWaveAdd, () =>
            {
                if (board == Board.Instance && board.theWave == board.theMaxWave) SnowMap.QuickSnow();
            }, board);
        }
        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            InGameText.Instance?.ShowText("在雪夜中，阿尔法军团将为你作战", 3.0f, -400f);
        }
    }
}
