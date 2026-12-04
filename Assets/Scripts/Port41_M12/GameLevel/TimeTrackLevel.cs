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
    public class TimeTrackLevel : ChallengeLevelData
    {
        private Board timerBoard;

        protected override ChallengeLevel Level => (ChallengeLevel)193;
        public override int MaxWave => 40;
        public override string Name => "时间陷阱";
        public override SceneType SceneType => (SceneType)2;
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)17, (ZombieType)19,
            (ZombieType)16, (ZombieType)14, (ZombieType)81, (ZombieType)82, (ZombieType)6,
            (ZombieType)77, (ZombieType)66
        };

        public TimeTrackLevel() { }

        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            if (board == null || board.over || timerBoard == board) return;
            timerBoard = board;
            InGameText.Instance?.ShowText("每当你击杀一只僵尸后，获得0.2秒时间\n每当你种下一株新植物后，获得1秒，如果这是第一次种下该植物，则获得10秒时间\n你需要在规定的时间内通关", 10f, -400f);
            Update(board).Forget();
        }

        private async UniTask Update(Board board)
        {
            var seenPlants = new HashSet<PlantType>();
            float remainingTime = 60f;
            var token = board.GetCancellationTokenOnDestroy();

            bool IsCurrentRun() => board != null && Board.Instance == board && !board.over && !board.droppedAwardOrOver;

            void OnZombieDeath(object value)
            {
                if (value is Zombie zombie && zombie.board == board && IsCurrentRun())
                    remainingTime += 0.2f;
            }

            void OnPlantCreate(object value)
            {
                if (value is Plant plant && plant.board == board && IsCurrentRun())
                    remainingTime += seenPlants.Add((PlantType)plant.thePlantType) ? 10f : 1f;
            }

            EventManager.AddListener_obj(GameEvent.ZombieDeath, OnZombieDeath, board);
            EventManager.AddListener_obj(GameEvent.OnPlantCreate, OnPlantCreate, board);
            try
            {
                int displayedSeconds = -1;
                while (!await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow())
                {
                    if (!IsCurrentRun()) return;

                    remainingTime -= Time.unscaledDeltaTime;
                    if (remainingTime <= 0f)
                    {
                        board.over = true;
                        board.droppedAwardOrOver = true;
                        board.boardStatistics?.GameOver(GameResult.Timeout);
                        UIMgr.EnterLoseMenu("游戏失败：剩余时间已耗尽");
                        return;
                    }

                    int seconds = Mathf.RoundToInt(remainingTime);
                    if (displayedSeconds == seconds) continue;
                    string title = $"{Name}：剩余时间：{seconds}秒";
                    if (InGameUI.Instance != null)
                        InGameUI.Instance.SetLevelName(title);
                    else if (InGameUIMgr.Instance != null)
                        InGameUIMgr.Instance.SetIntroLevelName(title);
                    else
                        continue;
                    displayedSeconds = seconds;
                }
            }
            finally
            {
                EventManager.RemoveListener(GameEvent.ZombieDeath, OnZombieDeath);
                EventManager.RemoveListener(GameEvent.OnPlantCreate, OnPlantCreate);
                if (ReferenceEquals(timerBoard, board)) timerBoard = null;
            }
        }
    }
}
