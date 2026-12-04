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

namespace GameLevel.RogueShooting
{
    public class AlmanacShootingMenu : BaseMenu
    {
        private readonly Dictionary<string, Button> expertOptionButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, Button> groupedGroupButtons = new Dictionary<string, Button>();
        private Action pendingConfirmAction;
        private IReadOnlyList<PlantType> activeRoute;
        [Header("按钮")]
        public TheButton theButton_exit;
        public Button exitButton;
        public TMP_InputField searchInput;
        [Header("场景中的布局与模板")]
        public GameObject cardPrefab;
        public RectTransform basicContent;
        public RectTransform routesContent;
        public RectTransform buffsContent;
        public RectTransform routeTemplate;
        public RectTransform buffEntryTemplate;
        public TextMeshProUGUI textTemplate;
        public ScrollRect basicScroll;
        public ScrollRect routeScroll;
        public ScrollRect buffScroll;
        [Header("文字")]
        public TextMeshProUGUI basicCount;
        [Header("文字")]
        public TextMeshProUGUI rootTitle;
        [Header("文字")]
        public TextMeshProUGUI rootRole;
        [Header("文字")]
        public TextMeshProUGUI routeSummary;
        [Header("文字")]
        public TextMeshProUGUI selectedTitle;
        [Header("文字")]
        public TextMeshProUGUI selectedRole;
        [Header("文字")]
        public TextMeshProUGUI buffSummary;
        [Header("分类导航与词条目录")]
        public GameObject plantPage;
        [Header("分类导航与词条目录")]
        public GameObject categoryPage;
        public RectTransform categoryButtonsContent;
        public RectTransform categoryButtonTemplate;
        public RectTransform categoryListContent;
        public RectTransform categoryEntryTemplate;
        public RectTransform categoryDetailsContent;
        public ScrollRect categoryListScroll;
        public ScrollRect categoryDetailScroll;
        public TextMeshProUGUI categoryTitle;
        public TextMeshProUGUI categorySummary;
        public TMP_InputField categorySearchInput;
        [Header("仅供场景编辑预览，运行时由菜单入口打开预制体")]
        public bool scenePreview;
        private ShootingAlmanacDirectory catalog;
        private readonly Dictionary<PlantType, Button> rootCards = new Dictionary<PlantType, Button>();
        private readonly List<AlmanacCardUI> routeCards = new List<AlmanacCardUI>();
        private readonly Dictionary<ShootingAlmanacCategory, Button> categoryButtons = new Dictionary<ShootingAlmanacCategory, Button>();
        private readonly Dictionary<string, Button> entryButtons = new Dictionary<string, Button>();
        private readonly Dictionary<ShootingAlmanacCategory, string> selectedEntries = new Dictionary<ShootingAlmanacCategory, string>();
        private bool listenersBound;
        [Header("战术与专家三栏目录")]
        public GameObject groupedPage;
        public RectTransform groupListContent;
        public RectTransform expertPlantsContent;
        public RectTransform groupEntriesContent;
        public RectTransform groupDetailsContent;
        public ScrollRect groupListScroll;
        public ScrollRect expertPlantsScroll;
        public ScrollRect groupEntriesScroll;
        public ScrollRect groupDetailScroll;
        public TMP_InputField groupSearchInput;
        public TextMeshProUGUI groupListTitle;
        public TextMeshProUGUI groupCount;
        public TextMeshProUGUI groupTitle;
        public TextMeshProUGUI groupSummary;
        public TextMeshProUGUI groupDetailsTitle;
        public TextMeshProUGUI groupDetailsSummary;
        private readonly Dictionary<string, Button> tacticGroupButtons = new Dictionary<string, Button>();
        private readonly Dictionary<PlantType, AlmanacCardUI> expertCards = new Dictionary<PlantType, AlmanacCardUI>();
        private readonly Dictionary<string, string> tacticSelections = new Dictionary<string, string>();
        private readonly Dictionary<PlantType, string> expertSelections = new Dictionary<PlantType, string>();
        [Header("诸神币与解锁确认")]
        public GameObject purchaseLayer;
        public RectTransform purchaseDialog;
        public Button purchaseConfirmButton;
        public Button purchaseCancelButton;
        public TextMeshProUGUI coinBalance;
        public TextMeshProUGUI purchaseTitle;
        public TextMeshProUGUI purchaseMessage;
        public TextMeshProUGUI purchaseBalance;
        public TextMeshProUGUI purchaseError;
        private ShootingAlmanacUnlocks unlocks;
        private RogueShootingData unlockData;
        private string unlockProfileId;
        private RogueShootingData previewUnlockData;
        private RogueShootingData customUnlockData;
        private Action customPersist;
        private bool useCustomUnlocks;
        private bool confirmingPurchase;
        private PlantType pendingPlant;
        private IReadOnlyList<PlantType> selectedRoute;
        private IReadOnlyList<PlantType> pendingRoute;
        private string pendingTacticId;
        private RogueShootingData pendingData;
        private int pendingPrice;
        private int lastDisplayedCoins = -1;
        private RectTransform paper, design;
        private float purchaseBodyExpansion;
        private float purchasePreviousFontSize;
        private bool purchaseTextAdjusted;
        private bool purchasePreviousAutoSizing;

        public ShootingAlmanacDirectory Catalog => catalog;
        public int GodCoins => Mathf.Max(0, CurrentUnlockData()?.godCoins ?? 0);
        public bool IsPurchaseDialogOpen => confirmingPurchase && purchaseLayer != null && purchaseLayer.activeSelf;
        public ShootingAlmanacCategory SelectedCategory { get; private set; }
        public string SelectedEntryId { get; private set; }
        public string SelectedExpertBuffId { get; private set; }
        public PlantType SelectedExpertPlant { get; private set; }
        public PlantType SelectedPlant { get; private set; }
        public PlantType SelectedRoot { get; private set; }
        public string SelectedTacticGroup { get; private set; }

