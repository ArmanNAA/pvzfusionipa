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
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine.U2D;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using AutoChess;
using RhythmGame;
using RhythmGameEditor;
using VarietyFX;
using PVPScaryPot;
using HuaLun;
using UI;

namespace AutoChess
{
    public class RoundManager : MonoBehaviour
    {
        private static readonly (RoundType type, string name)[] RoundTable =
        {
            (RoundType.Award, "1-1"),
            (RoundType.Award, "1-2"),
            (RoundType.Battle, "1-3"),
            (RoundType.Battle, "1-4"),
            (RoundType.Award, "1-6"),
            (RoundType.Award, "1-7"),
            (RoundType.Award, "1-8"),
            (RoundType.Award, "1-9"),
            (RoundType.Award, "2-1"),
            (RoundType.Award, "2-2"),
            (RoundType.Award, "2-4"),
            (RoundType.Award, "2-5"),
            (RoundType.Award, "2-6"),
            (RoundType.Award, "2-7"),
            (RoundType.Award, "3-1"),
            (RoundType.Award, "3-2"),
            (RoundType.Award, "3-4"),
            (RoundType.Award, "3-5"),
            (RoundType.Award, "3-6"),
            (RoundType.Award, "3-7"),
        };

        public static int MaxRounds => RoundTable.Length;

        public Dictionary<int, ValueTuple<RoundType, string>> rounds = new Dictionary<int, ValueTuple<RoundType, string>>();
        public int currentRound;
        public RoundPhase currentPhase;
        public bool isGameOver;
        public bool lastRoundWon;
        public int PreparationSecondsRemaining => currentPhase == RoundPhase.Preparation
            ? Mathf.Max(0, Mathf.CeilToInt(phaseTimer)) : 0;

        public static RoundManager Instance { get; private set; }

        public RoundManager()
        {
        }
        private float phaseTimer;
        private Board board;
        private const float OpeningBattleSeconds = 11f;
        private bool openingOpponentSpawned;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            board = GetComponent<Board>();
            if (board != null)
            {
                if (board.config != null) board.config.ignoreZombieHouse = true;
                // The round controller owns settlement after wave 100. Keep legacy death rewards gated.
                board.theMaxWave = MaxRounds * 5 + 1;
            }
            currentRound = 1;
            InitializeGame();
        }

        internal void RestoreCheckpoint(int round, RoundPhase phase, bool won, bool gameOver)
        {
            RetireOpponents();
            currentRound = Mathf.Clamp(round, 1, MaxRounds);
            lastRoundWon = won;
            isGameOver = gameOver;
            currentPhase = gameOver || phase == RoundPhase.Settlement
                ? RoundPhase.Settlement : RoundPhase.Preparation;
            if (board != null)
            {
                board.boardTag.disableSummonZombie = true;
                board.theWave = (currentRound - (currentPhase == RoundPhase.Settlement ? 0 : 1)) * 5;
            }
            // The save has no opponent positions or timers. Replay an interrupted battle from preparation.
            phaseTimer = BetweenBattleTime();
        }
        public void ChangeStatus(RoundPhase roundPhase, bool win = false)
        {
            if (isGameOver || (roundPhase == RoundPhase.Battle && (board == null || currentPhase != RoundPhase.Preparation))) return;
            if (currentPhase == roundPhase && roundPhase != RoundPhase.Preparation) return;
            currentPhase = roundPhase;
            phaseTimer = roundPhase == RoundPhase.Battle ? RoundTime(currentRound) : BetweenBattleTime();
            if (roundPhase == RoundPhase.Battle)
            {
                if (currentRound == 1)
                {
                    // The opening award round is a short, playable deployment check on touch.
                    openingOpponentSpawned = SpawnOpeningOpponent();
                    phaseTimer = OpeningBattleSeconds;
                }
                else
                {
                    board.theWave = (currentRound - 1) * 5;
                    board.newZombieWaveCountDown = 0f;
                    board.boardTag.disableSummonZombie = false;
                }
            }
            else if (roundPhase == RoundPhase.Settlement)
            {
                if (board != null)
                {
                    board.boardTag.disableSummonZombie = true;
                    RetireOpponents();
                    board.theWave = currentRound * 5;
                }
                ProcessBattleResult(win);
            }
            else if (roundPhase == RoundPhase.Preparation)
            {
                currentRound++;
                StartRound();
            }
        }
        public int DamageWhenLose(int round)
        {
            return round > 20 ? Mathf.Clamp(2 + round, 2, 25) : RoundGroup(round) * 5;
        }
        private void GameOver(bool victory)
        {
            isGameOver = true;
            currentPhase = RoundPhase.Settlement;
            GameAPP.PlaySound(victory ? 14 : 40);
            if (victory) BoardVictory.Win(Board.Instance);
            else UIMgr.EnterLoseMenu();
        }
        private void InitializeGame()
        {
            if (rounds.Count == 0)
            {
                for (int round = 1; round <= MaxRounds; round++)
                    rounds[round] = RoundTable[round - 1];
            }
            currentPhase = RoundPhase.Preparation;
            phaseTimer = BetweenBattleTime();
        }
        private void ProcessBattleResult(bool win)
        {
            if (currentRound >= rounds.Keys.Max())
            {
                lastRoundWon = true;
                GameOver(true);
                return;
            }
            lastRoundWon = win;
            if (EconomyManager.Instance != null)
            {
                if (win) EconomyManager.Instance.OnBattleWin();
                else
                {
                    EconomyManager.Instance.OnBattleLose(DamageWhenLose(currentRound));
                    if (EconomyManager.Instance.CurrentHealth <= 0) GameOver(false);
                }
            }
        }
        public int RoundGroup(int round)
        {
            if (round >= 15 && round <= 20) return 3;
            if (round >= 9 && round <= 14) return 2;
            return 1;
        }
        public int RoundTime(int round)
        {
            if (round > 20) return 25;
            if (rounds.TryGetValue(round, out var definition) && definition.Item1 == RoundType.Award)
                return 1000000;
            return 420 - 60 * RoundGroup(round);
        }
        private int BetweenBattleTime() => currentRound <= 1 ? 15 : 25;

