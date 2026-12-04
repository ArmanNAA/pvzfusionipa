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
    public class AutoChessUI : MonoBehaviour
    {
        private static readonly Color PanelColor = new Color32(33, 43, 32, 235);
        private static readonly Color EmptyBenchColor = new Color32(181, 190, 165, 255);
        private const float ControlHeight = 88f;

        public static AutoChessUI Instance;
        [Header("信息显示")]
        public CardUI levelCard;
        public CardUI experienceCard;
        public CardUI healthCard;
        [Header("羁绊面板")]
        public Transform synergyPanel;
        public GameObject synergySlotPrefab;
        private readonly List<GameObject> synergySlots = new List<GameObject>();

        private EconomyManager economy;
        private ShopManager shop;
        private SynergyManager synergy;
        private GameObject hud;
        private CanvasGroup interactability;
        private TextMeshProUGUI status;
        private TextMeshProUGUI synergySummary;
        private Button reroll;
        private Button shopLock;
        private TextMeshProUGUI shopLockLabel;
        private Button upgrade;
        private Button sell;
        private Button merge;
        private Button startBattle;
        private TextMeshProUGUI roundLabel;
        private string roundText;
        private readonly Button[] offers = new Button[5];
        private readonly TextMeshProUGUI[] offerLabels = new TextMeshProUGUI[5];
        private readonly Image[] offerPortraits = new Image[5];
        private readonly Button[] bench = new Button[9];
        private readonly TextMeshProUGUI[] benchLabels = new TextMeshProUGUI[9];
        private readonly Plant[] benchPlants = new Plant[9];
        private readonly List<(Plant Plant, int Cost)> acquired = new List<(Plant, int)>();
        private Plant selected;
        private Plant worldDragPlant;
        private int worldDragPointer;
        private Vector2Int? worldTapCell;
        private Plant dockDragPlant;
        private int dockDragPointer;

        internal IReadOnlyList<(Plant Plant, int Cost)> OwnedPlants => acquired;
        internal static int StarRank(Plant plant) => Mathf.Clamp(plant.GetLevel() + 1, 1, 3);

        internal static bool Promote(Plant plant, int rank)
        {
            Vector3 scale = plant.transform.localScale;
            Vector3 feet = plant.shadow != null ? plant.shadow.transform.position : plant.transform.position;
            int previousLevel = plant.GetLevel();
            if (!plant.Upgrade(rank - 1, free: true)) return false;

            // Upgrade writes an absolute transform scale. Keep the prefab's authored
            // scale and feet so deployed projectile origins and hitboxes stay aligned.
            float multiplier = (1f + 0.08f * plant.GetLevel()) / (1f + 0.08f * previousLevel);
            plant.transform.localScale = new Vector3(scale.x * multiplier, scale.y * multiplier, scale.z);
            if (plant.shadow != null) plant.transform.position += feet - plant.shadow.transform.position;
            plant.startPos = plant.transform.position;
            return true;
        }

        public AutoChessUI() { }

        private void Awake()
        {
            Instance = this;
            if (Application.isPlaying) InitializeUI();
        }

        private void OnEnable()
        {
            RegisterEventListeners();
            UpdateAllUI();
        }

        private void Start()
        {
            RegisterEventListeners();
            UpdateAllUI();
            if (shop != null && shop.CurrentShopPlants.Count == 0) shop.RefreshShop();
        }

        private void InitializeUI()
        {
            hud = new GameObject("AutoChess shop", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            hud.transform.SetParent(transform, false);
            var canvas = hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 230;
            var scaler = hud.GetComponent<CanvasScaler>();
            IOSDisplayAdapter.ConfigureOverlayCanvas(scaler);
            var dockBacking = EvolutionCardPanel.MakeRect("Shop dock backing", hud.transform);
            dockBacking.anchorMin = Vector2.zero;
            dockBacking.anchorMax = Vector2.right;
            dockBacking.offsetMin = Vector2.zero;
            dockBacking.offsetMax = new Vector2(0f, 156f);
            var dockMatte = dockBacking.gameObject.AddComponent<Image>();
            var dockColor = PanelColor;
            dockColor.a = 1f;
            dockMatte.color = dockColor;
            dockMatte.raycastTarget = false;

            var safe = EvolutionCardPanel.MakeRect("Safe shop area", hud.transform);
            safe.anchorMin = Vector2.zero;
            safe.anchorMax = Vector2.one;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            UISafeAreaAdapter.Attach(safe.gameObject);

            var panel = EvolutionCardPanel.MakeRect("Shop controls", safe);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.offsetMin = panel.offsetMax = Vector2.zero;
            interactability = panel.gameObject.AddComponent<CanvasGroup>();
            var toolbar = EvolutionCardPanel.MakeRect("Shop toolbar", panel);
            toolbar.anchorMin = toolbar.anchorMax = toolbar.pivot = Vector2.zero;
            toolbar.anchoredPosition = new Vector2(24f, 128f);
            toolbar.sizeDelta = new Vector2(1812f, ControlHeight + 16f);
            AddPanelBackground(toolbar);
            var header = Place(toolbar, "Shop status", 16, 8, 616, ControlHeight);
            status = EvolutionCardPanel.MakeText(header, "", 28, Color.white, TextAlignmentOptions.MidlineLeft);
            status.enableWordWrapping = false;
            reroll = CreateControl(toolbar, "刷新商店", 646, 8, 180, Reroll, out _);
            upgrade = CreateControl(toolbar, "购买经验", 840, 8, 180, Upgrade, out _);
            sell = CreateControl(toolbar, "出售选中", 1034, 8, 180, Sell, out _);
            merge = CreateControl(toolbar, "合成升星", 1228, 8, 180, Merge, out _);
            startBattle = CreateControl(toolbar, "开战", 1422, 8, 180, StartBattle, out roundLabel);
            shopLock = CreateControl(toolbar, "锁定商店", 1616, 8, 180, ToggleShopLock, out shopLockLabel);

            // Keep the purchased world plants visible on the upper bench lane.
            // The HUD offers and owned tiles occupy separate groups in the bottom dock.
            var dock = EvolutionCardPanel.MakeRect("Shop and bench dock", panel);
            dock.anchorMin = dock.anchorMax = dock.pivot = Vector2.zero;
            dock.anchoredPosition = new Vector2(24, 16);
            dock.sizeDelta = new Vector2(1872, 104);
            AddPanelBackground(dock);
            for (int i = 0; i < offers.Length; i++)
            {
                int index = i;
                offers[i] = CreateControl(dock, $"Shop offer {i}", 14 + 174 * i, 8, 162, () => Buy(index), out offerLabels[i]);
                var portrait = Place(offers[i].transform, "Plant portrait", 6, 9, 66, 70);
                offerPortraits[i] = portrait.gameObject.AddComponent<Image>();
                offerPortraits[i].preserveAspect = true;
                offerPortraits[i].raycastTarget = false;
                offerPortraits[i].enabled = false;
                offerLabels[i].enableWordWrapping = true;
            }
            for (int i = 0; i < bench.Length; i++)
            {
                int index = i;
                bench[i] = CreateControl(dock, $"Acquired plant {i}", 912 + 105 * i, 8, 98, () => Select(index), out benchLabels[i]);
                benchLabels[i].fontSizeMax = 24;
                benchLabels[i].enableWordWrapping = true;
                var drag = bench[i].gameObject.AddComponent<EventTrigger>();
                var begin = new EventTrigger.Entry { eventID = EventTriggerType.BeginDrag };
                begin.callback.AddListener(data => BeginDockDrag(index, (PointerEventData)data));
                drag.triggers.Add(begin);
                var end = new EventTrigger.Entry { eventID = EventTriggerType.EndDrag };
                end.callback.AddListener(data => EndDockDrag((PointerEventData)data));
                drag.triggers.Add(end);
            }

            if (synergyPanel == null)
            {
                var summary = EvolutionCardPanel.MakeRect("Synergies", safe);
                summary.anchorMin = summary.anchorMax = summary.pivot = new Vector2(1, 1);
                summary.anchoredPosition = new Vector2(-24, -112);
                summary.sizeDelta = new Vector2(460, 160);
                synergyPanel = summary;
                synergySummary = EvolutionCardPanel.MakeText(summary, "", 27, Color.white,
                    TextAlignmentOptions.TopRight);
            }
        }

        private static void AddPanelBackground(RectTransform panel)
        {
            var backdrop = panel.gameObject.AddComponent<Image>();
            backdrop.color = PanelColor;
            backdrop.raycastTarget = false;
        }

        private static RectTransform Place(Transform panel, string name, float x, float y, float width, float height)
        {
            var rect = EvolutionCardPanel.MakeRect(name, panel);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static Button CreateControl(Transform panel, string name, float x, float y, float width,
            Action action, out TextMeshProUGUI label)
        {
            var rect = Place(panel, name, x, y, width, ControlHeight);
            var control = rect.gameObject.AddComponent<Button>();
            EvolutionCardPanel.StyleButton(control, name, action);
            label = control.GetComponentInChildren<TextMeshProUGUI>(true);
            label.enableWordWrapping = false;
            label.margin = new Vector4(5f, 4f, 5f, 4f);
            UISafeAreaAdapter.EnsureTouchTarget(control.targetGraphic);
            return control;
        }

        private bool CanUse => isActiveAndEnabled && !TouchSkillRouter.ModalOpen
            && (GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame
                || GameAPP.theGameStatus == (int)GameAPP.GameStatus.InInterlude)
            && Time.timeScale > 0f
            && (RoundManager.Instance == null || (!RoundManager.Instance.isGameOver
                && RoundManager.Instance.currentPhase == RoundPhase.Preparation));

        private void Update()
        {
            if (interactability == null) return;
            bool enabled = CanUse;
            interactability.interactable = enabled;
            interactability.blocksRaycasts = enabled;
            if (acquired.RemoveAll(entry => entry.Plant == null || !entry.Plant.gameObject.activeInHierarchy) > 0)
            {
                if (selected == null || !selected.gameObject.activeInHierarchy) selected = null;
                synergy?.RecalculateAllSynergies();
                UpdateShopUI(null);
            }
            RefreshRoundLabel();
            if (enabled) UpdateWorldPlacement();
            else CancelPlacement();
        }

        private void LateUpdate() => RefreshHudVisibility();

        private void RefreshHudVisibility()
        {
            if (hud == null) return;
            bool visible = !TouchSkillRouter.ModalOpen && GameAPP.theGameStatus != (int)GameAPP.GameStatus.Pause
                && RoundManager.Instance?.isGameOver != true;
            if (hud.activeSelf != visible) hud.SetActive(visible);
        }

        private void UpdateWorldPlacement()
        {
            if (M16WorldPointer.TouchCount > 1)
            {
                CancelPlacement();
                return;
            }

            if (worldDragPlant != null)
            {
                if (!M16WorldPointer.TryRead(worldDragPointer, out var drop, out var phase) || phase == TouchPhase.Canceled)
                    worldDragPlant = null;
                else if (phase == TouchPhase.Ended)
                {
                    var plant = worldDragPlant;
                    worldDragPlant = null;
                    if (M16WorldPointer.CanBeginOnLawn(worldDragPointer, drop)) TryDeploy(plant, drop, worldTapCell);
                }
                return;
            }

            if (dockDragPlant != null || !M16WorldPointer.TryGetPressedLawnPointer(out int id, out var point)
                || !TryGetCell(point, out int column, out int row))
                return;

            var hit = acquired.Find(entry => entry.Plant != null && entry.Plant.thePlantColumn == column
                && entry.Plant.thePlantRow == row).Plant;
            if (hit != null)
            {
                selected = hit;
                UpdateBench();
            }
            if (selected == null) return;
            worldDragPlant = selected;
            worldDragPointer = id;
            worldTapCell = hit == null ? new Vector2Int(column, row) : (Vector2Int?)null;
        }

        private void BeginDockDrag(int index, PointerEventData pointer)
        {
            if (!CanUse || M16WorldPointer.TouchCount > 1 || dockDragPlant != null
                || worldDragPlant != null || benchPlants[index] == null) return;
            selected = dockDragPlant = benchPlants[index];
            dockDragPointer = pointer.pointerId;
            UpdateBench();
        }

        private void EndDockDrag(PointerEventData pointer)
        {
            if (dockDragPlant == null || pointer.pointerId != dockDragPointer) return;
            var plant = dockDragPlant;
            dockDragPlant = null;
            bool canceled = M16WorldPointer.TryRead(pointer.pointerId, out _, out var phase) && phase == TouchPhase.Canceled;
            if (!canceled && CanUse && M16WorldPointer.TouchCount <= 1
                && M16WorldPointer.CanBeginOnLawn(pointer.pointerId, pointer.position))
                TryDeploy(plant, pointer.position);
        }

        private void CancelPlacement()
        {
            worldDragPlant = dockDragPlant = null;
            worldTapCell = null;
        }

        private void RefreshRoundLabel()
        {
            var round = RoundManager.Instance;
            string action = round?.currentPhase switch
            {
                RoundPhase.Battle => "战斗中",
                RoundPhase.Settlement => round.lastRoundWon ? "胜利" : "失利",
                _ => "开战"
            };
            string next = round != null ? $"第{round.currentRound}轮 {action}" : action;
            if (next == roundText) return;
            roundText = next;
            roundLabel.text = next;
        }

        private void Buy(int index)
        {
            if (CanUse && shop != null) shop.PurchasePlant(index);
        }

        internal void TrackOwnedPlant(Plant plant, int cost, bool select = true)
        {
            if (plant == null || acquired.Any(entry => entry.Plant == plant)) return;
            SetFieldActive(plant, plant.thePlantRow > 0);
            acquired.Add((plant, cost > 0 ? cost : 1));
            if (select) selected = plant;
            UpdateBench();
        }

        internal void ClearOwnedPlants()
        {
            selected = null;
            CancelPlacement();
            foreach (var entry in acquired)
                if (entry.Plant != null) entry.Plant.Die();
            acquired.Clear();
            UpdateShopUI(null);
        }

        private static void SetFieldActive(Plant plant, bool onField)
        {
            plant.enabled = onField;
            if (plant.TryGetComponent<Animator>(out var animator)) animator.enabled = onField;
        }

        private bool TryGetCell(Vector2 screen, out int column, out int row)
        {
            column = row = -1;
            var board = GetComponent<Board>();
            if (board == null || board != Board.Instance || board.boxType == null) return false;
            var layout = board.SceneLayout;
            return layout != null && M16WorldPointer.TryToWorld(Camera.main, screen, 0f, out Vector2 world)
                && layout.TryWorldToCell(world, out column, out row)
                && column < board.boxType.GetLength(0) && row < board.boxType.GetLength(1) && row < board.roadNum;
        }

        private void TryDeploy(Plant plant, Vector2 screen, Vector2Int? tapCell = null)
        {
            var board = GetComponent<Board>();
            if (board == null || board.createPlant == null || plant == null
                || plant.thePlantHealth <= 0 || !plant.gameObject.activeInHierarchy
                || !acquired.Exists(entry => entry.Plant == plant)
                || !TryGetCell(screen, out int column, out int row)
                || (tapCell.HasValue && (column != tapCell.Value.x || row != tapCell.Value.y))
                || (row == 0 && column >= bench.Length)
                || board.boxType[column, row] != 0 || board.IsPlantingBlocked(column, row, plant.thePlantType)
                || Lawnf.Get1x1Plants(column, row).Count != 0)
                return;
            if (row > 0 && plant.thePlantRow == 0 && economy != null &&
                acquired.Count(entry => entry.Plant != null && entry.Plant.thePlantRow > 0) >= economy.MaxPlantCount)
                return;

            if (board.createPlant.SetPlant(column, row, plant.thePlantType, plant.gameObject, isFreeSet: true) != null)
            {
                selected = plant;
                SetFieldActive(plant, row > 0);
                SynergyManager.Instance?.RecalculateAllSynergies();
                UpdateShopUI(null);
            }
        }

        private bool CanMerge()
        {
            if (selected == null || StarRank(selected) >= 3) return false;
            int type = selected.thePlantType, rank = StarRank(selected);
            return acquired.Count(entry => entry.Plant != null && entry.Plant.thePlantType == type
                && StarRank(entry.Plant) == rank) >= 3;
        }

        private void Merge()
        {
            if (!CanUse || !CanMerge()) return;
            int rank = StarRank(selected);
            var materials = acquired.Where(entry => entry.Plant != null && entry.Plant != selected
                && entry.Plant.thePlantType == selected.thePlantType && StarRank(entry.Plant) == rank).Take(2).ToArray();
            if (materials.Length != 2 || !Promote(selected, rank + 1)) return;

            foreach (var material in materials)
            {
                acquired.Remove(material);
                material.Plant.Die();
            }
            int survivor = acquired.FindIndex(entry => entry.Plant == selected);
            acquired[survivor] = (selected, acquired[survivor].Cost + materials.Sum(entry => entry.Cost));
            SynergyManager.Instance?.RecalculateAllSynergies();
            UpdateShopUI(null);
        }

        private void StartBattle()
        {
            if (CanUse) RoundManager.Instance?.ChangeStatus(RoundPhase.Battle);
        }

        private void Reroll()
        {
            if (CanUse && shop != null) shop.RerollShop();
        }

        private void ToggleShopLock()
        {
            if (!CanUse || shop == null) return;
            shop.IsShopLocked = !shop.IsShopLocked;
        }

        private void Upgrade()
        {
            if (CanUse && shop != null) shop.BuyExperience();
        }

        private void Select(int index)
        {
            if (!CanUse || benchPlants[index] == null) return;
            selected = benchPlants[index];
            UpdateBench();
        }

        private void Sell()
        {
            if (!CanUse || selected == null || economy == null) return;
            int index = acquired.FindIndex(entry => entry.Plant == selected);
            if (index < 0) return;
            var entry = acquired[index];
            acquired.RemoveAt(index);
            selected = null;
            entry.Plant.Die();
            economy.SellPlant(entry.Cost);
            if (synergy != null) synergy.RecalculateAllSynergies();
            UpdateShopUI(null);
        }

        private void OnDisable()
        {
            CancelPlacement();
            UnregisterEventListeners();
            if (hud != null) hud.SetActive(false);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) CancelPlacement();
        }

        private void OnDestroy()
        {
            UnregisterEventListeners();
            if (hud != null) Destroy(hud);
            if (Instance == this) Instance = null;
        }

        private void RegisterEventListeners()
        {
            RefreshHudVisibility();
            var currentEconomy = EconomyManager.Instance;
            var currentShop = ShopManager.Instance;
            var currentSynergy = SynergyManager.Instance;
            if (economy == currentEconomy && shop == currentShop && synergy == currentSynergy) return;
            UnregisterEventListeners();
            economy = currentEconomy;
            shop = currentShop;
            synergy = currentSynergy;
            if (economy != null)
            {
                economy.OnExpChanged += UpdateExpUI;
                economy.OnHealthChanged += UpdateHealthUI;
                economy.OnLevelChanged += UpdateLevelUI;
                economy.OnGoldChanged += UpdateGold;
            }
            if (shop != null) shop.OnShopRefreshed += UpdateShopUI;
            if (synergy != null) synergy.OnAllSynergiesRefreshed += UpdateSynergyUI;
        }

        private void UnregisterEventListeners()
        {
            if (economy != null)
            {
                economy.OnExpChanged -= UpdateExpUI;
                economy.OnHealthChanged -= UpdateHealthUI;
                economy.OnLevelChanged -= UpdateLevelUI;
                economy.OnGoldChanged -= UpdateGold;
            }
            if (shop != null) shop.OnShopRefreshed -= UpdateShopUI;
            if (synergy != null) synergy.OnAllSynergiesRefreshed -= UpdateSynergyUI;
            economy = null;
            shop = null;
            synergy = null;
        }

        private void UpdateAllUI()
        {
            if (economy != null)
            {
                UpdateLevelUI(economy.CurrentLevel);
                UpdateExpUI(economy.CurrentExp, economy.ExpToNextLevel);
                UpdateHealthUI(economy.CurrentHealth, 100);
            }
            UpdateShopUI(null);
            UpdateSynergyUI();
        }

        private void UpdateExpUI(int currentExp, int requiredExp)
        {
            SetCardText(experienceCard, $"{currentExp}/{requiredExp}");
            UpdateHeader();
        }

        private void UpdateHealthUI(int currentHealth, int maxHealth)
        {
            SetCardText(healthCard, $"{currentHealth}/{maxHealth}");
            UpdateHeader();
        }

        private void UpdateLevelUI(int level)
        {
            SetCardText(levelCard, $"Lv.{level}");
            UpdateHeader();
        }

        private static void SetCardText(CardUI card, string text)
        {
            if (card == null) return;
            var label = card.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = text;
        }

        private void UpdateGold(int _) => UpdateShopUI(null);

        private void UpdateHeader()
        {
            if (status == null || economy == null) return;
            status.text = $"金币 {economy.CurrentGold}    等级 {economy.CurrentLevel}    经验 {economy.CurrentExp}/{economy.ExpToNextLevel}    生命 {economy.CurrentHealth}";
            upgrade.interactable = economy.CurrentGold >= economy.ExpCost && economy.CurrentLevel < EconomyManager.maxLevel;
            reroll.interactable = shop != null && shop.CanReroll;
            shopLock.interactable = shop != null;
            shopLockLabel.text = shop != null && shop.IsShopLocked ? "解锁商店" : "锁定商店";
        }

        private void UpdateShopUI(List<PlantData> plants)
        {
            if (hud == null) return;
            IReadOnlyList<PlantData> current = plants ?? shop?.CurrentShopPlants;
            int gold = economy?.CurrentGold ?? 0;
            bool canBuy = shop != null && shop.FreeBenchColumn() >= 0;
            for (int i = 0; i < offers.Length; i++)
            {
                var item = current != null && i < current.Count ? current[i] : null;
                offers[i].interactable = item != null && canBuy && economy != null && gold >= item.Cost;
                var image = offerPortraits[i];
                image.sprite = item != null ? Round17MenuBindings.GetPlantPortrait((int)item.PlantType) : null;
                image.enabled = image.sprite != null;
                string plantName = item != null ? AlmanacMgr.GetPlantName((int)item.PlantType) : string.Empty;
                if (string.IsNullOrEmpty(plantName) && item != null) plantName = item.Title;
                var label = offerLabels[i];
                label.rectTransform.offsetMin = new Vector2(image.enabled ? 74f : 10f, 4f);
                label.text = item != null ? $"{plantName}\n{item.Cost}" : "空";
            }
            UpdateBench();
            UpdateHeader();
        }

        private void UpdateBench()
        {
            if (hud == null) return;
            Array.Clear(benchPlants, 0, benchPlants.Length);
            int occupied = 0;
            foreach (var entry in acquired)
                if (entry.Plant != null && entry.Plant.thePlantRow == 0 && occupied < benchPlants.Length)
                    benchPlants[occupied++] = entry.Plant;
            for (int i = 0; i < bench.Length; i++)
            {
                var plant = benchPlants[i];
                bool hasPlant = plant != null;
                var tile = bench[i];
                tile.interactable = hasPlant;
                tile.targetGraphic.raycastTarget = hasPlant;
                if (!hasPlant)
                {
                    tile.targetGraphic.color = EmptyBenchColor;
                    benchLabels[i].text = "-";
                    continue;
                }
                bool active = plant == selected;
                tile.targetGraphic.color = active ? new Color(0.5f, 0.85f, 0.63f) : Color.white;
                string caption = AlmanacMgr.GetPlantName(plant.thePlantType);
                benchLabels[i].text = StarRank(plant) > 1 ? $"{caption}\n{StarRank(plant)}星" : caption;
            }
            sell.interactable = selected != null && economy != null;
            merge.interactable = CanMerge();
            startBattle.interactable = acquired.Any(entry => entry.Plant != null && entry.Plant.thePlantRow > 0);
        }

        private void UpdateSynergyUI()
        {
            if (synergyPanel == null || synergy == null) return;
            foreach (var slot in synergySlots)
                if (slot != null) Destroy(slot);
            synergySlots.Clear();
            if (synergySummary != null)
            {
                const string header = "羁绊";
                string active = synergy.GetSynergyInfo().Trim();
                synergySummary.text = active.Length > 0 ? $"{header}\n{active}" : $"{header}：暂无激活";
                return;
            }
            if (synergySlotPrefab == null) return;
            foreach (var item in synergy.GetActiveSynergiesInfo())
            {
                var slot = Instantiate(synergySlotPrefab, synergyPanel);
                var label = slot.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null) label.text = $"{item.Item1} ({item.Item2}) Lv.{item.Item3}";
                synergySlots.Add(slot);
            }
        }
    }
}
