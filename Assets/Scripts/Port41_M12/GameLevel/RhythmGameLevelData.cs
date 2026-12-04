using System;
using System.Collections.Generic;
using RhythmGame;
using UnityEngine;

namespace GameLevel
{
    public class RhythmGameLevelData : ChallengeLevelData
    {
        protected override ChallengeLevel Level => ChallengeLevel.RhythmGame;
        public override int MaxWave => 100;
        public override string Name => "节 奏 大 师";
        public override SceneType SceneType => SceneType.LongMap_rhy;
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)4, (ZombieType)9
        };

        public RhythmGameLevelData() { }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;

            board.boardTag.disableSelectCard = true;
            board.boardTag.disableInInterlude = true;
            board.boardTag.disableNormalSun = true;
            board.theWave = 11;
            board.newZombieWaveCountDown = 3f;
            board.config.firstWaveArrivedTimer = 3f;
            board.config.zombieCountMultiplier = 3f;
            board.config.startTip = "根据音乐节奏点击到达目标区的音符";
            GetOrMountManager(board);
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board == null) return;
            EventManager.AddListener(GameEvent.BoardWaveAdd, () =>
            {
                if (board == Board.Instance && board.theWave == 19) board.theWave = 18;
            }, board);
            if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.InInterlude
                && board.TryGetComponent<InitBoard>(out var intro))
            {
                // The legacy intro assumes a plant selection. Use its normal battle transition directly.
                intro.CancelInvoke();
                intro.RemoveUI();
            }
            else if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame)
            {
                HideBattleTools(board);
            }

            var manager = GetOrMountManager(board);
            if (manager == null) return;

            var chart = LoadChart();
            if (chart == null) return;
            manager.StartRhythmGame(chart);
            foreach (var track in manager.tracks)
            {
                if (track == null) continue;
                if (track.trackRenderer != null) track.trackRenderer.sortingLayerName = "up";
                if (track.lineRenderer != null) track.lineRenderer.sortingLayerName = "up";
            }
        }

        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            HideBattleTools(board);
        }

        private static void HideBattleTools(Board board)
        {
            if (board == null || board.theInGameUI == null || !board.theInGameUI.TryGetComponent<InGameUIMgr>(out var hud))
                return;
            if (hud.SeedBank != null) hud.SeedBank.SetActive(false);
            if (hud.ShovelBank != null) hud.ShovelBank.SetActive(false);
            if (hud.SlowTrigger != null) hud.SlowTrigger.SetActive(false);
        }

        public static RhythmLevelData LoadChart()
        {
            var chart = Resources.Load<TextAsset>("audio/music/Loon");
            if (chart == null)
            {
                Debug.LogError("Rhythm chart resource audio/music/Loon is missing.");
                return null;
            }
            try
            {
                var level = JsonUtility.FromJson<RhythmLevelData>(chart.text.TrimStart('\uFEFF'));
                if (level?.notes != null && level.notes.Count > 0)
                {
                    level.musicType = MusicType.Loon;
                    level.musicName = "music/loon";
                    level.fallTime = 1f;
                    return level;
                }
                Debug.LogError("Rhythm chart contains no notes.");
            }
            catch (ArgumentException ex)
            {
                Debug.LogError(ex.Message);
            }
            return null;
        }

        private static RhythmGameManager GetOrMountManager(Board board)
        {
            var manager = board.GetComponentInChildren<RhythmGameManager>(true);
            if (manager == null)
            {
                var prefab = Resources.Load<GameObject>("board/game/rhyhm/RhyhmManager");
                if (prefab != null) manager = UnityEngine.Object.Instantiate(prefab, board.transform)
                    .GetComponent<RhythmGameManager>();
            }
            if (manager != null) manager.board = board;
            return manager;
        }
    }
}
