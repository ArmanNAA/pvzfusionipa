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
    public class RandomMix3Level : ChallengeLevelData
    {
        protected float difficulty = 1f;

        protected override ChallengeLevel Level => (ChallengeLevel)179;
        public override int MaxWave => 100;
        public override string Name => "随机融合：命运";
        public override SceneType SceneType => (SceneType)6;
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            (ZombieType)105, (ZombieType)110, (ZombieType)215
        };

        public RandomMix3Level() { }

        public float DynamicRandom(float good, float bad)
        {
            float t = UnityEngine.Random.value;
            float bias = Mathf.Clamp(difficulty, 0.5f, 1.5f);
            return Mathf.Lerp(bad, good, Mathf.Clamp01(t / bias));
        }

        public int DynamicRandom(int good, int bad)
        {
            return Mathf.RoundToInt(DynamicRandom((float)good, (float)bad));
        }

        public void GetBuffs(Board board)
        {
            if (TravelMgr.Instance == null) return;
            var advs = Enum.GetValues(typeof(AdvBuff));
            if (advs.Length > 0) TravelMgr.Instance.GetNormalBuff((AdvBuff)advs.GetValue(UnityEngine.Random.Range(0, advs.Length)));
            InGameText.Instance?.ShowText("命运赐福已刷新！", 5f, -400f);
        }

        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            string msg = SceneType == SceneType.Day_6
                ? "每一波开始更新卡槽上的卡牌并获得随机阳光，越到后期金卡越多，\n可以拆分植物，拆分不需要阳光\n配方随机，定期更新配方，植物、僵尸的数值随机\n对着植物按<color=yellow>H</color>可以查看植物数据"
                : "每一波开始更新卡槽上的卡牌并获得随机阳光，越到后期金卡越多，\n植物、僵尸的数值随机\n对着植物按<color=yellow>H</color>可以查看植物数据";
            InGameText.Instance?.ShowText(msg, 15f, -400f);
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.boardTag.disableSelectCard = true;
            board.boardTag.isSuperRandom = true;
            board.boardTag.enableAllTravelPlant = true;
            board.config.applyRandomData = true;
            board.config.plantModifyMin = Mathf.Max(0.2f, board.config.plantModifyMin);
            board.config.plantModifyMax = Mathf.Max(board.config.plantModifyMin, board.config.plantModifyMax);
            board.config.zombieModifyMin = Mathf.Max(0.1f, board.config.zombieModifyMin);
            board.config.zombieModifyMax = Mathf.Max(board.config.zombieModifyMin, board.config.zombieModifyMax);
            TravelMgr.Instance?.GetNormalBuff(1000);
            if (SceneType == SceneType.Day_6)
            {
                board.boardTag.isDixMix = true;
                board.boardTag.isRandomMix2 = true;
                board.UpdateRandomData();
                TravelMgr.Instance?.GetNormalBuff(1014);
                TravelMgr.Instance?.GetNormalBuff(1003);
            }
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board == null) return;
            difficulty = 1f;
            board.theSun += DynamicRandom(50, 10);
            EventManager.AddListener(GameEvent.BoardWaveAdd, () =>
            {
                if (Board.Instance != board) return;
                UpdateDifficulty();
                board.theSun += DynamicRandom(50, 10) * 5;
            }, board);
        }

        public override void OnBoardWin(Board board)
        {
            base.OnBoardWin(board);
            GameAPP.config?.levelComplete?.LevelVictory(LevelType.Challenge, LevelNumber);
        }

        public void UpdateDifficulty()
        {
            difficulty = Mathf.Max(0.5f, difficulty * 0.5f + 0.5f);
        }
    }
}
