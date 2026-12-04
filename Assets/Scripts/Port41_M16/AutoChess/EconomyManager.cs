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
    public class EconomyManager : MonoBehaviour
    {
        private const int initialHealth = 100;
        public const int maxLevel = 10;
        private const int initialExp = 0;
        private const int initialLevel = 3;
        private const int maxInterest = 4;
        private const int maxHealth = 100;
        private const int refreshCost = 2;
        private const int winReward = 1;
        private const int baseIncome = 5;
        private const int initialGold = 3;
        private const int expCost = 4;
        private int currentLevel;
        private int currentExp;
        private int currentHealth;
        private int winStreak;
        private int currentRound;
        private Board board;
        private int lastDisplayedGold = initialGold;

        public event Action<int, int> OnExpChanged;
        public event Action<bool> OnGameOver;
        public event Action<int> OnGoldChanged;
        public event Action<int, int> OnHealthChanged;
        public event Action<int> OnIncomeReceived;
        public event Action<int> OnLevelChanged;
        public event Action<int> OnRoundChanged;
        public int CurrentExp => currentExp;
        public int CurrentGold
        {
            get => board != null ? board.theSun : lastDisplayedGold;
            private set
            {
                if (board != null) board.theSun = value;
                lastDisplayedGold = value;
                OnGoldChanged?.Invoke(value);
            }
        }
        public int CurrentHealth => currentHealth;
        public int CurrentLevel => currentLevel;
        public int CurrentRound => currentRound;
        public int ExpCost => expCost;
        public int ExpToNextLevel => GetRequiredExp(currentLevel);
        public static EconomyManager Instance { get; private set; }
        public int MaxPlantCount => Mathf.Clamp(currentLevel, 1, maxLevel);
        public int RefreshCost => refreshCost;
        public int WinStreak => winStreak;

        public EconomyManager()
        {
        }
        public void AddExp(int amount)
        {
            if (amount <= 0 || currentLevel >= maxLevel) return;
            currentExp += amount;
            while (currentLevel < maxLevel && currentExp >= ExpToNextLevel)
            {
                currentExp -= ExpToNextLevel;
                currentLevel++;
                OnLevelChanged?.Invoke(currentLevel);
            }
            OnExpChanged?.Invoke(currentExp, ExpToNextLevel);
        }
        private void LateUpdate()
        {
            if (lastDisplayedGold == CurrentGold) return;
            lastDisplayedGold = CurrentGold;
            OnGoldChanged?.Invoke(lastDisplayedGold);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            board = GetComponent<Board>();
            if (board != null) board.theSun = initialGold;
            lastDisplayedGold = initialGold;
            currentLevel = initialLevel;
            currentHealth = initialHealth;
            currentRound = 1;
        }
        public bool BuyExp()
        {
            if (currentLevel >= maxLevel || !SpendGold(expCost)) return false;
            AddExp(4);
            return true;
        }
        public bool BuyLevelUp()
        {
            if (currentLevel >= maxLevel || !SpendGold(GetUpgradeCost())) return false;
            AddExp(ExpToNextLevel);
            return true;
        }
        public int CalculateIncome(bool isWin)
        {
            int victoryIncome = isWin ? winReward + Mathf.Min(3, winStreak) : 0;
            return baseIncome + CalculateInterest() + victoryIncome;
        }
        private int CalculateInterest()
        {
            return Mathf.Clamp(CurrentGold / 10, 0, maxInterest);
        }
        public void EarnGold(int amount)
        {
            if (amount <= 0) return;
            CurrentGold += amount;
        }
        private int GetRequiredExp(int level)
        {
            return level switch
            {
                3 => 4,
                4 => 6,
                5 => 20,
                6 => 40,
                7 => 48,
                8 => 72,
                9 => 84,
                _ => 999
            };
        }
        public int GetUpgradeCost()
        {
            return currentLevel < maxLevel ? 4 * (currentLevel + 1) : 999;
        }
        public void Heal(int amount)
        {
            currentHealth = Mathf.Clamp(currentHealth + Mathf.Max(0, amount), 0, maxHealth);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }
        private void InitializeGameData()
        {
            ResetGameData();
            Debug.Log($"[EconomyManager] 游戏初始化完成 - 金币:{CurrentGold} 等级:{currentLevel} 血量:{currentHealth}");
        }
        public void OnBattleLose(int damage)
        {
            winStreak = 0;
            TakeDamage(damage);
            AwardBattleIncome(false);
        }
        public void OnBattleWin()
        {
            winStreak++;
            AwardBattleIncome(true);
        }
        internal void BeginRound(int round)
        {
            currentRound = round;
            OnRoundChanged?.Invoke(currentRound);
            AddExp(2);
        }
        private void AwardBattleIncome(bool isWin)
        {
            int income = CalculateIncome(isWin);
            EarnGold(income);
            OnIncomeReceived?.Invoke(income);
        }
        public void ResetGameData()
        {
            currentLevel = initialLevel;
            currentExp = initialExp;
            currentHealth = initialHealth;
            CurrentGold = initialGold;
            winStreak = 0;
            currentRound = 1;
        }
        internal void RestoreCheckpoint(int gold, int level, int experience, int health, int streak, int round)
        {
            CurrentGold = Mathf.Max(0, gold);
            currentLevel = Mathf.Clamp(level, initialLevel, maxLevel);
            currentExp = Mathf.Clamp(experience, 0, ExpToNextLevel - 1);
            currentHealth = Mathf.Clamp(health, 0, maxHealth);
            winStreak = Mathf.Max(0, streak);
            currentRound = round;
            OnLevelChanged?.Invoke(currentLevel);
            OnExpChanged?.Invoke(currentExp, ExpToNextLevel);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnRoundChanged?.Invoke(currentRound);
        }
        public void SellPlant(int plantCost)
        {
            EarnGold(Mathf.Max(1, plantCost));
        }
        public bool SpendGold(int amount)
        {
            if (amount < 0 || CurrentGold < amount) return false;
            CurrentGold -= amount;
            return true;
        }
        public void TakeDamage(int damage)
        {
            currentHealth = Mathf.Clamp(currentHealth - Mathf.Max(0, damage), 0, maxHealth);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            if (currentHealth <= 0) OnGameOver?.Invoke(false);
        }
    }
}
