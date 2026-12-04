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
    public class ShopManager : MonoBehaviour
    {
        private const int shopSize = 5;
        private const int refreshCost = 2;
        private const int maxRerollsPerRound = 999;
        private List<PlantData> currentShopPlants = new List<PlantData>();
        private int rerollCountThisRound;
        private bool isShopLocked;
        private Dictionary<int, List<PlantData>> plantPoolsByCost = new Dictionary<int, List<PlantData>>();

        public event Action<List<PlantData>> OnShopRefreshed;
        public IReadOnlyList<PlantData> CurrentShopPlants => currentShopPlants;
        public int ExpCost => EconomyManager.Instance != null ? EconomyManager.Instance.ExpCost : 4;
        public static ShopManager Instance { get; private set; }
        public bool IsShopLocked
        {
            get => isShopLocked;
            set
            {
                if (isShopLocked == value) return;
                isShopLocked = value;
                OnShopRefreshed?.Invoke(currentShopPlants);
            }
        }
        public int RefreshCost => refreshCost;
        public int RerollCountThisRound => rerollCountThisRound;
        public int ShopSize => shopSize;

        public ShopManager()
        {
        }
        private void AddPlantToPool(PlantData plant)
        {
            if (plant == null) return;
            int cost = Mathf.Clamp(plant.Cost, 1, 5);
            if (!plantPoolsByCost.TryGetValue(cost, out var list))
            {
                list = new List<PlantData>();
                plantPoolsByCost[cost] = list;
            }
            if (!list.Contains(plant)) list.Add(plant);
        }
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            InitializePlantPools();
        }
        public bool BuyExperience()
        {
            return EconomyManager.Instance != null && EconomyManager.Instance.BuyExp();
        }
        private PlantData GenerateRandomPlant(int playerLevel)
        {
            InitializePlantPools();
            var probs = GetCostProbabilities(playerLevel);
            int tier = SelectCostByProbability(probs);
            for (int offset = 0; offset <= 4; offset++)
            {
                int tryTier = Mathf.Clamp(tier - offset, 1, 5);
                if (plantPoolsByCost.TryGetValue(tryTier, out var pool) && pool.Count > 0)
                    return pool[UnityEngine.Random.Range(0, pool.Count)];
            }
            foreach (var kv in plantPoolsByCost)
                if (kv.Value.Count > 0) return kv.Value[UnityEngine.Random.Range(0, kv.Value.Count)];
            return null;
        }
        private Dictionary<int, float> GetCostProbabilities(int playerLevel)
        {
            return playerLevel switch
            {
                <= 3 => new Dictionary<int, float> { { 1, 1.00f } },
                4 => new Dictionary<int, float> { { 1, 0.65f }, { 2, 0.25f }, { 3, 0.10f } },
                5 => new Dictionary<int, float> { { 1, 0.45f }, { 2, 0.33f }, { 3, 0.20f }, { 4, 0.02f } },
                6 => new Dictionary<int, float> { { 1, 0.30f }, { 2, 0.40f }, { 3, 0.25f }, { 4, 0.05f } },
                7 => new Dictionary<int, float> { { 1, 0.19f }, { 2, 0.30f }, { 3, 0.40f }, { 4, 0.10f }, { 5, 0.01f } },
                8 => new Dictionary<int, float> { { 1, 0.18f }, { 2, 0.25f }, { 3, 0.32f }, { 4, 0.22f }, { 5, 0.03f } },
                9 => new Dictionary<int, float> { { 1, 0.15f }, { 2, 0.20f }, { 3, 0.25f }, { 4, 0.30f }, { 5, 0.10f } },
                _ => new Dictionary<int, float> { { 1, 0.05f }, { 2, 0.10f }, { 3, 0.20f }, { 4, 0.40f }, { 5, 0.25f } },
            };
        }
        public string GetProbabilityDistribution()
        {
            int level = EconomyManager.Instance != null ? EconomyManager.Instance.CurrentLevel : 3;
            var probs = GetCostProbabilities(level);
            string text = string.Format("等级{0}植物分布:\n", level);
            if (probs == null) return text;
            for (int cost = 1; cost <= 5; cost++)
            {
                if (probs.TryGetValue(cost, out float p) && p > 0f)
                {
                    text += string.Format("{0}费: {1:F0}%  ", cost, p * 100f);
                }
            }
            return text;
        }
                                        private void InitializePlantPools()
        {
            if (plantPoolsByCost == null) plantPoolsByCost = new Dictionary<int, List<PlantData>>();
            if (plantPoolsByCost.Count > 0) return;
            LoadAllPlantsFromCode();
            Debug.Log($"[ShopManager] Initialized {plantPoolsByCost.Count} cost tiers.");
        }
        private void InitializeShop()
        {
            InitializePlantPools();
            RefreshShopInternal(false);
        }
        private void LoadAllPlantsFromCode()
        {
            foreach (var plant in AutoChessCatalogPlants.CreateAll60())
                AddPlantToPool(plant);
        }
        public void OnRoundStart()
        {
            rerollCountThisRound = 0;
            if (isShopLocked) OnShopRefreshed?.Invoke(currentShopPlants);
            else RefreshShopInternal(false);
        }

        internal PlantData FindPlant(PlantType type)
        {
            foreach (var pool in plantPoolsByCost.Values)
                foreach (var plant in pool)
                    if (plant.PlantType == type) return plant;
            return null;
        }

        internal void RestoreCheckpoint(IReadOnlyList<string> offers, bool locked, int rerolls)
        {
            isShopLocked = locked;
            rerollCountThisRound = Mathf.Clamp(rerolls, 0, maxRerollsPerRound);
            if (offers == null || offers.Count != shopSize)
            {
                RefreshShopInternal(false);
                return;
            }

            currentShopPlants.Clear();
            foreach (string offer in offers)
                currentShopPlants.Add(Enum.TryParse<PlantType>(offer, out var type) ? FindPlant(type) : null);
            OnShopRefreshed?.Invoke(currentShopPlants);
        }

        internal int FreeBenchColumn()
        {
            var board = GetComponent<Board>();
            if (board == null || board != Board.Instance || board.createPlant == null) return -1;
            int columns = Mathf.Min(9, board.SceneLayout?.Columns ?? board.boxType.GetLength(0));
            for (int column = 0; column < columns; column++)
                if (Lawnf.Get1x1Plants(column, 0).Count == 0) return column;
            return -1;
        }

        public PlantData PurchasePlant(int shopIndex)
        {
            if (RoundManager.Instance != null && (RoundManager.Instance.isGameOver
                || RoundManager.Instance.currentPhase != RoundPhase.Preparation)) return null;
            if (shopIndex < 0 || shopIndex >= currentShopPlants.Count) return null;
            var picked = currentShopPlants[shopIndex];
            if (picked == null) return null;
            var board = GetComponent<Board>();
            int column = -1;
            if (board != null)
            {
                column = FreeBenchColumn();
                if (column < 0) return null;
            }

            int cost = Mathf.Max(1, picked.Cost);
            var economy = EconomyManager.Instance;
            if (economy != null && !economy.SpendGold(cost)) return null;
            if (board != null)
            {
                var actor = board.createPlant.SetPlant(column, 0, (int)picked.PlantType, isFreeSet: true);
                if (actor == null || !actor.TryGetComponent<Plant>(out var placed))
                {
                    economy?.EarnGold(cost);
                    return null;
                }
                GetComponent<AutoChessUI>()?.TrackOwnedPlant(placed, cost);
            }
            currentShopPlants[shopIndex] = null;
            SynergyManager.Instance?.RecalculateAllSynergies();
            OnShopRefreshed?.Invoke(currentShopPlants);
            return picked;
        }
        public void RefreshShop()
        {
            RefreshShopInternal(false);
        }
        private void RefreshShopInternal(bool isPaid)
        {
            if (isPaid)
            {
                if (rerollCountThisRound >= maxRerollsPerRound) return;
                if (EconomyManager.Instance != null && !EconomyManager.Instance.SpendGold(refreshCost)) return;
                rerollCountThisRound++;
            }
            int lvl = EconomyManager.Instance != null ? EconomyManager.Instance.CurrentLevel : 3;
            currentShopPlants.Clear();
            for (int i = 0; i < shopSize; i++)
                currentShopPlants.Add(GenerateRandomPlant(lvl));
            OnShopRefreshed?.Invoke(currentShopPlants);
        }
        internal bool CanReroll => rerollCountThisRound < maxRerollsPerRound
            && (EconomyManager.Instance == null || EconomyManager.Instance.CurrentGold >= refreshCost);

        public bool RerollShop()
        {
            if (!CanReroll) return false;
            int before = rerollCountThisRound;
            RefreshShopInternal(true);
            return rerollCountThisRound > before;
        }
        private int SelectCostByProbability(Dictionary<int, float> probabilities)
        {
            if (probabilities == null || probabilities.Count == 0) return 1;
            float roll = UnityEngine.Random.value;
            float acc = 0f;
            foreach (var kv in probabilities)
            {
                acc += kv.Value;
                if (roll <= acc) return kv.Key;
            }
            return 1;
        }
    }
}
