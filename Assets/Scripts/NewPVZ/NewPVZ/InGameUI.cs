using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NewPVZ.Game.BoardInput;
using NewPVZ.GameLevel;

namespace NewPVZ
{
    public class InGameUI : BaseMenu
    {
        public class CardDisplay
        {
            public Transform container;
            public List<Card> cards = new List<Card>();
            public bool Free => cards == null || cards.Count == 0;
        }

        private const float slowSpeed = 0.2f;
        private const float StartX = -420f;
        private const float Offset = 1009f;
        private const float moveSpeed = 80f;
        private const float leftmostX = -486f;
        private const float cardsInterval = 108f;
        private const float Y = 0f;
        private const float cardCount = 10f;
        private const float CreatePosition = 594f;
        private const int hudTransitionMilliseconds = 500;
        private const int readySetPlantTimeoutMilliseconds = 3000;

        private static readonly int showSeedBankTrigger = Animator.StringToHash("showSeedBank");
        private static readonly int hideSeedBankTrigger = Animator.StringToHash("hideSeedBank");
        private static readonly int showBottomTrigger = Animator.StringToHash("showBottom");
        private static readonly int hideBottomTrigger = Animator.StringToHash("hideBottom");
        private static readonly int hugeWaveTrigger = Animator.StringToHash("hugeWave");
        private static readonly int finalWaveTrigger = Animator.StringToHash("finalWave");
        private static readonly int readySetPlantTrigger = Animator.StringToHash("readySetPlant");

        [Header("传送带")]
        public GameObject ConveyBelt;
        private readonly List<Card> cardsOnConveyBelt = new List<Card>();
        public List<PlantType> beltPlantPool = new List<PlantType>();
        public RectTransform cardRect;
        public RectTransform movingBelt;
        public float beltInterval = 4f;
        private float beltTimer;

        [Header("按钮")]
        public TheButton mainMenu;
        public TheButton startGame;
        [SerializeField] private TheButton plantHealthToggle;
        [SerializeField] private TheButton zombieHealthToggle;

        [Header("预制体")]
        public Card cardPrefab;
        public GameObject CardSilhouette;

        [Header("卡牌layout")]
        [SerializeField] private RectTransform seedBankBackground;
        [Min(0f)]
        [SerializeField] private float seedBankRightPadding = 20f;
        public RectTransform cardLayout_seedBank;
        public RectTransform cardLayout_seedChooser;
        public RectTransform movingCardContainer;
        public GameObject seedChooser;

        [Header("融合快捷栏")]
        [SerializeField] private bool enableFusionShortcuts = true;
        [SerializeField] private FusionShortcutBar fusionShortcutBarPrefab;
        private FusionShortcutBar fusionShortcutBar;

        [Header("阳光")]
        public RectTransform sunPos;
        public TextMeshProUGUI sunText;
        private Canvas sunCanvas;

        [Header("关卡进度")]
        public LevelProgress levelProgress;
        [SerializeField] private TextMeshProUGUI openingLevelName;
        [SerializeField] private TextMeshProUGUI battleLevelName;

        [Header("工具栏")]
        public RectTransform toolContainer;
        public GameObject ShovelBank;
        public GameObject GloveBank;
        public GameObject FertizerBank;
        private Shovel shovelTool;
        private Glove gloveTool;
        private Fertilizer fertilizerTool;
        private bool battleToolsReady;

        [Header("运行时引用")]
        public Board board;
        [Min(1)]
        public int size_of_seedBank = 10;
        public List<CardDisplay> seedBankCards = new List<CardDisplay>();
        public List<CardDisplay> seedChooserCards = new List<CardDisplay>();
        private Animator anim;

        [Header("速度设置按钮")]
        public TheButton speed1;
        public TheButton speed2;
        public TheButton speed3;
        public TheButton slowTrigger;
        private bool slowing;
        private bool selectOver;

        [Header("已解锁融合")]
        [SerializeField] private ScrollRect fusionList;
        [SerializeField] private TextMeshProUGUI noCardFusions;
        [SerializeField] private RectTransform fusionTooltip;
        [SerializeField] private TextMeshProUGUI fusionTooltipName;
        [SerializeField] private TextMeshProUGUI fusionTooltipMaterials;
        private readonly List<FusionRecipeDisplay> fusionItems = new List<FusionRecipeDisplay>();
        private Card hoveredCard;
        private FusionRecipeDisplay hoveredFusion;
        private float fusionTooltipHeight;
        private float fusionMaterialsHeight;

