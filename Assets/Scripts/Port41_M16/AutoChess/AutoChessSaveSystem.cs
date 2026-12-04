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
    public class AutoChessSaveSystem : MonoBehaviour
    {
        [Serializable]
        public class PlantSaveData
        {
        public PlantType thePlantType;
        public int theColumn;
        public int theRow;
        public int starLevel;
        public int purchaseCost;
        public int health;
        
        public PlantSaveData() { }
        
        }

        [Serializable]
        public class SaveData
        {
        public string saveName;
        public string saveTime;
        public int saveVersion;
        public int playTime;
        public int gold;
        public int level;
        public int exp;
        public int health;
        public int plantCount;
        public int winStreak;
        public int currentRound;
        public bool shopLocked;
        public int shopRerolls;
        public List<string> shopPlantNames;
        public List<PlantSaveData> plantsOnBoard;
        public int totalRounds;
        public int totalWins;
        public int totalLosses;
        public int maxWinStreak;
        public int bossesDefeated;
        public RoundPhase currentPhase;
        public bool lastRoundWon;
        public bool isGameOver;
        
        public SaveData() { }
        
        }

        public class SaveSlot
        {
        public int slotIndex;
        public string saveName;
        public string saveTime;
        public int round;
        public int level;
        public bool isEmpty;
        
        public SaveSlot() { }
        
        }

        private static AutoChessSaveSystem instance;
        private const string saveFolder = "AutoChessSaves";
        private const string autoSaveFileName = "autosave.json";
        private const int maxSaveSlots = 5;
        private const float autoSaveInterval = 60;
        private float autoSaveTimer;
        private int currentPlayTime;
        private AtomicJsonSaveStore store;
        private List<SaveSlot> saveSlots = new List<SaveSlot>();

        public event Action OnAutoSave;
        public event Action<string> OnLoadFailed;
        public event Action<SaveData> OnLoadSuccess;
        public event Action<string> OnSaveFailed;
        public event Action<string> OnSaveSuccess;
        public int CurrentPlayTime => currentPlayTime;
        public static AutoChessSaveSystem Instance => instance;
        public bool IsAutoSaveEnabled { get; set; } = true;
        public IReadOnlyList<SaveSlot> SaveSlots => saveSlots;

#if UNITY_EDITOR
        private static string testSaveDirectory;

        public static IDisposable UseTestSaveDirectory(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentException(nameof(directory));
            var scope = new RestoreTestSaveDirectory(testSaveDirectory);
            testSaveDirectory = System.IO.Path.GetFullPath(directory);
            return scope;
        }

        private sealed class RestoreTestSaveDirectory : IDisposable
        {
            private readonly string previous;
            public RestoreTestSaveDirectory(string directory) => previous = directory;
            public void Dispose() => testSaveDirectory = previous;
        }
#endif

        public AutoChessSaveSystem()
        {
        }
        private void ApplyGameData(SaveData data)
        {
            var board = GetComponent<Board>();
            var view = GetComponent<AutoChessUI>();
            bool hasBoardPlants = data.plantsOnBoard != null && data.plantsOnBoard.Any(ps => ps != null);
            if (board != null
                ? (board != Board.Instance || (hasBoardPlants && (board.createPlant == null || view == null)))
                : (Board.Instance != null || hasBoardPlants))
                throw new InvalidOperationException("The AutoChess board is unavailable.");

            if (hasBoardPlants) ValidateSavedPlants(board, view, data.plantsOnBoard);

            int round = Mathf.Clamp(data.currentRound, 1, RoundManager.MaxRounds);
            // The prior loader treated zero health as missing in older or hand-authored saves.
            int health = data.saveVersion < 2 && data.health == 0 ? 100 : data.health;
            bool gameOver = data.isGameOver || health <= 0 || data.currentRound > RoundManager.MaxRounds
                || (round == RoundManager.MaxRounds && data.currentPhase == RoundPhase.Settlement);
            bool won = data.currentRound > RoundManager.MaxRounds || data.lastRoundWon || (data.saveVersion < 2 && data.winStreak > 0);
            var shop = GetComponent<ShopManager>();
            GetComponent<RoundManager>()?.RestoreCheckpoint(round, data.currentPhase, won, gameOver);
            view?.ClearOwnedPlants();
            currentPlayTime = data.playTime;
            autoSaveTimer = 0f;
            GetComponent<EconomyManager>()?.RestoreCheckpoint(data.gold, data.level, data.exp, health, data.winStreak, round);
            if (data.plantsOnBoard != null)
            {
                foreach (var ps in data.plantsOnBoard)
                    if (ps != null) CreatePlantFromSaveData(board, view, shop, ps);
            }
            shop?.RestoreCheckpoint(data.shopPlantNames, data.shopLocked, data.shopRerolls);
            GetComponent<SynergyManager>()?.RecalculateAllSynergies();
        }

        private static void ValidateSavedPlants(Board board, AutoChessUI view, List<PlantSaveData> plants)
        {
            var occupied = new HashSet<Vector2Int>();
            var layout = board.SceneLayout;
            var prefabs = GameAPP.plantPrefab;
            foreach (var saved in plants)
            {
                if (saved == null) continue;
                int column = saved.theColumn;
                int row = saved.theRow;
                if (board.boxType == null || column < 0 || column >= board.boxType.GetLength(0)
                    || row < 0 || row >= board.boxType.GetLength(1) || row >= board.roadNum
                    || (layout != null && (column >= layout.Columns || row >= layout.Rows))
                    || !occupied.Add(new Vector2Int(column, row)))
                    throw new System.IO.InvalidDataException($"Invalid AutoChess plant cell ({column}, {row}).");

                int type = (int)saved.thePlantType;
                if (!prefabs.TryGetValue(type, out var prefab) || prefab == null || !prefab.TryGetComponent<Plant>(out _))
                    throw new System.IO.InvalidDataException($"No plant prefab for AutoChess type {type}.");

                if (Lawnf.Get1x1Plants(column, row).Any(plant =>
                    !view.OwnedPlants.Any(entry => entry.Plant == plant)))
                    throw new System.IO.InvalidDataException($"AutoChess plant cell ({column}, {row}) is occupied.");
            }
        }

        public void AutoSaveGame()
        {
            if (!IsAutoSaveEnabled) return;
            try
            {
                var data = CollectGameData();
                if (!store.TrySave(autoSaveFileName, data))
                    throw new System.IO.IOException("The AutoChess autosave could not be written.");
                OnAutoSave?.Invoke();
            }
            catch (Exception ex) { OnSaveFailed?.Invoke(ex.Message); }
        }
        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Awake()
        {
            instance = this;
            InitializeSaveSystem();
        }
        private SaveData CollectGameData()
        {
            var eco = GetComponent<EconomyManager>();
            var shop = GetComponent<ShopManager>();
            var roundMgr = GetComponent<RoundManager>();
            var view = GetComponent<AutoChessUI>();
            var data = new SaveData
            {
                saveName = "AutoSave",
                saveTime = DateTime.UtcNow.ToString("o"),
                saveVersion = 2,
                playTime = currentPlayTime,
                gold = eco != null ? eco.CurrentGold : 0,
                level = eco != null ? eco.CurrentLevel : 3,
                exp = eco != null ? eco.CurrentExp : 0,
                health = eco != null ? eco.CurrentHealth : 100,
                winStreak = eco != null ? eco.WinStreak : 0,
                currentRound = roundMgr != null ? roundMgr.currentRound : 1,
                shopLocked = shop != null && shop.IsShopLocked,
                shopRerolls = shop != null ? shop.RerollCountThisRound : 0,
                plantsOnBoard = new List<PlantSaveData>(),
                shopPlantNames = new List<string>(),
                currentPhase = roundMgr != null ? roundMgr.currentPhase : RoundPhase.Preparation,
                lastRoundWon = roundMgr != null && roundMgr.lastRoundWon,
                isGameOver = roundMgr != null && roundMgr.isGameOver
            };
            if (shop != null)
                foreach (var offer in shop.CurrentShopPlants)
                    data.shopPlantNames.Add(offer != null ? offer.PlantType.ToString() : string.Empty);
            if (view != null)
            {
                foreach (var entry in view.OwnedPlants)
                {
                    var p = entry.Plant;
                    if (p == null || !p.gameObject.activeInHierarchy || p.thePlantHealth <= 0) continue;
                    data.plantsOnBoard.Add(new PlantSaveData
                    {
                        thePlantType = (PlantType)p.thePlantType,
                        theColumn = p.thePlantColumn,
                        theRow = p.thePlantRow,
                        starLevel = AutoChessUI.StarRank(p),
                        purchaseCost = entry.Cost,
                        health = p.thePlantHealth
                    });
                }
                data.plantCount = data.plantsOnBoard.Count;
            }
            return data;
        }
        private static void CreatePlantFromSaveData(Board board, AutoChessUI view, ShopManager shop, PlantSaveData plantData)
        {
            int column = plantData.theColumn;
            int row = plantData.theRow;
            if (column < 0 || column >= board.boxType.GetLength(0) || row < 0 || row >= board.roadNum
                || Lawnf.Get1x1Plants(column, row).Count != 0)
                return;
            var go = board.createPlant.SetPlant(column, row, (int)plantData.thePlantType, isFreeSet: true);
            if (go == null || !go.TryGetComponent<Plant>(out var plant)) return;
            int rank = Mathf.Clamp(plantData.starLevel, 1, 3);
            for (int next = 2; next <= rank; next++) AutoChessUI.Promote(plant, next);
            if (plantData.health > 0) plant.thePlantHealth = Mathf.Min(plantData.health, plant.thePlantMaxHealth);
            // Older saves never recorded purchase cost. Three equal ranks combine at each promotion.
            int cost = plantData.purchaseCost > 0 ? plantData.purchaseCost
                : (shop?.FindPlant(plantData.thePlantType)?.Cost ?? 1) * (rank == 3 ? 9 : rank == 2 ? 3 : 1);
            view?.TrackOwnedPlant(plant, cost, select: false);
        }
        public void DeleteAutoSave()
        {
            DeleteCheckpoint(autoSaveFileName);
        }
        public bool DeleteSave(int slotIndex)
        {
            if (!IsValidSaveSlot(slotIndex) || !DeleteCheckpoint(GetSaveFileName(slotIndex))) return false;
            InitializeSaveSlots();
            return true;
        }
        private bool DeleteCheckpoint(string name)
        {
            string path = store.FilePath(name);
            string backup = path + ".bak";
            if (!System.IO.File.Exists(path) && !System.IO.File.Exists(backup)) return false;
            System.IO.File.Delete(backup);
            System.IO.File.Delete(path);
            return true;
        }
        public string GetAutoSaveInfo()
        {
            var data = ReadCheckpoint(autoSaveFileName);
            return data == null ? string.Empty : JsonUtility.ToJson(data, true);
        }
        private static string GetSaveFileName(int slotIndex) => $"slot_{slotIndex}.json";
        private static bool IsValidSaveSlot(int slotIndex) => slotIndex >= 0 && slotIndex < maxSaveSlots;

        private string GetSaveFolderPath()
        {
#if UNITY_EDITOR
            if (testSaveDirectory != null) return testSaveDirectory;
#endif
            return System.IO.Path.Combine(Application.persistentDataPath, saveFolder);
        }
        public string GetSaveSystemInfo()
        {
            int used = 0;
            for (int i = 0; i < saveSlots.Count; i++) if (!saveSlots[i].isEmpty) used++;
            return $"Slots: {used}/{maxSaveSlots}, AutoSave: {HasAutoSave()}";
        }
        public bool HasAutoSave()
        {
            return ReadCheckpoint(autoSaveFileName) != null;
        }
        private SaveData ReadCheckpoint(string name)
        {
            var data = store.Load<SaveData>(name, out var source);
            return source == JsonSaveSource.Primary || source == JsonSaveSource.Backup ? data : null;
        }

        private void InitializeSaveSlots()
        {
            saveSlots.Clear();
            for (int i = 0; i < maxSaveSlots; i++)
            {
                var slot = new SaveSlot { slotIndex = i, isEmpty = true };
                var data = ReadCheckpoint(GetSaveFileName(i));
                if (data != null)
                {
                    slot.isEmpty = false;
                    slot.saveName = data.saveName;
                    slot.saveTime = data.saveTime;
                    slot.round = data.currentRound;
                    slot.level = data.level;
                }
                saveSlots.Add(slot);
            }
        }
        private void InitializeSaveSystem()
        {
            store = new AtomicJsonSaveStore(GetSaveFolderPath());
            InitializeSaveSlots();
        }
        public bool LoadAutoSave() => LoadCheckpoint(autoSaveFileName);
        public bool LoadGame(int slotIndex) => IsValidSaveSlot(slotIndex) && LoadCheckpoint(GetSaveFileName(slotIndex));

        private bool LoadCheckpoint(string name)
        {
            try
            {
                var data = ReadCheckpoint(name);
                if (data == null) return false;
                ApplyGameData(data);
                OnLoadSuccess?.Invoke(data);
                return true;
            }
            catch (Exception ex) { OnLoadFailed?.Invoke(ex.Message); return false; }
        }
        public bool SaveGame(int slotIndex, string saveName = null)
        {
            if (!IsValidSaveSlot(slotIndex)) return false;
            try
            {
                var data = CollectGameData();
                if (!string.IsNullOrEmpty(saveName)) data.saveName = saveName;
                if (!store.TrySave(GetSaveFileName(slotIndex), data))
                    throw new System.IO.IOException("The AutoChess checkpoint could not be written.");
                InitializeSaveSlots();
                OnSaveSuccess?.Invoke(data.saveName);
                return true;
            }
            catch (Exception ex) { OnSaveFailed?.Invoke(ex.Message); return false; }
        }
        private void Update()
        {
            if (!IsAutoSaveEnabled || GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame) return;
            autoSaveTimer += Time.deltaTime;
            if (autoSaveTimer >= autoSaveInterval)
            {
                autoSaveTimer = 0f;
                currentPlayTime += Mathf.RoundToInt(autoSaveInterval);
                AutoSaveGame();
            }
        }
    }
}
