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
    public class WheelChallengeLevel : ChallengeLevelData
    {
        protected override ChallengeLevel Level => (ChallengeLevel)190;
        public override int MaxWave => 20;
        public override string Name => "手推车挑战";
        public override SceneType SceneType => SceneType.Travel_roof;
        public override Dictionary<int, int> PlantCostOverrides =>
            new Dictionary<int, int> { [(int)PlantType.Pot] = (Board.Instance?.maxSun ?? 99990) + 1 };
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            ZombieType.NormalZombie,
            ZombieType.ConeZombie,
            ZombieType.BucketZombie,
            ZombieType.DollDiamond,
            ZombieType.CoachPaper,
            ZombieType.PolevaulterZombie,
            ZombieType.SuperPolevaulter,
            ZombieType.JacksonZombie,
            ZombieType.ElitePaperZombie,
            ZombieType.BucketPaper,
            ZombieType.Gargantuar,
            ZombieType.RedGargantuar,
        };

        public WheelChallengeLevel() { }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.cardCountLimit = CardCount;
            if (board.config != null)
            {
                board.config.tipTime = 10f;
                board.config.startTip = "手推车可以用来暂存和移动植物，且可以刷新植物状态\n在这一关中仅需3秒冷却，通关后可在绝大部分关卡中使用";
            }
            if (TravelMgr.Instance != null)
            {
                TravelMgr.Instance.GetNormalBuff(1000);
                TravelMgr.Instance.GetNormalBuff(AdvBuff.Tool_手拖车);
                TravelMgr.Instance.GetNormalBuff(1002);
            }
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board == null || board.createPlant == null) return;
            board.createPlant.SetPlant(1, 1, (int)PlantType.Pot, isFreeSet: true);
            board.createPlant.SetPlant(4, 1, (int)PlantType.Pot, isFreeSet: true);
            board.createPlant.SetPlant(1, 4, (int)PlantType.Pot, isFreeSet: true);
            board.createPlant.SetPlant(4, 4, (int)PlantType.Pot, isFreeSet: true);
        }

        public override void ReinforcePlant(Plant plant)
        {
            base.ReinforcePlant(plant);
            if (plant == null || plant.thePlantType != (int)PlantType.Pot) return;
            plant.thePlantMaxHealth = 300;
            plant.thePlantHealth = 300;
        }
    }
}