        [Header("关卡提示")]
        public Canvas waveNoticeCanvas;
        public Image hugeWaveNotice;
        public Image finalWaveNotice;
        public Image readySetPlantNotice;
        private UniTaskCompletionSource readySetPlantCompletion;
        private GameObject zombiePreviewRoot;
        private int currentSpeed = 1;

        private bool SelectingFusions =>
            !selectOver && board != null && board.theStatus == BoardStatus.Selecting &&
            seedChooser != null && seedChooser.activeInHierarchy && UIManager.Instance?.Current == this;

        protected override void Awake()
        {
            base.Awake();
            anim = GetComponent<Animator>();
            if (fusionTooltip != null)
                fusionTooltipHeight = fusionTooltip.rect.height;
            if (fusionTooltipMaterials != null)
                fusionMaterialsHeight = fusionTooltipMaterials.rectTransform.rect.height;
            if (fusionList != null)
                fusionList.onValueChanged.AddListener(_ => HideFusionDetails());
        }

        private void Start()
        {
            if (board == null) board = Board.Instance;
            if (sunPos != null)
                sunCanvas = sunPos.GetComponentInParent<Canvas>()?.rootCanvas;

            if (ShovelBank != null) shovelTool = ShovelBank.GetComponentInChildren<Shovel>(true);
            if (GloveBank != null) gloveTool = GloveBank.GetComponentInChildren<Glove>(true);
            if (FertizerBank != null) fertilizerTool = FertizerBank.GetComponentInChildren<Fertilizer>(true);

            HideWaveNotices();
            InitSeedBank();

            DaytimeProgress progress = LevelManager.Instance?.Progress;
            PlantType[] plants = Lawnf.GetEnumValues<PlantType>();
            for (int i = 0; i < plants.Length; i++)
            {
                PlantType pt = plants[i];
                if (progress == null || progress.IsBaseUnlocked(pt))
                {
                    if (EntityManager.Instance != null && EntityManager.Instance.HasPlantDefinition(pt) && !PlantPlacementRules.IsFusionPlant(pt))
                        CreateCardInSeedChooser(pt);
                }
            }

            if (board != null && board.levelData != null && board.levelData.isZombieMode)
            {
                ZombieType[] zombies = Lawnf.GetEnumValues<ZombieType>();
                for (int i = 0; i < zombies.Length; i++)
                    CreateCardInSeedChooser(zombies[i]);
            }

            RefreshSun(board != null ? board.theSun : 50);
        }

        public override void BindingButtons()
        {
            base.BindingButtons();
            if (mainMenu != null)
                mainMenu.onClick.AddListener(() => board?.Pause());
            if (startGame != null)
                startGame.onClick.AddListener(() => selectOver = true);

            InitSpeedButtons();
            if (slowTrigger != null)
                slowTrigger.onClick.AddListener(SlowTrigger);
            BindPlantHealthToggle();
        }

        private void BindPlantHealthToggle()
        {
            if (plantHealthToggle == null)
            {
                Transform parent = slowTrigger != null ? slowTrigger.transform.parent : transform;
                var control = new GameObject("PlantHealthToggle", typeof(RectTransform), typeof(Image), typeof(TheButton));
                control.layer = gameObject.layer;
                control.transform.SetParent(parent, false);
                var rect = (RectTransform)control.transform;
                rect.sizeDelta = new Vector2(160f, 72f);
                control.GetComponent<Image>().color = new Color(0.15f, 0.24f, 0.17f, 0.9f);

                var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelObject.layer = control.layer;
                labelObject.transform.SetParent(rect, false);
                var label = labelObject.GetComponent<TextMeshProUGUI>();
                if (sunText != null) label.font = sunText.font;
                label.text = "植物血量";
                label.fontSize = 25f;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;

                plantHealthToggle = control.GetComponent<TheButton>();
                control.SetActive(battleToolsReady);
            }

            var layout = plantHealthToggle.GetComponent<LayoutElement>() ?? plantHealthToggle.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            var toggleRect = (RectTransform)plantHealthToggle.transform;
            toggleRect.anchorMin = toggleRect.anchorMax = toggleRect.pivot = Vector2.zero;
            toggleRect.anchoredPosition = new Vector2(28f, 100f);

            var click = plantHealthToggle.onClick ??= new UnityEvent();
            bool hasPersistent = false;
            for (int i = 0; i < click.GetPersistentEventCount(); i++)
            {
                if (click.GetPersistentTarget(i) is Board
                    && click.GetPersistentMethodName(i) == nameof(Board.ShowPlantHealth)
                    && click.GetPersistentListenerState(i) != UnityEventCallState.Off)
                {
                    hasPersistent = true;
                    break;
                }
            }
            if (!hasPersistent)
            {
                click.RemoveListener(TogglePlantHealth);
                click.AddListener(TogglePlantHealth);
            }

            BindZombieHealthToggle();
        }

