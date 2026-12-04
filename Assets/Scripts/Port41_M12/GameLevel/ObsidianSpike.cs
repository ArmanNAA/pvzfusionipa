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
    public class ObsidianSpike : TravelAdvantureLevelData
    {
        protected override TravelAdvanture Level => (TravelAdvanture)9;
        public override int MaxWave => 30;
        public override SceneType SceneType => (SceneType)2;
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)16, (ZombieType)18, (ZombieType)201, (ZombieType)14, (ZombieType)222 };

        public ObsidianSpike()
        {
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board?.config != null) board.config.startTip = "冰地刺王 + 火地刺王";
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board != null) board.theSun += board.theSun;
        }
    }
}
