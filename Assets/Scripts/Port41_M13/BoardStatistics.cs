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
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using RouteConfig = PlantEvolution.PlantEvolutionConfigLoader.RouteConfig;
using StageConfig = PlantEvolution.PlantEvolutionConfigLoader.StageConfig;
using NumberField = GameLevel.EventNodes.EventDataEditorWindow.NumberField;
using AlmanacDataLoader = AlmanacData.AlmanacDataLoader;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;
using GameLevel.Abyss;
using GameLevel.RogueShooting;
using Core.RightMenu;
using RhythmGame;
using RhythmGameEditor;
using ZenGarden;
using OpenBLive.Runtime;
using AutoChess;
using UI;
using ButtonState = MainMenu.ButtonState;
using Product = HoverGardenPanel.Product;
using TaskType = TreasureTask.TaskType;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

[Serializable]
public class BoardStatistics : ISerializationCallbackReceiver
{
    [Header("游戏基本信息")]
    [NonSerialized] private Board board;
    public GameResult gameResult;
    public long startTimeTicks;
    public long endTimeTicks;
    public float gameDuration;
    [Header("资源统计")]
    public int finalSun;
    public int sunProduced;
    public int sunConsumed;
    public int finalMoney;
    public int moneyEarned;
    public int moneyConsumed;
    public bool useTravelPoints;
    public float finalTravelPoints;
    public bool hasGodCoinReward;
    public int godCoinsEarned;
    public string godCoinRewardDescription;
    [Header("战斗统计")]
    public int zombiesKilled;
    public int zombiesMindControlled;
    public Dictionary<ZombieType, int> zombiesKilledByType = new Dictionary<ZombieType, int>();
    public float totalZombieDamage;
    [Header("植物统计")]
    public int plantsPlanted;
    public int plantsDeath;
    public int plantsShoveled;
    public Dictionary<PlantType, PlantStatisticsDetail> plantDetails = new Dictionary<PlantType, PlantStatisticsDetail>();
    [Header("波次统计")]
    public int currentWave;
    public int maxWave;
    [Header("扣分项")]
    public int mowerUsedCount;
    public ComboManager comboManager;

    [Serializable]
    private struct ZombieCount
    {
        public ZombieType type;
        public int count;
    }

    [Serializable]
    private struct PlantDetail
    {
        public PlantType type;
        public PlantStatisticsDetail detail;
    }

    [SerializeField] private List<ZombieCount> savedZombieCounts;
    [SerializeField] private List<PlantDetail> savedPlantDetails;

    public void OnBeforeSerialize()
    {
        if (zombiesKilledByType != null && zombiesKilledByType.Count > 0)
        {
            savedZombieCounts = new List<ZombieCount>(zombiesKilledByType.Count);
            foreach (var pair in zombiesKilledByType)
                savedZombieCounts.Add(new ZombieCount { type = pair.Key, count = pair.Value });
        }
        else savedZombieCounts = null;
        if (plantDetails != null && plantDetails.Count > 0)
        {
            savedPlantDetails = new List<PlantDetail>(plantDetails.Count);
            foreach (var pair in plantDetails)
                savedPlantDetails.Add(new PlantDetail { type = pair.Key, detail = pair.Value });
        }
        else savedPlantDetails = null;
    }

    public void OnAfterDeserialize()
    {
        zombiesKilledByType = new Dictionary<ZombieType, int>();
        if (savedZombieCounts != null)
            foreach (var entry in savedZombieCounts)
                zombiesKilledByType[entry.type] = entry.count;
        plantDetails = new Dictionary<PlantType, PlantStatisticsDetail>();
        if (savedPlantDetails != null)
            foreach (var entry in savedPlantDetails)
                plantDetails[entry.type] = entry.detail;
        savedZombieCounts = null;
        savedPlantDetails = null;
    }

    public BoardStatistics(Board board)
    {
        this.board = board;
        Reset();
    }
    public void GameOver(GameResult result)
    {
        endTimeTicks = DateTime.UtcNow.Ticks;
        gameResult = result;
        if (startTimeTicks <= 0) startTimeTicks = endTimeTicks;
        gameDuration = Mathf.Max(0f, (float)((endTimeTicks - startTimeTicks) / (double)TimeSpan.TicksPerSecond));
        if (board != null)
        {
            finalSun = board.theSun;
            finalMoney = board.theMoney;
            currentWave = board.theWave;
            maxWave = board.theMaxWave;
        }
        if (plantDetails != null)
        {
            int total = 0;
            foreach (var kv in plantDetails) total += kv.Value.plantedCount;
            if (total > plantsPlanted) plantsPlanted = total;
        }
        LevelResultMenu.boardStatistics = GameAPP.config != null && GameAPP.config.disableBoardStatistics ? null : this;
    }
    public void Repair(Board board)
    {
        this.board = board;
        if (zombiesKilledByType == null) zombiesKilledByType = new Dictionary<ZombieType, int>();
        if (plantDetails == null) plantDetails = new Dictionary<PlantType, PlantStatisticsDetail>();
    }
    public void Reset()
    {
        gameResult = GameResult.None;
        startTimeTicks = DateTime.UtcNow.Ticks;
        endTimeTicks = startTimeTicks;
        gameDuration = 0f;
        finalSun = 0;
        sunProduced = 0;
        sunConsumed = 0;
        finalMoney = 0;
        moneyEarned = 0;
        moneyConsumed = 0;
        useTravelPoints = false;
        finalTravelPoints = 0f;
        hasGodCoinReward = false;
        godCoinsEarned = 0;
        godCoinRewardDescription = string.Empty;
        zombiesKilled = 0;
        zombiesMindControlled = 0;
        zombiesKilledByType = new Dictionary<ZombieType, int>();
        totalZombieDamage = 0f;
        plantsPlanted = 0;
        plantsDeath = 0;
        plantsShoveled = 0;
        plantDetails = new Dictionary<PlantType, PlantStatisticsDetail>();
        currentWave = 0;
        maxWave = 0;
        mowerUsedCount = 0;
    }
}