        private void BindZombieHealthToggle()
        {
            if (zombieHealthToggle == null)
            {
                Transform parent = slowTrigger != null ? slowTrigger.transform.parent : transform;
                var control = new GameObject("ZombieHealthToggle", typeof(RectTransform), typeof(Image), typeof(TheButton));
                control.layer = gameObject.layer;
                control.transform.SetParent(parent, false);
                var rect = (RectTransform)control.transform;
                rect.sizeDelta = new Vector2(160f, 72f);
                control.GetComponent<Image>().color = new Color(0.28f, 0.16f, 0.16f, 0.9f);

                var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelObject.layer = control.layer;
                labelObject.transform.SetParent(rect, false);
                var label = labelObject.GetComponent<TextMeshProUGUI>();
                if (sunText != null) label.font = sunText.font;
                label.text = "僵尸血量";
                label.fontSize = 25f;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;

                zombieHealthToggle = control.GetComponent<TheButton>();
                control.SetActive(battleToolsReady);
            }

            var layout = zombieHealthToggle.GetComponent<LayoutElement>() ?? zombieHealthToggle.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            var toggleRect = (RectTransform)zombieHealthToggle.transform;
            toggleRect.anchorMin = toggleRect.anchorMax = toggleRect.pivot = Vector2.zero;
            toggleRect.anchoredPosition = new Vector2(200f, 100f);

            var click = zombieHealthToggle.onClick ??= new UnityEvent();
            click.RemoveListener(ToggleZombieHealth);
            click.AddListener(ToggleZombieHealth);
        }

        private void TogglePlantHealth()
        {
            if (Interactable && board != null && board.theStatus == BoardStatus.InGame)
                board.ShowPlantHealth();
        }

        private void ToggleZombieHealth()
        {
            if (Interactable && board != null && board.theStatus == BoardStatus.InGame)
                board.ShowZombieHealth();
        }

        private void InitSpeedButtons()
        {
            if (speed1 != null) speed1.onClick.AddListener(() => SetGameSpeed(speed1, 1));
            if (speed2 != null) speed2.onClick.AddListener(() => SetGameSpeed(speed2, 2));
            if (speed3 != null) speed3.onClick.AddListener(() => SetGameSpeed(speed3, 3));

            int savedSpeed = GameAPP.config != null ? Mathf.Clamp(GameAPP.config.gameSpeed, 1, 3) : 1;
            TheButton initial = savedSpeed == 3 ? speed3 : (savedSpeed == 2 ? speed2 : speed1);
            SetGameSpeed(initial, savedSpeed);
        }

        private void SetGameSpeed(TheButton button, int value)
        {
            currentSpeed = Mathf.Clamp(value, 1, 3);
            SetSpeedButtonAlpha(speed1, 0.5f);
            SetSpeedButtonAlpha(speed2, 0.5f);
            SetSpeedButtonAlpha(speed3, 0.5f);
            SetSpeedButtonAlpha(button, 1f);

            if (GameAPP.config != null)
                GameAPP.config.gameSpeed = currentSpeed;
            LevelManager.Instance?.Progress?.SaveGameConfig();

            ApplyCurrentSpeed();
        }

        internal void ApplyCurrentSpeed()
        {
            if (board != null && board.theStatus == BoardStatus.InGame)
                board.SetTime(slowing ? slowSpeed : currentSpeed);
        }

        private void SlowTrigger()
        {
            slowing = !slowing;
            ApplyCurrentSpeed();
        }

        private static void SetSpeedButtonAlpha(TheButton btn, float alpha)
        {
            if (btn == null) return;
            Graphic g = btn.GetComponentInChildren<Graphic>();
            if (g != null)
            {
                Color c = g.color;
                c.a = alpha;
                g.color = c;
            }
        }

