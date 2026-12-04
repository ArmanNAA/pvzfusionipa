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
    public class UltimateMagnet : TravelAdvantureLevelData
    {
        protected override TravelAdvanture Level => (TravelAdvanture)14;
        public override int MaxWave => 30;
        public override SceneType SceneType => (SceneType)2;
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)210, (ZombieType)209, (ZombieType)28, (ZombieType)72, (ZombieType)205, (ZombieType)221, (ZombieType)202 };

        public UltimateMagnet()
        {
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board?.config != null) board.config.startTip = "流光磁力菇 + 樱桃磁力菇";
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board != null) board.theSun += board.theSun;
            if (CreatePlant.Instance != null)
            {
                CreatePlant.Instance.SetPlant(1, 1, 3);
                CreatePlant.Instance.SetPlant(1, 4, 3);
                CreatePlant.Instance.SetPlant(4, 1, 3);
                CreatePlant.Instance.SetPlant(4, 4, 3);
            }
        }
        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            CreatePlant.Instance?.SetPlant(8, 0, 30);
            for (int i = 0; i < 4; i++)
                CreateZombie.Instance?.SetZombie(0, 0, 210, 9.9f);
        }
    }
}