        public AlmanacShootingMenu()
        {
        }
        protected override void Awake()
        {
            base.Awake();
            if (exitButton != null) exitButton.onClick.AddListener(PopMenu);
            if (theButton_exit != null)
            {
                theButton_exit.theEvent ??= new UnityEvent();
                theButton_exit.theEvent.AddListener(PopMenu);
            }
            paper = transform.Find("GeneratedShootingAlmanac/PaperWash") as RectTransform;
            design = transform.Find("GeneratedShootingAlmanac/Design1920") as RectTransform;
            if (Application.isMobilePlatform && design != null)
            {
                var footer = design.Find("Footer")?.GetComponent<TMP_Text>();
                if (footer != null) footer.text = "点按卡片或条目查看详情 · 滑动浏览更多内容";
            }
            FitPaperLayout();
            BindListeners();
            if (basicCount != null)
            {
                basicCount.enableAutoSizing = true;
                basicCount.fontSizeMin = 18f;
                basicCount.fontSizeMax = basicCount.fontSize;
                basicCount.enableWordWrapping = false;
                var rect = basicCount.rectTransform;
                rect.anchoredPosition += new Vector2(-40f, 0f);
                rect.sizeDelta += new Vector2(40f, 0f);
            }
            if (Application.isPlaying) RefreshCatalog();
        }

        internal void FitPaperLayout()
        {
            if (paper == null || design == null || paper.rect.width <= 48f || paper.rect.height <= 48f) return;
            const float inset = 32f;
            float scale = Mathf.Min(1f, (paper.rect.width - 2f * inset) / design.rect.width,
                (paper.rect.height - 2f * inset) / design.rect.height);
            design.localScale = Vector3.one * Mathf.Max(0.05f, scale);
        }