        private void InitSeedBank()
        {
            if (CardSilhouette == null || cardLayout_seedBank == null) return;
            seedBankCards.Clear();
            for (int i = 0; i < size_of_seedBank; i++)
            {
                GameObject slot = Instantiate(CardSilhouette, cardLayout_seedBank);
                slot.SetActive(true);
                seedBankCards.Add(new CardDisplay { container = slot.transform });
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(cardLayout_seedBank);
            if (seedBankBackground != null)
            {
                float width = cardLayout_seedBank.rect.width + seedBankRightPadding;
                seedBankBackground.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(seedBankBackground.rect.width, width));
            }
        }

        public void CreateCardInSeedChooser(PlantType plantType)
        {
            if (cardPrefab == null || cardLayout_seedChooser == null) return;
            Card placeholder = Instantiate(cardPrefab, cardLayout_seedChooser);
            placeholder.thePlantType = plantType;
            placeholder.zombieCard = false;
            BindSeedChooserCard(placeholder, CreateCard(plantType));
        }

        public void CreateCardInSeedChooser(ZombieType zombieType)
        {
            if (cardPrefab == null || cardLayout_seedChooser == null) return;
            Card placeholder = Instantiate(cardPrefab, cardLayout_seedChooser);
            placeholder.theZombieType = zombieType;
            placeholder.zombieCard = true;
            BindSeedChooserCard(placeholder, CreateCard(zombieType));
        }

        private void BindSeedChooserCard(Card placeholder, Card card)
        {
            placeholder.RefreshIcon();
            placeholder.enabled = false;
            if (placeholder.interactMask != null) placeholder.interactMask.gameObject.SetActive(true);
            if (placeholder.cdMask != null) placeholder.cdMask.fillAmount = 1f;
            if (placeholder.costText != null) placeholder.costText.gameObject.SetActive(false);

            card.parentInSeedChooser = placeholder.transform;
            card.transform.SetParent(placeholder.transform, false);
            card.transform.localPosition = Vector3.zero;
            card.theStatus = CardStatus.InSeedChooser;
            placeholder.gameObject.AddComponent<SeedChooserPlaceholder>().Bind(card);
            seedChooserCards.Add(new CardDisplay { container = placeholder.transform, cards = new List<Card> { card } });
        }

        private Card CreateCard(PlantType plantType)
        {
            if (cardPrefab == null) return null;
            Card card = Instantiate(cardPrefab, transform);
            card.zombieCard = false;
            card.thePlantType = plantType;
            card.inGameUI = this;
            card.board = board;
            card.RefreshCostAndCD();
            card.RefreshDisplay();
            return card;
        }

        private Card CreateCard(ZombieType zombieType)
        {
            if (cardPrefab == null) return null;
            Card card = Instantiate(cardPrefab, transform);
            card.zombieCard = true;
            card.theZombieType = zombieType;
            card.inGameUI = this;
            card.board = board;
            card.RefreshCostAndCD();
            card.RefreshDisplay();
            return card;
        }

        private Card CreateCardOnConveyBelt(PlantType plantType)
        {
            if (cardRect == null) return null;
            Card card = CreateCard(plantType);
            if (card == null) return null;
            card.transform.SetParent(cardRect, false);
            card.theStatus = CardStatus.OnConveyor;
            if (card.transform is RectTransform rt)
                rt.anchoredPosition = new Vector2(CreatePosition, Y);
            card.RefreshCostAndCD();
            card.RefreshDisplay();
            cardsOnConveyBelt.Add(card);
            return card;
        }

        public bool MoveCardToSeedBank(Card card)
        {
            if (card == null) return false;
            CardDisplay free = seedBankCards.FirstOrDefault(d => d.Free);
            if (free == null || free.container == null) return false;

            card.theStatus = CardStatus.InSeedBank;
            card.transform.SetParent(free.container, false);
            card.transform.localPosition = Vector3.zero;
            free.cards.Add(card);
            card.RefreshDisplay();
            return true;
        }

        public bool MoveCardToSeedChooser(Card card)
        {
            if (card == null || card.parentInSeedChooser == null) return false;
            CardDisplay slot = seedBankCards.FirstOrDefault(d => d.cards != null && d.cards.Contains(card));
            slot?.cards.Remove(card);

            card.theStatus = CardStatus.InSeedChooser;
            card.transform.SetParent(card.parentInSeedChooser, false);
            card.transform.localPosition = Vector3.zero;
            card.RefreshDisplay();
            return true;
        }

        public void OnCardUsedInConveyBelt(Card card)
        {
            if (card == null) return;
            if (cardsOnConveyBelt.Remove(card))
                Destroy(card.gameObject);
        }

