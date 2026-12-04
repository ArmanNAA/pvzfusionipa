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
    public enum OrderedSpawnWaveIndex { Auto, ZeroBased, OneBased }

    [Serializable]
    public sealed class CustomPlantStats
    {
        public PlantType thePlantType;
        public float attackInterval;
        public float produceInterval;
        public int attackDamage;
        public int maxHealth;
        public float cd;
        public int cost;

        public global::PlantData.PlantData_ ApplyTo(global::PlantData.PlantData_ data)
        {
            if (maxHealth > 0) data.plantHealth = maxHealth;
            if (attackDamage >= 0) data.attackDamage = attackDamage;
            if (attackInterval >= 0f && !float.IsInfinity(attackInterval)) data.attackInterval = attackInterval;
            if (produceInterval >= 0f && !float.IsInfinity(produceInterval)) data.produceInterval = produceInterval;
            if (cost >= 0) data.cardPrice = cost;
            if (cd >= 0f && !float.IsInfinity(cd)) data.coolDownTime = cd;
            return data;
        }
    }

    [Serializable]
    public sealed class CustomZombieStats
    {
        public ZombieType theZombieType;
        public int theFirstArmorMaxHealth, theSecondArmorMaxHealth, cost, summonLevel, summonWeight;
        public float armor, cd;

        internal CustomZombieStats(ZombieType type, ZombieDataManager.ZombieData original)
        {
            theZombieType = type;
            theFirstArmorMaxHealth = original?.theFirstArmorMaxHealth ?? 0;
            theSecondArmorMaxHealth = original?.theSecondArmorMaxHealth ?? 0;
            cost = original?.cost ?? 0;
            summonLevel = original?.summonLevel ?? 0;
            summonWeight = original?.summonWeight ?? 0;
            armor = original?.armor ?? 0f;
            cd = original?.cd ?? 0f;
        }

        internal ZombieDataManager.ZombieData ApplyTo(ZombieDataManager.ZombieData original) =>
            new ZombieDataManager.ZombieData(original)
            {
                theZombieType = theZombieType, theFirstArmorMaxHealth = theFirstArmorMaxHealth,
                theSecondArmorMaxHealth = theSecondArmorMaxHealth, cost = cost, summonLevel = summonLevel,
                summonWeight = summonWeight, armor = armor, cd = cd
            };
    }

    [Serializable]
    public class SerializedLevelData
    {
        public List<ScaryPotData> scaryPots = new List<ScaryPotData>();
        public VictoryType victoryType;
        public BoardConfig boardConfig;
        public BoardTag boardTag;
        public RhythmLevelData rhythmLevelData;
        public EventNodeGraph eventNodeGraph;
        public List<PlantData> plantDatas = new List<PlantData>();
        public List<CustomPlantStats> plantStatOverrides = new List<CustomPlantStats>();
        public List<SavePlantData> plants = new List<SavePlantData>();
        public List<PlantType> preSelectCards = new List<PlantType>();
        public List<ZombieType> preSelectCards_zombie = new List<ZombieType>();
        public EvolutionConfig GodShootingConfig;
        public List<AdvBuff> advBuffs = new List<AdvBuff>();
        public List<UltiBuff> ultiBuffs2 = new List<UltiBuff>();
        public List<UltiBuff> ultiBuffs = new List<UltiBuff>();
        public List<TravelDebuff> travelDebuffs = new List<TravelDebuff>();
        public List<CustomZombieStats> zombieStatOverrides = new List<CustomZombieStats>();
        private Dictionary<int, CustomPlantStats> plantsById;

        public bool TryGetPlantStats(int id, out CustomPlantStats entry)
        {
            if (plantsById == null) IndexPlantStats();
            return plantsById.TryGetValue(id, out entry);
        }

        private void IndexPlantStats()
        {
            plantsById = new Dictionary<int, CustomPlantStats>();
            if (plantStatOverrides == null) return;
            foreach (var entry in plantStatOverrides)
                if (entry != null && (int)entry.thePlantType >= 0 && entry.maxHealth > 0)
                    plantsById.TryAdd((int)entry.thePlantType, entry);
        }

        public List<ZombieData> zombieDatas = new List<ZombieData>();
        public List<ZombieType> SpawnZombies = new List<ZombieType>();
        public List<OrderedSpawn> orderedSpawns = new List<OrderedSpawn>();
        public OrderedSpawnWaveIndex orderedSpawnWaveIndex;
        public SceneType sceneType;
        public LevelType levelType;
        public int levelNumber;
        public string name;
        public int startSun;
        public int maxWave;
        public int cardCount;

        public SerializedLevelData() { }

        private void ApplyBuffs(Board board)
        {
            if (TravelMgr.Instance == null) return;
            if (advBuffs != null) foreach (var b in advBuffs) TravelMgr.Instance.GetNormalBuff(b);
            if (ultiBuffs != null) foreach (var u in ultiBuffs) TravelMgr.Instance.GetUltiBuff(u, false);
            if (ultiBuffs2 != null) foreach (var u in ultiBuffs2) TravelMgr.Instance.GetUltiBuff(u, true);
            if (travelDebuffs != null) foreach (var d in travelDebuffs) TravelMgr.Instance.GetDebuff(d);
        }

        public CustomLevelData BuildLevel()
        {
            if (orderedSpawns != null)
                foreach (var spawn in orderedSpawns)
                    if (spawn != null) _ = spawn.Zombies;

            var lvl = new CustomLevelData
            {
                SerializedLevelData = this,
                LevelNumber = levelNumber,
                Name = name,
                SceneType = sceneType,
                CardCount = cardCount > 0 ? cardCount : 14,
                Config = boardConfig ?? new BoardConfig(),
                MaxWave = maxWave,
                OrderedSpawns = orderedSpawns,
                SpawnZombies = SpawnZombies,
                VictoryType = victoryType,
                PreselectCards = preSelectCards,
                PreselectCards_zombie = preSelectCards_zombie,
                PlantDatas = plantDatas,
                ZombieDatas = zombieDatas,
                ScaryPotDatas = scaryPots
            };
            lvl.CustomOnBoardAwake = OnBoardAwake;
            lvl.CustomOnBoardStart = OnBoardStart;
            lvl.CustomOnAnimUIOver = OnAnimUIOver;
            IndexPlantStats();
            lvl.SetPlantStats(plantStatOverrides);
            return lvl;
        }

        public SerializedLevelData Copy() => JsonUtility.FromJson<SerializedLevelData>(JsonUtility.ToJson(this));

        private void InitScaryPots()
        {
            if (scaryPots == null) return;
            foreach (var p in scaryPots)
            {
                if (p == null) continue;
                var type = p.itemType != default ? p.itemType : GridItemType.ScaryPot;
                if ((int)p.thePlantType >= 0 && (int)p.theZombieType < 0)
                    ScaryPotManager.CreateScaryPot(p.thePlantType, p.theColumn, p.theRow, type);
                else if ((int)p.theZombieType >= 0)
                    ScaryPotManager.CreateScaryPot(p.theZombieType, p.theColumn, p.theRow, type);
            }
        }

        private void OnAnimUIOver(Board board)
        {
            if (board == null) return;
            if (plantStatOverrides?.Count > 0 && board.theInGameUI != null)
            {
                foreach (var card in board.theInGameUI.GetComponentsInChildren<CardUI>(false))
                {
                    if (!card.isSelected || card is SpecialCard || !TryGetPlantStats(card.theSeedType, out var stats)
                        || stats.cd < 0f || float.IsNaN(stats.cd) || float.IsInfinity(stats.cd)) continue;
                    card.CD = card.CD >= card.fullCD ? stats.cd : Mathf.Min(card.CD, stats.cd);
                    card.fullCD = stats.cd;
                }
            }
            var manager = board.GetComponent<EventNodeManager>();
            if (manager == null) return;
            foreach (var start in manager.gameStartNodes)
                manager.ExecuteEvent(start);
        }

        private void OnBoardAwake(Board board)
        {
            if (board == null) return;
            board.boardTag = boardTag;
            board.config = boardConfig != null ? boardConfig.Copy() : new BoardConfig();
            if (GodShootingConfig?.plants?.Count > 0)
            {
                var previous = GodEvolution.Evolutions;
                var scoped = new Dictionary<PlantType, PlantEvolutionData>();
                GodEvolution.Evolutions = scoped;
                GodEvolution.LoadDynamicFromConfig(GodShootingConfig);
                board.DieEvent.AddListener(() =>
                {
                    if (ReferenceEquals(GodEvolution.Evolutions, scoped))
                        GodEvolution.Evolutions = previous;
                });
            }
            if (zombieStatOverrides?.Count > 0)
            {
                if (ZombieDataManager.zombieDataDic == null || ZombieDataManager.zombieDataDic.Count == 0)
                    ZombieDataManager.LoadData();
                var previous = ZombieDataManager.zombieDataDic;
                var scoped = new Dictionary<ZombieType, ZombieDataManager.ZombieData>(previous);
                foreach (var entry in zombieStatOverrides)
                {
                    if (entry == null) continue;
                    previous.TryGetValue(entry.theZombieType, out var original);
                    scoped[entry.theZombieType] = entry.ApplyTo(original);
                }
                ZombieDataManager.zombieDataDic = scoped;
                board.DieEvent.AddListener(() =>
                {
                    if (ReferenceEquals(ZombieDataManager.zombieDataDic, scoped))
                        ZombieDataManager.zombieDataDic = previous;
                });
            }
            ApplyBuffs(board);
            SetVictoryCondition(board);
        }

        private void OnBoardStart(Board board)
        {
            if (board == null || Board.Instance != board || !board.isActiveAndEnabled) return;
            // Map setup has already applied its terrain defaults.
            board.theSun = Math.Max(0, startSun);
            var creator = board.createPlant;
            if (plants != null && creator != null)
            {
                foreach (var saved in plants)
                {
                    if (saved == null) continue;
                    var placed = creator.SetPlant(saved.thePlantColumn, saved.thePlantRow,
                        (int)saved.thePlantType, isFreeSet: true);
                    if (placed != null && placed.TryGetComponent<Plant>(out var plant))
                        saved.LoadData(plant);
                }
            }
            InitScaryPots();
            if (victoryType == VictoryType.IZVictory && board.brainManager == null)
            {
                board.brainManager = new BrainManager { board = board };
                board.brainManager.SetBrains();
            }
            if (rhythmLevelData?.notes?.Count > 0)
            {
                var manager = board.GetComponentInChildren<RhythmGame.RhythmGameManager>(true);
                if (manager == null)
                {
                    var prefab = Resources.Load<GameObject>("board/game/rhyhm/RhyhmManager");
                    if (prefab != null) manager = UnityEngine.Object.Instantiate(prefab, board.transform)
                        .GetComponent<RhythmGame.RhythmGameManager>();
                }
                if (manager != null)
                {
                    manager.board = board;
                    manager.StartRhythmGame(rhythmLevelData);
                }
            }
            if (eventNodeGraph?.nodes == null || eventNodeGraph.nodes.Count == 0) return;
            var graph = eventNodeGraph.Copy();
            var runtime = new EventNodeRuntime(graph);
            runtime.BindEntity("board", board);
            if (!board.TryGetComponent<EventNodeManager>(out var events))
                events = board.gameObject.AddComponent<EventNodeManager>();
            events.RegisterGraph(graph);
        }

        private void SetVictoryCondition(Board board)
        {
            if (board == null) return;
            board.boardVicotry = victoryType == VictoryType.IZVictory ? (BoardVictory)new IZVictory() : new DefaultVictory();
        }
    }
}