        private void StartRound()
        {
            phaseTimer = BetweenBattleTime();
            currentPhase = RoundPhase.Preparation;
            if (board != null && (currentRound == 9 || currentRound == 15))
            {
                for (int column = 0; column < board.columnNum; column++)
                    board.createPlant?.SetPlant(column, 1, 239, isFreeSet: true);
            }
            EconomyManager.Instance?.BeginRound(currentRound);
            ShopManager.Instance?.OnRoundStart();
            Debug.Log($"[RoundManager] Round {currentRound} started ({phaseTimer}s)");
        }
        public static RoundType RoundTypeFor(int round)
        {
            return RoundTable[Mathf.Clamp(round, 1, MaxRounds) - 1].type;
        }

        public static IReadOnlyList<ZombieType> OpponentsFor(int round, RoundType type)
        {
            if (round < 1 || round > MaxRounds) return Array.Empty<ZombieType>();
            if (round == 1) return new[] { ZombieType.NormalZombie };
            var roster = InitZombieList.zombieList;
            var enemies = new List<ZombieType>();
            if (roster == null) return enemies;
            for (int wave = 5 * round - 4; wave <= 5 * round && wave < roster.GetLength(1); wave++)
                for (int slot = 0; slot < roster.GetLength(0); slot++)
                    if (roster[slot, wave] >= 0) enemies.Add((ZombieType)roster[slot, wave]);
            return enemies;
        }

        private bool SpawnOpeningOpponent()
        {
            if (board.createZombie == null || board.roadNum < 2) return false;
            var lane = Lawnf.GetAllPlants(board).Where(plant => plant != null && plant.isActiveAndEnabled
                && plant.thePlantRow > 0).Select(plant => plant.thePlantRow)
                .FirstOrDefault(row => row < board.roadNum && !board.disAllowSetZombie[row]);
            if (lane == 0)
                lane = Enumerable.Range(1, board.roadNum - 1).LastOrDefault(row => !board.disAllowSetZombie[row]);
            if (lane == 0) return false;
            float entrance = board.SceneLayout != null ? board.SceneLayout.WorldX(board.SceneLayout.Columns - 1) + 0.35f : 8f;
            return board.createZombie.SetZombie(0, lane, (int)ZombieType.NormalZombie, entrance) != null;
        }

        private void RetireOpponents()
        {
            if (board == null || board != Board.Instance) return;
            foreach (var zombie in Lawnf.GetAllZombies(board))
                if (IsHostile(zombie)) zombie.Die(2);
        }

        private static bool IsHostile(Zombie zombie) =>
            zombie != null && zombie.theStatus != 1 && !zombie.isMindControlled;

        private void Update()
        {
            if (isGameOver || board == null || board != Board.Instance || board.over
                || GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame) return;
            if (currentPhase == RoundPhase.Preparation)
            {
                phaseTimer = Mathf.Max(0f, phaseTimer - Time.deltaTime);
                return;
            }
            if (currentPhase == RoundPhase.Settlement)
            {
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f) ChangeStatus(RoundPhase.Preparation);
                return;
            }

            phaseTimer -= currentRound == 1 ? Time.unscaledDeltaTime : Time.deltaTime;
            bool reachedLastWave = currentRound == 1 || board.theWave >= 5 * currentRound;
            if (reachedLastWave) board.boardTag.disableSummonZombie = true;
            if (reachedLastWave && board.enermyCount <= 0 && (currentRound != 1 || openingOpponentSpawned))
            {
                ChangeStatus(RoundPhase.Settlement, true);
                return;
            }
            if (phaseTimer <= 0f)
            {
                ChangeStatus(RoundPhase.Settlement, false);
                return;
            }

            float house = board.SceneLayout != null ? board.SceneLayout.Bounds.xMin - 0.7f : -8f;
            foreach (var actor in board.zombieArray)
            {
                if (actor == null || !actor.TryGetComponent<Zombie>(out var zombie)
                    || !IsHostile(zombie) || zombie.transform.position.x >= house) continue;
                ChangeStatus(RoundPhase.Settlement, false);
                return;
            }
        }
    }
}