        public async UniTask SeletingCards()
        {
            selectOver = false;
            var showing = ShowBottom();
            InitUnlockedFusions();
            var token = this.GetCancellationTokenOnDestroy();
            await showing;
            await UniTask.WaitUntil(() => selectOver, cancellationToken: token);
            ClearFusionHover();
            await HideBottom();
        }

        public UniTask ShowSeedBank() => AnimateHud(showSeedBankTrigger);

        public UniTask HideSeedBank() => AnimateHud(hideSeedBankTrigger);

        public async UniTask ShowBottom()
        {
            if (seedChooser == null || seedChooser.activeSelf || selectOver ||
                board?.levelData?.DisableSelectCard == true) return;

            seedChooser.SetActive(true);
            await AnimateHud(showBottomTrigger);
        }

        public async UniTask HideBottom()
        {
            if (seedChooser == null || !seedChooser.activeSelf) return;
            await AnimateHud(hideBottomTrigger);
            if (seedChooser != null) seedChooser.SetActive(false);
        }

        private bool TryTrigger(int trigger)
        {
            if (anim == null || !anim.isActiveAndEnabled || anim.runtimeAnimatorController == null)
                return false;
            anim.SetTrigger(trigger);
            return true;
        }

        private async UniTask AnimateHud(int trigger)
        {
            if (TryTrigger(trigger))
                await UniTask.Delay(hudTransitionMilliseconds, cancellationToken: this.GetCancellationTokenOnDestroy())
                    .SuppressCancellationThrow();
        }

        private void EnableBattleTools()
        {
            battleToolsReady = true;
            DaytimeProgress progress = LevelManager.Instance?.Progress;
            if (ShovelBank != null) ShovelBank.SetActive(true);
            if (slowTrigger != null) slowTrigger.gameObject.SetActive(true);
            if (plantHealthToggle != null) plantHealthToggle.gameObject.SetActive(Interactable);
            if (zombieHealthToggle != null) zombieHealthToggle.gameObject.SetActive(Interactable);
            if (GloveBank != null) GloveBank.SetActive(progress?.IsLevelCompleted(Level.Day_glove) == true);
            if (FertizerBank != null) FertizerBank.SetActive(progress?.IsLevelCompleted(Level.Day_fertize) == true);
        }

        public void OnUpdate(float dt)
        {
            if (!battleToolsReady && board != null && board.theStatus == BoardStatus.InGame)
                EnableBattleTools();

            if (shovelTool != null && shovelTool.isActiveAndEnabled) shovelTool.OnUpdate(dt);
            if (gloveTool != null && gloveTool.isActiveAndEnabled) gloveTool.OnUpdate(dt);
            if (fertilizerTool != null && fertilizerTool.isActiveAndEnabled) fertilizerTool.OnUpdate(dt);

            if (levelProgress != null && board != null && board.boardSpawner != null)
                levelProgress.OnUpdate(board.boardSpawner.currentWave, board.boardSpawner.maxWave, dt);
            UpdateBattleLevelNamePosition();

            for (int i = 0; i < seedBankCards.Count; i++)
            {
                var cards = seedBankCards[i].cards;
                for (int j = 0; j < cards.Count; j++)
                    cards[j]?.CDUpdate(dt);
            }

            UpdateFusionShortcuts();

            if (ConveyBelt != null && ConveyBelt.activeInHierarchy)
                ConveyUpdate(dt);
        }

        public void ConveyUpdate(float dt)
        {
            if (movingBelt != null)
            {
                Vector2 beltPos = movingBelt.anchoredPosition;
                beltPos = beltPos.Add(x: -moveSpeed * dt);
                if (beltPos.x <= StartX - Offset)
                    beltPos = beltPos.With(x: StartX);
                movingBelt.anchoredPosition = beltPos;
            }

            if (beltPlantPool != null && beltPlantPool.Count > 0 && cardsOnConveyBelt.Count < cardCount)
            {
                beltTimer -= dt;
                if (beltTimer <= 0f)
                {
                    beltTimer = beltInterval;
                    CreateCardOnConveyBelt(beltPlantPool.GetRandom());
                }
            }

            for (int i = 0; i < cardsOnConveyBelt.Count; i++)
            {
                Card c = cardsOnConveyBelt[i];
                if (c != null && c.transform is RectTransform rt)
                {
                    float minX = leftmostX + i * cardsInterval;
                    Vector2 p = rt.anchoredPosition;
                    p.x = Mathf.Max(minX, p.x - moveSpeed * dt);
                    rt.anchoredPosition = p;
                }
                c?.RefreshDisplay();
            }
        }