        private static void BindButton(Button button, Action onClick)
        {
            if (button == null || onClick == null) return;
            button.onClick.AddListener(() =>
            {
                if (UIModalInput.CanReceive(button)) onClick();
            });
        }
        private void BindListeners()
        {
            if (listenersBound) return;
            listenersBound = true;
            if (searchInput != null)
                searchInput.onValueChanged.AddListener(query =>
                {
                    if (UIModalInput.CanReceive(this)) FilterRoots(query);
                });
            if (categorySearchInput != null)
                categorySearchInput.onSubmit.AddListener(query =>
                {
                    if (UIModalInput.CanReceive(this)) FilterCategoryEntries(query);
                });
            if (groupSearchInput != null)
                groupSearchInput.onValueChanged.AddListener(query =>
                {
                    if (UIModalInput.CanReceive(this)) FilterGroups(query);
                });
            if (purchaseCancelButton != null) purchaseCancelButton.onClick.AddListener(CancelPurchase);
        }
        private void BuildCategoryButtons()
        {
            if (categoryButtonsContent == null) return;
            ClearContent(categoryButtonsContent);
            categoryButtons.Clear();
            foreach (ShootingAlmanacCategory cat in Enum.GetValues(typeof(ShootingAlmanacCategory)))
            {
                Button btn = null;
                if (categoryButtonTemplate != null)
                {
                    var rt = Instantiate(categoryButtonTemplate, categoryButtonsContent, false);
                    MarkGenerated(rt.gameObject);
                    rt.name = $"Catalog row Category {cat}";
                    rt.gameObject.SetActive(true);
                    SetEntryText(rt, "Text", CategoryName(cat));
                    var label = rt.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (label != null) label.text = CategoryName(cat);
                    btn = rt.GetComponent<Button>();
                    if (btn == null)
                    {
                        btn = rt.gameObject.AddComponent<Button>();
                    }
                    var captured = cat;
                    BindButton(btn, () => SelectCategory(captured));
                }
                else
                {
                    var captured = cat;
                    btn = CreateOptionButton(categoryButtonsContent, $"Category {cat}", CategoryName(cat), string.Empty, () => SelectCategory(captured));
                }
                if (btn != null) categoryButtons[cat] = btn;
            }
        }
        private void BuildGroupedPage(bool changed)
        {
            if (catalog == null) return;
            bool expertMode = SelectedCategory == ShootingAlmanacCategory.Expert;
            bool tacticMode = SelectedCategory == ShootingAlmanacCategory.Tactics;
            if (groupedPage != null) groupedPage.SetActive(expertMode || tacticMode);
            if (plantPage != null) plantPage.SetActive(!expertMode && !tacticMode && SelectedCategory == ShootingAlmanacCategory.Plants);
            if (categoryPage != null) categoryPage.SetActive(!expertMode && !tacticMode && SelectedCategory != ShootingAlmanacCategory.Plants);
            if (!expertMode && !tacticMode) return;

            ClearGroupedSelection(expertMode ? "请选择一位专家植物" : "请选择一个战术流派");
            tacticGroupButtons.Clear();
            expertCards.Clear();

            if (expertPlantsContent != null) expertPlantsContent.gameObject.SetActive(expertMode);
            if (groupListContent != null) groupListContent.gameObject.SetActive(tacticMode);

            if (expertMode)
            {
                ClearContent(expertPlantsContent);
                var entries = catalog.GetEntries(ShootingAlmanacCategory.Expert);
                var seen = new HashSet<PlantType>();
                PlantType first = PlantType.Nothing;
                foreach (var entry in entries)
                {
                    if (entry == null || entry.RelatedPlantType == PlantType.Nothing || !seen.Add(entry.RelatedPlantType)) continue;
                    var pt = entry.RelatedPlantType;
                    if (first == PlantType.Nothing) first = pt;
                    var card = CreateCard(expertPlantsContent, pt, AlmanacMgr.GetPlantName((int)pt), () => OnExpertCardClicked(pt), true, string.Empty);
                    if (card != null) expertCards[pt] = card;
                }
                if (groupCount != null) groupCount.text = $"{seen.Count} 位专家";
                if (groupListTitle != null) groupListTitle.text = "专家植物";
                if (first != PlantType.Nothing)
                {
                    if (SelectedExpertPlant == PlantType.Nothing || !seen.Contains(SelectedExpertPlant))
                        SelectExpertPlant(first);
                    else
                        SelectExpertPlant(SelectedExpertPlant);
                }
                ResetScroll(expertPlantsScroll);
            }
            else if (tacticMode)
            {
                ClearContent(groupListContent);
                var entries = catalog.GetEntries(ShootingAlmanacCategory.Tactics);
                var groups = entries.Where(e => e != null && !string.IsNullOrEmpty(e.Group))
                    .Select(e => e.Group).Distinct().ToList();
                foreach (var g in groups)
                {
                    bool purchased = IsTacticGroupPurchased(g);
                    var captured = g;
                    var btn = CreateOptionButton(groupListContent, $"TacticGroup {g}", g, TacticPurchaseStatus(purchased), () => SelectTacticGroup(captured));
                    if (btn != null)
                    {
                        tacticGroupButtons[g] = btn;
                        TintTacticGroup(btn, purchased, string.Equals(SelectedTacticGroup, g, StringComparison.Ordinal));
                    }
                }
                if (groupCount != null) groupCount.text = $"{groups.Count} 个战术";
                if (groupListTitle != null) groupListTitle.text = "战术流派";
                if (groups.Count > 0)
                {
                    string pick = (!string.IsNullOrEmpty(SelectedTacticGroup) && groups.Contains(SelectedTacticGroup)) ? SelectedTacticGroup : groups[0];
                    SelectTacticGroup(pick);
                }
                ResetScroll(groupListScroll);
            }
        }
        public void CancelPurchase()
        {
            confirmingPurchase = false;
            if (purchaseLayer != null) purchaseLayer.SetActive(false);
        }
        public static string CategoryName(ShootingAlmanacCategory category)
        {
            switch (category)
            {
                case ShootingAlmanacCategory.Plants: return "植物路线";
                case ShootingAlmanacCategory.Expert: return "专家机制";
                case ShootingAlmanacCategory.Other: return "常规增益";
                case ShootingAlmanacCategory.SuperUpgrade: return "超级升级";
                case ShootingAlmanacCategory.Tactics: return "战术流派";
                case ShootingAlmanacCategory.Trials: return "试炼模式";
                default: return category.ToString();
            }
        }
        private static void ClearContent(RectTransform content)
        {
            if (content == null) return;
            for (int i = content.childCount - 1; i >= 0; --i)
            {
                var item = content.GetChild(i);
                if (!item.name.StartsWith("Catalog row ", StringComparison.Ordinal)) continue;
                item.gameObject.SetActive(false);
                Destroy(item.gameObject);
            }
        }
        private void ClearGroupedSelection(string message)
        {
            ClearContent(groupEntriesContent);
            ClearContent(groupDetailsContent);
            expertOptionButtons.Clear();
            if (groupDetailsTitle != null) groupDetailsTitle.text = message ?? string.Empty;
            if (groupDetailsSummary != null) groupDetailsSummary.text = string.Empty;
            ResetScroll(groupEntriesScroll);
            ResetScroll(groupDetailScroll);
        }
        public void ConfirmPurchase()
        {
            if (IsPurchaseDialogOpen && unlocks != null)
            {
                string error = null;
                bool ok = false;
                if (!string.IsNullOrEmpty(pendingTacticId))
                    ok = unlocks.TryBuyTacticMax(pendingTacticId, out error);
                else if (pendingRoute != null && pendingRoute.Count > 0)
                    ok = unlocks.TryBuyRoute(pendingRoute, out error);
                else if (pendingPlant != PlantType.Nothing)
                    ok = unlocks.TryBuyPlant(pendingPlant, out error);

                if (!ok)
                {
                    if (purchaseError != null) purchaseError.text = string.IsNullOrEmpty(error) ? "解锁失败，诸神币不足。" : error;
                    GameAPP.PlaySound(26);
                    return;
                }
                PersistUnlocks();
                GameAPP.PlaySound(5);
            }
            pendingConfirmAction?.Invoke();
            pendingConfirmAction = null;
            pendingPlant = PlantType.Nothing;
            pendingRoute = null;
            pendingTacticId = null;
            CancelPurchase();
            RefreshCatalog();
        }
        private void CreateBuffEntry(PlantType owner, ShootingAlmanacBuff buff, RectTransform target = null)
        {
            var panel = target ?? buffsContent;
            if (panel == null) return;
            var content = string.Join("\n", new[] { buff.Description, buff.Condition }.Where(text => !string.IsNullOrWhiteSpace(text)));
            CreateOptionButton(panel, $"Buff {buff.Id}", buff.Title, content, () =>
            {
                if (buffSummary != null) buffSummary.text = buff.Title;
                if (selectedRole != null) selectedRole.text = content;
            });
        }
        private AlmanacCardUI CreateCard(Transform parent, PlantType type, string stage, Action onClick, Nullable<bool> displayUnlocked = null, string unlockLabel = "待解锁")
        {
            if (parent == null) return null;
            bool unlocked = displayUnlocked ?? IsPlantUnlocked(type);
            Sprite portrait = catalog != null ? catalog.GetPortrait(type) : Round17MenuBindings.GetPlantPortrait((int)type);

            if (cardPrefab != null)
            {
                var go = Instantiate(cardPrefab, parent, false);
                MarkGenerated(go);
                go.name = $"Catalog row Card {type}";
                go.SetActive(true);
                var card = go.GetComponent<AlmanacCardUI>();
                if (card == null)
                {
                    card = go.AddComponent<AlmanacCardUI>();
                }
                card.SetPlantForDisplay(type, portrait, unlocked);
                card.onClick = _ => onClick?.Invoke();
                var btn = go.GetComponent<Button>();
                if (btn != null) BindButton(btn, onClick);
                var tmp = go.GetComponentInChildren<TextMeshProUGUI>(true);
                if (tmp != null)
                {
                    tmp.text = unlocked ? (stage ?? AlmanacMgr.GetPlantName((int)type)) : $"{stage ?? AlmanacMgr.GetPlantName((int)type)} ({unlockLabel})";
                    tmp.enableAutoSizing = true;
                    tmp.fontSizeMin = 14f;
                    tmp.fontSizeMax = Mathf.Max(18f, tmp.fontSize);
                    tmp.enableWordWrapping = true;
                }
                return card;
            }

            if (parent is RectTransform rt)
            {
                string label = unlocked ? (stage ?? AlmanacMgr.GetPlantName((int)type)) : $"{stage ?? AlmanacMgr.GetPlantName((int)type)}（{unlockLabel}）";
                var btn = CreateOptionButton(rt, $"Card {type}", AlmanacMgr.GetPlantName((int)type), label, onClick);
                if (btn != null)
                {
                    var card = btn.gameObject.AddComponent<AlmanacCardUI>();
                    card.SetPlantForDisplay(type, portrait, unlocked);
                    card.onClick = _ => onClick?.Invoke();
                    return card;
                }
            }
            return null;
        }
        private Button CreateOptionButton(RectTransform content, string objectName, string title, string meta, Action onClick)
        {
            if (content == null) return null;
            var layout = content.GetComponent<LayoutGroup>();
            if (layout == null)
            {
                layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            }
            if (layout is VerticalLayoutGroup column)
            {
                column.padding = new RectOffset(6, 6, 6, 10);
                column.spacing = 8f;
                column.childControlWidth = true;
                column.childForceExpandWidth = true;
                column.childControlHeight = true;
                column.childForceExpandHeight = false;
            }
            var fitter = content.GetComponent<ContentSizeFitter>();
            if (fitter == null)
            {
                fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            }
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var row = EvolutionCardPanel.MakeRect("Catalog row " + objectName, content);
            var size = row.gameObject.AddComponent<LayoutElement>();
            size.preferredHeight = string.IsNullOrWhiteSpace(meta) ? 66f : 124f;
            var image = row.gameObject.AddComponent<Image>();
            image.color = new Color32(242, 224, 176, 255);
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.interactable = onClick != null;
            BindButton(button, onClick);
            var labelRect = EvolutionCardPanel.MakeRect("Label", row);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            var label = EvolutionCardPanel.MakeText(labelRect,
                string.IsNullOrWhiteSpace(meta) ? title : $"<b>{title}</b>\n<size=80%>{meta}</size>",
                27f, new Color32(46, 32, 22, 255), TextAlignmentOptions.MidlineLeft);
            label.margin = new Vector4(16f, 8f, 16f, 8f);
            label.enableAutoSizing = true;
            label.fontSizeMin = 18f;
            label.fontSizeMax = 27f;
            label.raycastTarget = false;
            if (!(layout is GridLayoutGroup)) UISafeAreaAdapter.EnsureTouchTarget(image);
            return button;
        }
        private RogueShootingData CurrentUnlockData()
        {
            return useCustomUnlocks ? customUnlockData : scenePreview ? previewUnlockData : unlockData;
        }
        private static string EntryMeta(ShootingAlmanacEntry entry)
        {
            if (entry == null) return string.Empty;
            var parts = new List<string>();
            if (entry.Quality != Quality.Default) parts.Add(QualityName(entry.Quality));
            if (entry.Tier > 0) parts.Add($"阶位 {entry.Tier}");
            if (!string.IsNullOrWhiteSpace(entry.Condition)) parts.Add(entry.Condition);
            return string.Join(" · ", parts);
        }
        private void FilterCategoryEntries(string query)
        {
            if (catalog == null || categoryListContent == null) return;
            var entries = catalog.GetEntries(SelectedCategory);
            string q = (query ?? string.Empty).Trim();
            ClearContent(categoryListContent);
            entryButtons.Clear();
            int shown = 0;
            string firstId = null;
            foreach (var entry in entries)
            {
                if (entry == null) continue;
                bool ok = string.IsNullOrEmpty(q) || Matches(entry.Title, q) || Matches(entry.Description, q) || Matches(entry.Condition, q);
                if (!ok) continue;
                shown++;
                if (firstId == null) firstId = entry.Id;
                string meta = EntryMeta(entry);
                var captured = entry;
                var btn = CreateOptionButton(categoryListContent, $"Entry {entry.Id}", entry.Title, meta, () => SelectEntry(captured.Id));
                if (btn != null) entryButtons[entry.Id] = btn;
            }
            if (categorySummary != null) categorySummary.text = $"{CategoryName(SelectedCategory)} · {shown}/{entries.Count} 条词条";
            if (firstId != null) SelectEntry(firstId);
            ResetScroll(categoryListScroll);
        }
        private void FilterGroups(string query)
        {
            string q = (query ?? string.Empty).Trim();
            foreach (var kv in tacticGroupButtons)
            {
                if (kv.Value == null) continue;
                bool show = string.IsNullOrEmpty(q) || Matches(kv.Key, q);
                if (!show && catalog != null)
                {
                    show = catalog.GetEntries(ShootingAlmanacCategory.Tactics)
                        .Any(e => e != null && string.Equals(e.Group, kv.Key, StringComparison.Ordinal) && (Matches(e.Title, q) || Matches(e.Description, q)));
                }
                kv.Value.gameObject.SetActive(show);
            }
            foreach (var kv in expertCards)
            {
                if (kv.Value == null) continue;
                bool show = string.IsNullOrEmpty(q) || Matches(AlmanacMgr.GetPlantName((int)kv.Key), q) || Matches(kv.Key.ToString(), q);
                kv.Value.gameObject.SetActive(show);
            }
        }
        private void FilterRoots(string query)
        {
            if (catalog == null) return;
            string q = (query ?? string.Empty).Trim();
            if (rootCards.Count > 0)
            {
                foreach (var kv in rootCards)
                {
                    if (kv.Value == null) continue;
                    var p = catalog.GetPlant(kv.Key);
                    bool show = string.IsNullOrEmpty(q) || Matches(AlmanacMgr.GetPlantName((int)kv.Key), q) || Matches(kv.Key.ToString(), q) || (p != null && Matches(p.Role, q));
                    kv.Value.gameObject.SetActive(show);
                }
            }
            else if (basicContent != null)
            {
                for (int i = 0; i < basicContent.childCount; i++)
                {
                    var child = basicContent.GetChild(i);
                    var txt = child.GetComponentInChildren<TextMeshProUGUI>(true);
                    bool show = string.IsNullOrEmpty(q) || (txt != null && Matches(txt.text, q));
                    child.gameObject.SetActive(show);
                }
            }
        }
        private void FitTacticPurchaseDialog()
        {
            if (purchaseDialog == null || purchaseMessage == null) return;
            if (!purchaseTextAdjusted)
            {
                purchasePreviousFontSize = purchaseMessage.fontSize;
                purchasePreviousAutoSizing = purchaseMessage.enableAutoSizing;
                purchaseBodyExpansion = purchaseMessage.rectTransform.rect.height;
                purchaseTextAdjusted = true;
            }
            purchaseMessage.enableAutoSizing = false;
            float targetHeight = Mathf.Max(purchaseBodyExpansion, purchaseMessage.GetPreferredValues(purchaseMessage.text, purchaseMessage.rectTransform.rect.width, 0f).y + 12f);
            float delta = Mathf.Max(0f, targetHeight - purchaseMessage.rectTransform.rect.height);
            purchaseDialog.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, purchaseDialog.rect.height + delta);
            MovePurchaseFooter(delta);
        }
        private string InvitationDescription(ShootingAlmanacCategory category)
        {
            if (catalog == null) return string.Empty;
            var entries = catalog.GetEntries(category);
            var first = entries.FirstOrDefault(e => e != null && !string.IsNullOrWhiteSpace(e.Description));
            return first != null ? first.Description : string.Empty;
        }
        public virtual bool IsBuffUnlocked(PlantType plantType, string buffId) => true;
        public virtual bool IsEntryUnlocked(ShootingAlmanacCategory category, string entryId)
        {
            if (unlocks == null) PrepareUnlocks();
            if (unlocks == null || string.IsNullOrEmpty(entryId)) return true;
            if (category == ShootingAlmanacCategory.Tactics && catalog != null)
            {
                var e = catalog.GetEntries(category).FirstOrDefault(x => x != null && x.Id == entryId);
                if (e != null && e.Tier == 4) return unlocks.IsTacticMaxUnlocked(entryId);
            }
            return true;
        }
        public virtual bool IsPlantUnlocked(PlantType plantType)
        {
            if (unlocks == null) PrepareUnlocks();
            return unlocks == null || unlocks.IsPlantUnlocked(plantType);
        }
        private bool IsTacticGroupPurchased(string group)
        {
            if (catalog == null || string.IsNullOrEmpty(group)) return true;
            if (unlocks == null) PrepareUnlocks();
            var entries = catalog.GetEntries(ShootingAlmanacCategory.Tactics);
            var maxEntry = entries.FirstOrDefault(e => e != null && string.Equals(e.Group, group, StringComparison.Ordinal) && e.Tier == 4);
            return maxEntry == null || unlocks == null || unlocks.IsTacticMaxUnlocked(maxEntry.Id);
        }
        private static void MarkGenerated(GameObject root)
        {
            if (root == null) return;
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (tr != null && tr.gameObject != null)
                    tr.gameObject.hideFlags = HideFlags.DontSave;
            }
        }
        private static void MarkSelected(AlmanacCardUI card, bool selected)
        {
            if (card == null) return;
            if (card.background != null && card.selectedSprite != null && card.originalSprite != null)
                card.background.sprite = selected ? card.selectedSprite : card.originalSprite;
            card.transform.localScale = selected ? Vector3.one * 1.05f : Vector3.one;
        }
        private static bool Matches(string text, string query)
        {
            if (string.IsNullOrEmpty(query)) return true;
            if (string.IsNullOrEmpty(text)) return false;
            return text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }
        private void MovePurchaseFooter(float offset)
        {
            if (Mathf.Approximately(offset, 0f)) return;
            foreach (var tr in new[] { purchaseConfirmButton?.transform as RectTransform, purchaseCancelButton?.transform as RectTransform, purchaseError?.rectTransform })
            {
                if (tr != null) tr.anchoredPosition -= new Vector2(0f, offset);
            }
        }
        private TextMeshProUGUI NewText(Transform parent, string text, float size, TextAlignmentOptions alignment)
        {
            if (parent == null) return null;
            if (textTemplate != null)
            {
                var tmp = Instantiate(textTemplate, parent, false);
                MarkGenerated(tmp.gameObject);
                tmp.name = "Catalog row Text";
                tmp.gameObject.SetActive(true);
                tmp.text = text ?? string.Empty;
                tmp.fontSize = size;
                tmp.alignment = alignment;
                return tmp;
            }
            var rt = parent as RectTransform ?? parent.GetComponent<RectTransform>();
            if (rt != null)
            {
                var created = EvolutionCardPanel.MakeText(rt, text ?? string.Empty, size, Color.white, alignment);
                created.name = "Catalog row Text";
                return created;
            }
            var fallback = new GameObject("Catalog row Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            fallback.transform.SetParent(parent, false);
            var fallbackTmp = fallback.GetComponent<TextMeshProUGUI>();
            fallbackTmp.text = text ?? string.Empty;
            fallbackTmp.fontSize = size;
            fallbackTmp.color = Color.white;
            fallbackTmp.alignment = alignment;
            return fallbackTmp;
        }
        public override void OnBackEnter()
        {
            RefreshCatalog();
        }
        public override void OnExit()
        {
            CancelPurchase();
        }
        private void OnExpertCardClicked(PlantType type)
        {
            if (IsPurchaseDialogOpen) return;
            GameAPP.PlaySound(29);
            SelectExpertPlant(type);
        }
        private void OnRootCardClicked(PlantType root)
        {
            if (IsPurchaseDialogOpen) return;
            GameAPP.PlaySound(29);
            SelectRoot(root);
            if (unlocks != null && !unlocks.IsRootUnlocked(root))
                RequestPlantPurchase(root);
        }
        private void OnRouteCardClicked(PlantType root, IReadOnlyList<PlantType> route, PlantType type)
        {
            if (IsPurchaseDialogOpen) return;
            GameAPP.PlaySound(29);
            activeRoute = route;
            selectedRoute = route;
            SelectPlant(type);
            if (unlocks == null) return;
            if (!unlocks.IsRootUnlocked(root))
                RequestPlantPurchase(root);
            else if (route != null && route.Count > 0 && !unlocks.IsRouteUnlocked(route))
                RequestRoutePurchase(route);
        }
        private void OnTacticEntryClicked(ShootingAlmanacEntry entry)
        {
            if (entry == null || IsPurchaseDialogOpen) return;
            GameAPP.PlaySound(29);
            SelectTacticEntry(entry);
            if (entry.Tier == 4 && unlocks != null && !unlocks.IsTacticMaxUnlocked(entry.Id))
                RequestTacticPurchase(entry);
        }
        private void PersistUnlocks()
        {
            if (useCustomUnlocks)
            {
                customPersist?.Invoke();
                return;
            }
            if (scenePreview) return;
            var data = CurrentUnlockData();
            var store = EvolutionSaveProfiles.Current.LegacySaves();
            if (data == null || !ReferenceEquals(GameAPP.config?.shootingData, data)
                || !string.Equals(unlockProfileId, EvolutionSaveProfiles.Current.SelectedId, StringComparison.Ordinal)
                || !ShootingManager.TrySaveShootingWallet(store, data))
                throw new System.IO.IOException("Could not persist the shooting Almanac purchase.");
        }
        public override void PopMenu()
        {
            CancelPurchase();
            base.PopMenu();
        }
        private void PrepareUnlocks()
        {
            CancelPurchase();
            unlockData = GameAPP.config?.shootingData;
            unlockProfileId = EvolutionSaveProfiles.Current.SelectedId;
            if (previewUnlockData == null)
            {
                previewUnlockData = new RogueShootingData { godCoins = 9999 };
            }
            var data = CurrentUnlockData();
            if (catalog != null && data != null)
            {
                unlocks = new ShootingAlmanacUnlocks(data, catalog, PersistUnlocks);
            }
        }
        private static string QualityName(Quality quality)
        {
            switch (quality)
            {
                case Quality.silver: return "白银";
                case Quality.gold: return "黄金";
                case Quality.diamond: return "钻石";
                case Quality.curse: return "诅咒";
                case Quality.iridescent: return "棱彩";
                case Quality.supremeRed: return "至臻";
                default: return "普通";
            }
        }
        public void RefreshCatalog(ShootingAlmanacDirectory source)
        {
            catalog = source;
            PrepareUnlocks();
            if (basicCount != null) basicCount.text = $"{catalog?.Roots.Count ?? 0} 株基础植物";
            ClearContent(basicContent);
            rootCards.Clear();
            if (catalog != null && catalog.Roots.Count > 0)
            {
                foreach (var root in catalog.Roots)
                {
                    var plant = catalog.GetPlant(root);
                    string title = plant?.Name ?? AlmanacMgr.GetPlantName((int)root);
                    string status = unlocks != null && !unlocks.IsRootUnlocked(root) ? "待解锁" : string.Empty;
                    var button = CreateOptionButton(basicContent, $"Root {root}", title, status, () => OnRootCardClicked(root));
                    if (button != null) rootCards.Add(root, button);
                }
                FilterRoots(searchInput?.text);
                SelectRoot(catalog.Roots.Contains(SelectedRoot) ? SelectedRoot : catalog.Roots[0]);
            }
            else
            {
                ClearContent(routesContent);
                ClearContent(buffsContent);
            }
            BuildCategoryButtons();
            SelectCategory(SelectedCategory);
            RefreshCurrency();
        }
        public void RefreshCatalog()
        {
            if (catalog == null)
            {
                try { catalog = ShootingAlmanacCatalog.Build(); }
                catch (InvalidOperationException error) { Debug.LogWarning(error.Message); }
            }
            RefreshCatalog(catalog);
        }
        private void RefreshCurrency()
        {
            int coins = GodCoins;
            if (coinBalance != null && (coins != lastDisplayedCoins || string.IsNullOrWhiteSpace(coinBalance.text)))
                coinBalance.text = $"诸神币：{coins}";
            lastDisplayedCoins = coins;
        }
        private void RequestPlantPurchase(PlantType type)
        {
            RestorePurchaseDialog();
            pendingPlant = type;
            pendingRoute = null;
            pendingTacticId = null;
            pendingPrice = ShootingAlmanacUnlocks.PlantCost;
            if (purchaseTitle != null) purchaseTitle.text = $"解锁基础植物：{AlmanacMgr.GetPlantName((int)type)}";
            if (purchaseMessage != null)
            {
                var p = catalog?.GetPlant(type);
                purchaseMessage.text = $"花费 {pendingPrice} 诸神币解锁 {AlmanacMgr.GetPlantName((int)type)} 及其首发路线。\n{p?.Role}";
            }
            if (purchaseBalance != null) purchaseBalance.text = $"当前诸神币：{GodCoins}  消耗：{pendingPrice}";
            if (purchaseError != null) purchaseError.text = string.Empty;
            if (purchaseConfirmButton != null)
            {
                purchaseConfirmButton.onClick.RemoveAllListeners();
                purchaseConfirmButton.onClick.AddListener(ConfirmPurchase);
                purchaseConfirmButton.interactable = GodCoins >= pendingPrice;
            }
            ShowPurchase();
        }
        private void RequestRoutePurchase(IReadOnlyList<PlantType> route)
        {
            if (route == null || route.Count == 0) return;
            RestorePurchaseDialog();
            pendingPlant = PlantType.Nothing;
            pendingRoute = route.ToArray();
            pendingTacticId = null;
            pendingPrice = ShootingAlmanacUnlocks.RouteCost;
            if (purchaseTitle != null) purchaseTitle.text = "解锁进化路线";
            if (purchaseMessage != null) purchaseMessage.text = $"花费 {pendingPrice} 诸神币解锁路线：{RouteName(route)}";
            if (purchaseBalance != null) purchaseBalance.text = $"当前诸神币：{GodCoins}  消耗：{pendingPrice}";
            if (purchaseError != null) purchaseError.text = string.Empty;
            if (purchaseConfirmButton != null)
            {
                purchaseConfirmButton.onClick.RemoveAllListeners();
                purchaseConfirmButton.onClick.AddListener(ConfirmPurchase);
                purchaseConfirmButton.interactable = GodCoins >= pendingPrice;
            }
            ShowPurchase();
        }
        private void RequestTacticPurchase(ShootingAlmanacEntry entry)
        {
            if (entry == null) return;
            RestorePurchaseDialog();
            pendingPlant = PlantType.Nothing;
            pendingRoute = null;
            pendingTacticId = entry.Id;
            pendingPrice = ShootingAlmanacUnlocks.TacticMaxCost;
            if (purchaseTitle != null) purchaseTitle.text = $"解锁满级战术：{entry.Title}";
            if (purchaseMessage != null) purchaseMessage.text = $"花费 {pendingPrice} 诸神币解锁终极战术【{entry.Title}】\n{entry.Description}";
            if (purchaseBalance != null) purchaseBalance.text = $"当前诸神币：{GodCoins}  消耗：{pendingPrice}";
            if (purchaseError != null) purchaseError.text = string.Empty;
            if (purchaseConfirmButton != null)
            {
                purchaseConfirmButton.onClick.RemoveAllListeners();
                purchaseConfirmButton.onClick.AddListener(ConfirmPurchase);
                purchaseConfirmButton.interactable = GodCoins >= pendingPrice;
            }
            FitTacticPurchaseDialog();
            ShowPurchase();
        }
        private static void ResetScroll(ScrollRect scroll)
        {
            if (scroll == null) return;
            Canvas.ForceUpdateCanvases();
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
        }
        public void ResetUnlockSource()
        {
            CancelPurchase();
            RefreshCatalog();
        }
        private void RestorePurchaseDialog()
        {
            if (!purchaseTextAdjusted || purchaseDialog == null || purchaseMessage == null) return;
            purchaseMessage.fontSize = purchasePreviousFontSize;
            purchaseMessage.enableAutoSizing = purchasePreviousAutoSizing;
            purchaseTextAdjusted = false;
        }
        private string RouteName(IReadOnlyList<PlantType> route) =>
            string.Join(" → ", route.Select(type => AlmanacMgr.GetPlantName((int)type)));
        private static bool SameRoute(IReadOnlyList<PlantType> first, IReadOnlyList<PlantType> second)
        {
            if (ReferenceEquals(first, second)) return true;
            if (first == null || second == null) return false;
            return first.SequenceEqual(second);
        }
        public void SelectCategory(ShootingAlmanacCategory category)
        {
            bool changed = category != SelectedCategory;
            SelectedCategory = category;
            foreach (var pair in categoryButtons)
                TintOption(pair.Value, pair.Key == category);
            BuildGroupedPage(changed);
            switch (category)
            {
                case ShootingAlmanacCategory.Expert:
                case ShootingAlmanacCategory.Tactics:
                    FilterGroups(groupSearchInput?.text);
                    break;
                case ShootingAlmanacCategory.Plants:
                    FilterRoots(searchInput?.text);
                    break;
                default:
                    FilterCategoryEntries(categorySearchInput?.text);
                    break;
            }
        }
        public void SelectEntry(string id)
        {
            var entry = catalog?.GetEntries(SelectedCategory).FirstOrDefault(item => item.Id == id);
            if (entry == null) return;
            SelectedEntryId = id;
            if (categoryTitle != null) categoryTitle.text = entry.Title;
            if (categorySummary != null) categorySummary.text = entry.Description;
        }
        public void SelectExpertBuff(string id)
        {
            if (catalog == null || string.IsNullOrEmpty(id)) return;
            SelectedExpertBuffId = id;
            var entries = catalog.GetEntries(ShootingAlmanacCategory.Expert);
            var entry = entries.FirstOrDefault(e => e != null && e.Id == id);
            if (entry == null) return;
            if (SelectedExpertPlant != PlantType.Nothing) expertSelections[SelectedExpertPlant] = id;
            foreach (var kv in expertOptionButtons) TintOption(kv.Value, string.Equals(kv.Key, id, StringComparison.Ordinal));
            if (groupDetailsTitle != null) groupDetailsTitle.text = entry.Title;
            if (groupDetailsSummary != null) groupDetailsSummary.text = $"{EntryMeta(entry)}\n{entry.Description}";
            ClearContent(groupDetailsContent);
            var plant = catalog.GetPlant(entry.RelatedPlantType);
            if (plant != null && groupDetailsContent != null)
            {
                foreach (var buff in plant.Buffs) CreateBuffEntry(entry.RelatedPlantType, buff, groupDetailsContent);
            }
            ResetScroll(groupDetailScroll);
        }
        public void SelectExpertPlant(PlantType type)
        {
            if (catalog == null) return;
            SelectedExpertPlant = type;
            foreach (var kv in expertCards) MarkSelected(kv.Value, kv.Key == type);
            ClearContent(groupEntriesContent);
            expertOptionButtons.Clear();
            var entries = catalog.GetEntries(ShootingAlmanacCategory.Expert)
                .Where(e => e != null && e.RelatedPlantType == type).ToList();
            if (groupTitle != null) groupTitle.text = AlmanacMgr.GetPlantName((int)type);
            var plant = catalog.GetPlant(type);
            if (groupSummary != null) groupSummary.text = plant != null ? plant.Role : InvitationDescription(ShootingAlmanacCategory.Expert);
            string firstId = null;
            foreach (var entry in entries)
            {
                if (firstId == null) firstId = entry.Id;
                var captured = entry;
                var btn = CreateOptionButton(groupEntriesContent, $"Expert {entry.Id}", entry.Title, EntryMeta(entry), () => SelectExpertBuff(captured.Id));
                if (btn != null) expertOptionButtons[entry.Id] = btn;
            }
            if (entries.Count > 0)
            {
                string pick = expertSelections.TryGetValue(type, out var prev) && expertOptionButtons.ContainsKey(prev) ? prev : firstId;
                SelectExpertBuff(pick);
            }
            else
            {
                ClearGroupedSelection("当前专家植物暂无专属词条");
            }
            ResetScroll(groupEntriesScroll);
        }
        public void SelectPlant(PlantType type)
        {
            var plant = catalog?.GetPlant(type);
            if (plant == null) return;
            SelectedPlant = type;
            if (selectedTitle != null) selectedTitle.text = plant.Name;
            if (selectedRole != null) selectedRole.text = plant.Role;
            if (buffSummary != null) buffSummary.text = $"增益 {plant.Buffs.Count}";
            ClearContent(buffsContent);
            foreach (var buff in plant.Buffs)
                CreateBuffEntry(type, buff);
            if (plant.Buffs.Count == 0)
            {
                foreach (var entry in catalog.GetEntries(ShootingAlmanacCategory.Other))
                {
                    var description = string.Join("\n", new[] { entry.Description, entry.Condition }
                        .Where(text => !string.IsNullOrWhiteSpace(text)));
                    CreateOptionButton(buffsContent, $"General {entry.Id}", entry.Title, description, () =>
                    {
                        if (buffSummary != null) buffSummary.text = entry.Title;
                        if (selectedRole != null) selectedRole.text = description;
                    });
                }
            }
            ResetScroll(buffScroll);
        }
        public void SelectRoot(PlantType root)
        {
            var plant = catalog?.GetPlant(root);
            if (plant == null) return;
            SelectedRoot = root;
            if (rootTitle != null) rootTitle.text = plant.Name;
            if (rootRole != null) rootRole.text = plant.Role;
            foreach (var option in rootCards) TintOption(option.Value, option.Key == root);
            ClearContent(routesContent);
            var routes = catalog.GetRoutes(root);
            if (routeSummary != null) routeSummary.text = $"路线 {routes.Count}";
            var initialPlant = root;
            for (int i = 0; i < routes.Count; ++i)
            {
                var route = routes[i];
                if (route.Count == 0) continue;
                var preview = route[route.Count - 1];
                for (int stage = route.Count - 1; stage >= 0; --stage)
                    if (catalog.GetPlant(route[stage])?.Buffs.Count > 0)
                    {
                        preview = route[stage];
                        if (initialPlant == root && plant.Buffs.Count == 0) initialPlant = preview;
                        break;
                    }
                string details = RouteName(route);
                if (unlocks != null && !unlocks.IsRouteUnlocked(route)) details += " · 待解锁";
                CreateOptionButton(routesContent, $"Route {i + 1}", $"路线 {i + 1}", details,
                    () => OnRouteCardClicked(root, route, preview));
            }
            ResetScroll(routeScroll);
            SelectPlant(initialPlant);
        }
        private void SelectTacticEntry(ShootingAlmanacEntry entry)
        {
            if (entry == null) return;
            SelectedEntryId = entry.Id;
            if (!string.IsNullOrEmpty(SelectedTacticGroup)) tacticSelections[SelectedTacticGroup] = entry.Id;
            foreach (var kv in expertOptionButtons) TintOption(kv.Value, string.Equals(kv.Key, entry.Id, StringComparison.Ordinal));
            if (groupDetailsTitle != null) groupDetailsTitle.text = entry.Title;
            if (groupDetailsSummary != null) groupDetailsSummary.text = $"{TacticEntryMeta(entry, IsEntryUnlocked(ShootingAlmanacCategory.Tactics, entry.Id))}\n{entry.Description}";
            ClearContent(groupDetailsContent);
            if (groupDetailsContent != null)
            {
                NewText(groupDetailsContent, entry.Description, 22f, TextAlignmentOptions.TopLeft);
                if (!string.IsNullOrWhiteSpace(entry.Condition))
                    NewText(groupDetailsContent, $"获取条件：{entry.Condition}", 20f, TextAlignmentOptions.TopLeft);
            }
            ResetScroll(groupDetailScroll);
        }
        public void SelectTacticGroup(string group)
        {
            if (catalog == null || string.IsNullOrEmpty(group)) return;
            SelectedTacticGroup = group;
            bool purchased = IsTacticGroupPurchased(group);
            foreach (var kv in tacticGroupButtons)
                TintTacticGroup(kv.Value, IsTacticGroupPurchased(kv.Key), string.Equals(kv.Key, group, StringComparison.Ordinal));

            ClearContent(groupEntriesContent);
            expertOptionButtons.Clear();
            var entries = catalog.GetEntries(ShootingAlmanacCategory.Tactics)
                .Where(e => e != null && string.Equals(e.Group, group, StringComparison.Ordinal))
                .OrderBy(e => e.Tier).ToList();
            if (groupTitle != null) groupTitle.text = group;
            if (groupSummary != null) groupSummary.text = $"{entries.Count} 条战术词条 · {TacticPurchaseStatus(purchased)}";

            ShootingAlmanacEntry first = null;
            foreach (var entry in entries)
            {
                if (first == null) first = entry;
                bool unlocked = IsEntryUnlocked(ShootingAlmanacCategory.Tactics, entry.Id);
                var captured = entry;
                var btn = CreateOptionButton(groupEntriesContent, $"Tactic {entry.Id}", entry.Title, TacticEntryMeta(entry, unlocked), () => OnTacticEntryClicked(captured));
                if (btn != null) expertOptionButtons[entry.Id] = btn;
            }
            if (first != null)
            {
                ShootingAlmanacEntry pick = null;
                if (tacticSelections.TryGetValue(group, out var savedId))
                    pick = entries.FirstOrDefault(e => e.Id == savedId);
                SelectTacticEntry(pick ?? first);
            }
            ResetScroll(groupEntriesScroll);
        }
        private static void SetEntryText(RectTransform view, string childName, string value)
        {
            if (view == null || string.IsNullOrEmpty(childName)) return;
            var target = view.Find(childName);
            if (target == null) return;
            target.gameObject.SetActive(!string.IsNullOrEmpty(value));
            var tmp = target.GetComponent<TextMeshProUGUI>();
            if (tmp != null) tmp.text = value ?? string.Empty;
        }
        public void SetUnlockSource(RogueShootingData data, Action persist)
        {
            useCustomUnlocks = data != null;
            customUnlockData = data;
            customPersist = persist;
            CancelPurchase();
            RefreshCatalog();
        }
        private void ShowPurchase()
        {
            confirmingPurchase = true;
            if (purchaseLayer != null)
            {
                purchaseLayer.SetActive(true);
                purchaseLayer.transform.SetAsLastSibling();
            }
            RefreshCurrency();
        }
        private static string TacticEntryMeta(ShootingAlmanacEntry entry, bool unlocked)
        {
            string baseMeta = EntryMeta(entry);
            return unlocked ? baseMeta : string.IsNullOrEmpty(baseMeta) ? "需购买解锁" : $"{baseMeta} · 需购买解锁";
        }
        private static string TacticPurchaseStatus(bool purchased)
        {
            return purchased ? "满级战术已解锁" : "满级战术待解锁";
        }
        private static void TintOption(Button button, bool selected)
        {
            if (button == null || button.image == null) return;
            button.image.color = selected ? new Color32(255, 236, 158, 255) : new Color32(242, 224, 176, 255);
        }
        private static void TintTacticGroup(Button button, bool purchased, bool selected)
        {
            if (button == null || button.image == null) return;
            if (selected)
                button.image.color = new Color32(255, 236, 158, 255);
            else if (!purchased)
                button.image.color = new Color32(215, 206, 188, 255);
            else
                button.image.color = new Color32(236, 240, 212, 255);
        }
        private void Update()
        {
            RefreshCurrency();
        }
    }
}