        private void UpdateFusionShortcuts()
        {
            if (!enableFusionShortcuts || fusionShortcutBarPrefab == null) return;
            bool show = group != null && group.interactable && board != null && board.theStatus == BoardStatus.InGame;
            if (fusionShortcutBar == null)
            {
                fusionShortcutBar = Instantiate(fusionShortcutBarPrefab, transform, false);
                fusionShortcutBar.Bind(this);
            }
            fusionShortcutBar.Refresh(show);
        }

        private void InitUnlockedFusions()
        {
            if (fusionList == null || fusionList.content == null || cardPrefab == null) return;

            foreach (FusionRecipeDisplay item in fusionItems)
            {
                if (item == null) continue;
                item.gameObject.SetActive(false);
                Destroy(item.gameObject);
            }
            fusionItems.Clear();

            DaytimeProgress progress = LevelManager.Instance?.Progress;
            if (progress != null)
            {
                foreach (PlantType result in progress.GetUnlockedRecipes().Select(recipe => recipe.result).Distinct())
                {
                    Card display = Instantiate(cardPrefab, fusionList.content);
                    display.thePlantType = result;
                    display.RefreshCostAndCD();
                    display.RefreshDisplay();
                    display.enabled = false;
                    if (display.background != null && display.transform is RectTransform rect)
                        rect.sizeDelta = display.background.rectTransform.sizeDelta;

                    var item = display.gameObject.AddComponent<FusionRecipeDisplay>();
                    item.Show(this, progress.GetRecipeRoutes(result));
                    fusionItems.Add(item);
                }
            }

            hoveredCard = null;
            RefreshFusionList(null);
        }

        private void RefreshFusionList(PlantType? plant)
        {
            HideFusionDetails();
            if (fusionList == null || fusionList.content == null) return;

            bool hasVisibleRecipe = false;
            foreach (FusionRecipeDisplay item in fusionItems)
            {
                if (item == null) continue;
                bool visible = !plant.HasValue || item.Routes.Any(route => route.UsesMaterial(plant.Value));
                item.gameObject.SetActive(visible);
                hasVisibleRecipe |= visible;
            }
            if (noCardFusions != null)
                noCardFusions.gameObject.SetActive(plant.HasValue && !hasVisibleRecipe);

            fusionList.StopMovement();
            if (fusionList.isActiveAndEnabled)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(fusionList.content);
                fusionList.verticalNormalizedPosition = 1f;
            }
        }

        internal void ShowCardFusions(Card card)
        {
            if (card == null || card.zombieCard || hoveredCard == card || !SelectingFusions) return;
            hoveredCard = card;
            RefreshFusionList(card.thePlantType);
        }

        internal void ClearFusionCardHover(Card card, PointerEventData eventData = null)
        {
            if (card == null || hoveredCard != card) return;
            var hit = eventData?.pointerCurrentRaycast.gameObject;
            if (hit != null && (hit.transform.IsChildOf(card.transform) ||
                (card.parentInSeedChooser != null && hit.transform.IsChildOf(card.parentInSeedChooser))))
                return;
            ClearFusionHover();
        }

        private void ClearFusionHover()
        {
            hoveredCard = null;
            RefreshFusionList(null);
        }

        internal void ShowFusionDetails(FusionRecipeDisplay item, PointerEventData eventData)
        {
            if (item == null || fusionTooltip == null || !SelectingFusions) return;
            hoveredFusion = item;
            fusionTooltip.gameObject.SetActive(true);

            if (fusionTooltipName != null)
                fusionTooltipName.text = FusionRecipeDisplay.GetPlantName(item.Recipe.result);
            if (fusionTooltipMaterials != null)
            {
                fusionTooltipMaterials.text = string.Join("\n", item.Routes.Select(FusionRecipeDisplay.GetMaterials).Distinct());
                float height = Mathf.Max(fusionMaterialsHeight, fusionTooltipMaterials.preferredHeight);
                fusionTooltipMaterials.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                fusionTooltip.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                    fusionTooltipHeight + height - fusionMaterialsHeight);
            }

            if (eventData != null && fusionTooltip.parent is RectTransform parentRect &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, eventData.position, eventData.enterEventCamera, out Vector2 local))
            {
                const float padding = 16f;
                Rect bounds = parentRect.rect;
                Rect tooltip = fusionTooltip.rect;
                float x = local.x + padding;
                if (x + tooltip.xMax > bounds.xMax)
                    x = local.x - padding - tooltip.xMax;
                fusionTooltip.localPosition = new Vector2(
                    Mathf.Clamp(x, bounds.xMin - tooltip.xMin, bounds.xMax - tooltip.xMax),
                    Mathf.Clamp(local.y + padding, bounds.yMin - tooltip.yMin, bounds.yMax - tooltip.yMax));
            }
        }

        internal void HideFusionDetails(FusionRecipeDisplay item = null)
        {
            if (item != null && hoveredFusion != item) return;
            hoveredFusion = null;
            if (fusionTooltip != null)
                fusionTooltip.gameObject.SetActive(false);
        }

        public void RefreshSun(int amount)
        {
            if (sunText != null)
                sunText.text = amount.ToString();
        }

        public bool TryGetSunTarget(Camera sceneCamera, float z, out Vector3 target)
        {
            target = Vector3.zero;
            if (sunPos == null || sceneCamera == null) return false;
            Camera uiCam = sunCanvas != null && sunCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sunCanvas.worldCamera : null;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(uiCam, sunPos.position);
            float dist = Mathf.Abs(z - sceneCamera.transform.position.z);
            target = sceneCamera.ScreenPointToRay(screen).GetPoint(dist);
            target.z = z;
            return true;
        }

        public void ShowHugeWave() => PlayWaveNotice(hugeWaveNotice, hugeWaveTrigger, SoundType.HugeWave);
        public void ShowFinalWave() => PlayWaveNotice(finalWaveNotice, finalWaveTrigger, SoundType.FinalWave);

        private void PlayWaveNotice(Image notice, int trigger, SoundType sound)
        {
            HideWaveNotices();
            if (notice != null)
                notice.gameObject.SetActive(true);
            TryTrigger(trigger);
            GameAPP.audioManager?.PlaySound(sound, 0.5f);
        }

        public void HideWaveNotices()
        {
            if (hugeWaveNotice != null) hugeWaveNotice.gameObject.SetActive(false);
            if (finalWaveNotice != null) finalWaveNotice.gameObject.SetActive(false);
            if (readySetPlantNotice != null) readySetPlantNotice.gameObject.SetActive(false);
        }

        internal async UniTask PlayReadySetPlant(CancellationToken cancellationToken)
        {
            using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, this.GetCancellationTokenOnDestroy());
            if (lifetime.IsCancellationRequested) return;

            var completion = new UniTaskCompletionSource();
            readySetPlantCompletion = completion;
            using (var animation = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token))
            using (animation.CancelAfterSlim(readySetPlantTimeoutMilliseconds, DelayType.Realtime))
            {
                try
                {
                    PlayWaveNotice(readySetPlantNotice, readySetPlantTrigger, SoundType.ReadySetPlant);
                    await completion.Task.AttachExternalCancellation(animation.Token).SuppressCancellationThrow();
                }
                finally
                {
                    completion.TrySetCanceled();
                    if (readySetPlantCompletion == completion)
                    {
                        readySetPlantCompletion = null;
                        if (readySetPlantNotice != null) readySetPlantNotice.gameObject.SetActive(false);
                    }
                }
            }

            if (board != null && board.theStatus == BoardStatus.Pause)
                await UniTask.WaitWhile(() => board != null && board.theStatus == BoardStatus.Pause, cancellationToken: lifetime.Token)
                    .SuppressCancellationThrow();

            // Unity can raise the destroy token before the board compares equal to null.
            if (lifetime.IsCancellationRequested)
                await UniTask.NextFrame();
        }

        public void FinishReadySetPlant()
        {
            readySetPlantCompletion?.TrySetResult();
        }

        internal void ShowOpeningLevelName(string levelName)
        {
            if (openingLevelName != null)
            {
                openingLevelName.text = levelName;
                openingLevelName.gameObject.SetActive(true);
            }
        }

        internal void FadeOpeningLevelName()
        {
            if (openingLevelName != null)
                openingLevelName.CrossFadeAlpha(0f, 0.5f, true);
        }

        internal void HideOpeningLevelName()
        {
            if (openingLevelName != null)
                openingLevelName.gameObject.SetActive(false);
        }

        internal void ShowBattleLevelName()
        {
            UpdateBattleLevelNamePosition();
            if (battleLevelName != null && board?.levelData != null)
            {
                battleLevelName.text = board.levelData.LevelName;
                battleLevelName.gameObject.SetActive(true);
            }
        }

        private void UpdateBattleLevelNamePosition()
        {
            if (battleLevelName == null || levelProgress == null || !(levelProgress.transform is RectTransform progressRect))
                return;

            const float gap = 16f;
            float progressWidth = levelProgress.gameObject.activeSelf ? progressRect.rect.width * progressRect.localScale.x : 0f;
            RectTransform label = battleLevelName.rectTransform;
            Vector2 position = label.anchoredPosition;
            position.x = progressRect.anchoredPosition.x - progressWidth - gap;
            if (position != label.anchoredPosition)
                label.anchoredPosition = position;
        }

        internal void ShowZombiePreviews()
        {
            HideZombiePreviews();
            if (board?.boardSpawner?.spawnDatas == null || EntityManager.Instance == null || GridManager.Instance == null)
                return;

            zombiePreviewRoot = new GameObject("ZombiePreviews");
            var uniqueTypes = board.boardSpawner.spawnDatas
                .SelectMany(w => w.zombies)
                .Select(z => z.zombieType)
                .Where(t => EntityManager.Instance.zombiePrefabs.ContainsKey(t))
                .Distinct()
                .ToArray();

            Bounds minB = GridManager.Instance.GetBoundsFromGrid(Mathf.Max(0, board.ColumNum - 1), 0);
            Bounds maxB = GridManager.Instance.GetBoundsFromGrid(Mathf.Max(0, board.ColumNum - 1), Mathf.Max(0, board.RowNum - 1));
            Vector3 minP = new Vector3(minB.max.x + 1.2f, Mathf.Min(minB.min.y, maxB.min.y), 0f);
            Vector3 maxP = new Vector3(minB.max.x + 4.5f, Mathf.Max(minB.max.y, maxB.max.y), 0f);

            var placements = new List<(ZombieType type, Vector3 pos)>();
            for (int i = 0; i < uniqueTypes.Length; i++)
            {
                Vector3 pos = FindPreviewPosition(minP, maxP, placements, 0.9f);
                placements.Add((uniqueTypes[i], pos));
            }
            placements.Sort((a, b) => b.pos.y.CompareTo(a.pos.y));
            for (int i = 0; i < placements.Count; i++)
            {
                EntityManager.Instance.SetZombieInAlmanac(placements[i].type, zombiePreviewRoot.transform, placements[i].pos, GridManager.Instance.GetRowSortingOrder(i));
            }
        }

        private static Vector3 FindPreviewPosition(Vector3 minimum, Vector3 maximum, List<(ZombieType type, Vector3 pos)> placements, float spacing)
        {
            Vector3 best = new Vector3(UnityEngine.Random.Range(minimum.x, maximum.x), UnityEngine.Random.Range(minimum.y, maximum.y), 0f);
            for (int attempt = 0; attempt < 15; attempt++)
            {
                Vector3 candidate = new Vector3(UnityEngine.Random.Range(minimum.x, maximum.x), UnityEngine.Random.Range(minimum.y, maximum.y), 0f);
                bool ok = true;
                for (int i = 0; i < placements.Count; i++)
                {
                    if ((placements[i].pos - candidate).sqrMagnitude < spacing * spacing)
                    {
                        ok = false;
                        break;
                    }
                }
                if (ok) return candidate;
                best = candidate;
            }
            return best;
        }

        public void HideZombiePreviews()
        {
            if (zombiePreviewRoot != null)
            {
                zombiePreviewRoot.SetActive(false);
                Destroy(zombiePreviewRoot);
                zombiePreviewRoot = null;
            }
        }

        public override void OnCover()
        {
            base.OnCover();
            if (plantHealthToggle != null) plantHealthToggle.gameObject.SetActive(false);
            if (zombieHealthToggle != null) zombieHealthToggle.gameObject.SetActive(false);
            ClearFusionHover();
            if (fusionShortcutBar != null) fusionShortcutBar.enabled = false;
        }

        public override void OnDiscover()
        {
            base.OnDiscover();
            if (plantHealthToggle != null) plantHealthToggle.gameObject.SetActive(battleToolsReady);
            if (zombieHealthToggle != null) zombieHealthToggle.gameObject.SetActive(battleToolsReady);
            if (fusionShortcutBar != null) fusionShortcutBar.enabled = true;
        }

        public override void OnExit()
        {
            base.OnExit();
            HideWaveNotices();
            HideZombiePreviews();
        }
    }
}
