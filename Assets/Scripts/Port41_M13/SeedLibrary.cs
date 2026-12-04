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

public class SeedLibrary : MonoBehaviour
{
    private const string TreasureCardGroup = "TreasureCards";
    private const string NormalCardGroup = "NormalCards";
    private const string ColorCardGroup = "ColorCards";
    private const string UltimateCardGroup = "UltimateCards";
    private const string AllCardGroup = "AllCards";
    private const string GardenCardGroup = "GardenCards";
    private const string TowerCardGroup = "TowerCards";
    private string activeGroupName = NormalCardGroup;
    private const int pageSize = 54;
    public static SeedLibrary Instance;
    public Board board;
    [Header("卡牌设置")]
    public RectTransform cardPagesContainer;
    public GameObject sampleGrid;
    [Header("翻页设置")]
    public UIButton lastPage;
    public UIButton nextPage;
    public Page page;
    [Header("安全箱设置")]
    public GameObject safeBox;
    public bool safeMode;
    public List<TextMeshProUGUI> safeText = new List<TextMeshProUGUI>();
    private readonly Dictionary<string, UIButton> buttons = new Dictionary<string, UIButton>();
    private readonly Dictionary<UIButton, SavedCardGroup> savedGroupPairs = new Dictionary<UIButton, SavedCardGroup>();
    private GameObject libraryCardPrefab;
    private CardUI packetTemplate;
    private bool groupsInitialized;

    public SeedLibrary()
    {
    }

    private void Awake()
    {
        Instance = this;
        if (board == null) board = Board.Instance;
        if (sampleGrid != null) sampleGrid.SetActive(false);
        if (cardPagesContainer != null)
        {
            cardPagesContainer.gameObject.SetActive(true);
            for (int i = 0; i < cardPagesContainer.childCount; i++)
                cardPagesContainer.GetChild(i).gameObject.SetActive(false);
        }
        bool isTower = board != null && board.boardTag.isTowerDefence;
        bool isGarden = board != null && board.boardTag.isGarden;
        bool isTreasure = board != null && board.boardTag.isTreasure;
        bool isExchange = board != null && board.boardTag.isExchange;

        if (!isTower && !isGarden && !isTreasure)
        {
            SetNormalCards().Forget();
            if (!isExchange) SetColorfulCards().Forget();
            if ((board != null && (board.isTravel || board.boardTag.isTravel) && Lawnf.TravelCurse()) || GameAPP.developerMode)
            {
                var cursePlants = TypeConfiguration.GetPlants(PlantCategory.CursePlants)
                    .OrderBy(id => id)
                    .Select(id => (PlantType)id)
                    .ToList();
                CreateNewTypeofCards("CurseCards", cursePlants, AttachDuplicateExtraCard, true, "诅咒植物").Forget();
            }
            ShowCards(NormalCardGroup);
        }
        else if (isTower)
        {
            EnsureTowerCards();
            ShowCards(TowerCardGroup);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void ChangeSafeMode()
    {
        safeMode = !safeMode;
        if (safeBox != null) safeBox.SetActive(safeMode);
        for (int i = 0; i < safeText.Count; i++)
            if (safeText[i] != null) safeText[i].text = safeMode ? "安全模式：开" : "安全模式：关";
    }

    internal void RefreshCount() => CountUpdate();

    internal static void SyncSlotVisuals(Transform slot)
    {
        if (slot == null) return;
        CardUI normal = null;
        CardUI extra = null;
        for (int i = 0; i < slot.childCount; i++)
        {
            var ch = slot.GetChild(i);
            if (ch != null && ch.TryGetComponent<CardUI>(out var c) && !c.isSelected)
            {
                if (c.isExtra) extra = c;
                else normal = c;
            }
        }
        if (normal != null)
        {
            if (extra != null)
            {
                extra.transform.SetSiblingIndex(Mathf.Min(1, slot.childCount - 1));
                extra.gameObject.SetActive(false);
            }
            normal.transform.SetAsLastSibling();
            normal.gameObject.SetActive(true);
            InGameHudControls.UseRootGraphic(normal.gameObject);
        }
        else if (extra != null)
        {
            extra.transform.SetAsLastSibling();
            extra.gameObject.SetActive(true);
            InGameHudControls.UseRootGraphic(extra.gameObject);
        }
    }

    private void CountUpdate()
    {
        var hud = ResolveHud();
        int cnt = hud != null && hud.UsesAuthoredHud
            ? hud.cardOnBank.Count(go => go != null)
            : (InGameUI.Instance?.Cards?.Count ?? 0);
        for (int i = 0; i < safeText.Count; i++)
            if (safeText[i] != null && !safeMode) safeText[i].text = $"已选卡牌 {cnt}";
    }

    private CardUI CreateCard(PlantType thePlantType, Transform parent)
    {
        if (parent == null) return null;
        int id = (int)thePlantType;
        if (id < 0 || (GameAPP.prePlantPrefab[id] == null && GameAPP.plantPrefab[id] == null)) return null;
        var hud = ResolveHud();
        if (libraryCardPrefab == null)
            libraryCardPrefab = Resources.Load<GameObject>("ui/cards/prefab/LibraryCard");

        if (libraryCardPrefab != null)
        {
            var slotGo = Instantiate(libraryCardPrefab, parent, false);
            slotGo.name = $"LibrarySlot_{id}";
            slotGo.SetActive(true);
            if (slotGo.TryGetComponent<Graphic>(out var slotGraphic))
                slotGraphic.raycastTarget = false;
            foreach (var col in slotGo.GetComponentsInChildren<Collider2D>(true))
                col.enabled = false;
            var card = slotGo.GetComponentInChildren<CardUI>(true);
            if (card == null)
            {
                Destroy(slotGo);
                return null;
            }
            if (!CardUI.TryGetEvolutionStats(id, out int cost, out float cooldown))
            {
                cost = 100;
                cooldown = 7.5f;
            }
            card.ConfigureLibrary(id, cost, cooldown, false, hud, slotGo, requiresUnlock: false, deferPortrait: false);
            card.ChangeCardSprite(thePlantType);
            card.ApplyExtraCardVisual(false);
            InGameHudControls.UseRootGraphic(card.gameObject);
            card.gameObject.SetActive(true);
            if (slotGo.transform.childCount > 0)
            {
                var packetBg = slotGo.transform.GetChild(0).gameObject;
                packetBg.SetActive(true);
                var bgIcon = packetBg.transform.Find("Icon")?.GetComponent<Image>();
                if (bgIcon != null)
                {
                    bgIcon.sprite = card.IconSprite;
                    bgIcon.preserveAspect = true;
                    bgIcon.rectTransform.localScale = Vector3.one;
                    bgIcon.rectTransform.sizeDelta = new Vector2(90f, 90f);
                    bgIcon.rectTransform.anchoredPosition = new Vector2(0f, 9f);
                }
                var bgCost = packetBg.transform.Find("Cost")?.GetComponent<TMP_Text>();
                if (bgCost != null)
                    bgCost.text = card.theSeedCost.ToString();
                foreach (var g in packetBg.GetComponentsInChildren<Graphic>(true))
                    g.raycastTarget = false;
            }
            return card;
        }

        if (packetTemplate == null)
            packetTemplate = Resources.Load<GameObject>("items/NormalCard")?.GetComponent<CardUI>();
        if (packetTemplate == null) return null;
        if (!CardUI.TryGetEvolutionStats(id, out int fallbackCost, out float fallbackCd))
        {
            fallbackCost = 100;
            fallbackCd = 7.5f;
        }
        var fallback = Instantiate(packetTemplate, parent, false);
        fallback.ConfigureLibrary(id, fallbackCost, fallbackCd, false, hud, parent.gameObject);
        fallback.ChangeCardSprite(thePlantType);
        fallback.ApplyExtraCardVisual(false);
        InGameHudControls.UseRootGraphic(fallback.gameObject);
        return fallback;
    }

    private void AttachDuplicateExtraCard(CardUI card)
    {
        if (card == null || card.parent == null || card.disabled) return;
        if (card.theSeedType == 245 || card.theSeedType == 240) return;
        if ((card.theSeedType == 250 || card.theSeedType == 256)
            && !(board != null && (board.boardTag.isSuperRandom || board.boardTag.isHappyRandom)))
            return;
        if (card.parent.GetComponentInChildren<CardUI>(true) == null) return;
        var extraCard = Instantiate(card, card.parent.transform, false);
        extraCard.name = $"{card.name.Trim()}_Extra";
        foreach (var col in extraCard.GetComponentsInChildren<Collider2D>(true))
            col.enabled = false;
        if (!CardUI.TryGetEvolutionStats(card.theSeedType, out int baseCost, out float cd))
        {
            baseCost = 100;
            cd = 7.5f;
        }
        extraCard.ConfigureLibrary(card.theSeedType, baseCost, cd, extra: true, ResolveHud(), card.parent,
            requiresUnlock: !card.CanSelectFromLibrary, deferPortrait: false);
        extraCard.ChangeCardSprite((PlantType)card.theSeedType);
        extraCard.ApplyExtraCardVisual(true);
        SyncSlotVisuals(card.parent.transform);
    }

    private Transform CreateCardContainer(string name)
    {
        if (cardPagesContainer == null) return transform;
        var exist = cardPagesContainer.Find(name);
        if (exist != null)
        {
            if (exist.GetComponent<Page>() == null) exist.gameObject.AddComponent<Page>();
            return exist;
        }
        var go = new GameObject(name, typeof(RectTransform), typeof(Page));
        go.layer = cardPagesContainer.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(cardPagesContainer, false);
        rt.localPosition = Vector3.zero;
        rt.localScale = Vector3.one;
        go.SetActive(false);
        return go.transform;
    }

    private Transform CreateCardPage(Transform container)
    {
        Transform p = container != null ? container : (cardPagesContainer != null ? cardPagesContainer : transform);
        if (sampleGrid != null)
        {
            var go = Instantiate(sampleGrid, p, false);
            go.name = $"Page_{p.childCount}";
            if (sampleGrid.transform is RectTransform src && go.transform is RectTransform dst)
            {
                dst.localScale = Vector3.one;
                dst.localRotation = Quaternion.identity;
                dst.pivot = src.pivot;
                dst.sizeDelta = src.sizeDelta;
                dst.position = src.position;
            }
            go.SetActive(true);
            return go.transform;
        }
        var pageGo = new GameObject($"Page_{p.childCount}", typeof(RectTransform), typeof(GridLayoutGroup));
        pageGo.transform.SetParent(p, false);
        return pageGo.transform;
    }

    private void CreateNewTypeofCards(string cardsTypeName, List<ZombieType> zombies, bool createButton, string buttonName)
    {
        if (zombies == null || zombies.Count == 0) return;
        Transform cont = CreateCardContainer(cardsTypeName);
        if (cont.childCount == 0) CreateCardPage(cont);
        if (createButton && !buttons.ContainsKey(cardsTypeName))
        {
            var btn = InGameUI.Instance?.GetButtonToShowPlant(buttonName, buttonName);
            if (btn != null)
            {
                buttons[cardsTypeName] = btn;
                btn.clickEvent ??= new UnityEvent();
                btn.clickEvent.RemoveAllListeners();
                btn.clickEvent.AddListener(() => ShowCards(cardsTypeName));
            }
        }
    }

    public UniTask CreateNewTypeofCards(string cardsTypeName, List<PlantType> plants, Action<CardUI> cardAction, bool createButton, string buttonName, bool isAsync = false, bool show = false)
    {
        if (plants == null || plants.Count == 0) return UniTask.CompletedTask;
        Transform cont = CreateCardContainer(cardsTypeName);
        if (cont.childCount == 0)
        {
            Transform currentPage = null;
            int cardsOnPage = pageSize;
            foreach (PlantType plant in plants)
            {
                if (cardsOnPage == pageSize)
                {
                    currentPage = CreateCardPage(cont);
                    cardsOnPage = 0;
                }
                var card = CreateCard(plant, currentPage);
                if (card == null) continue;
                cardAction?.Invoke(card);
                cardsOnPage++;
            }
            if (currentPage != null && cardsOnPage == 0)
            {
                currentPage.gameObject.SetActive(false);
                currentPage.SetParent(null, false);
                if (Application.isPlaying) Destroy(currentPage.gameObject);
                else DestroyImmediate(currentPage.gameObject);
            }
        }
        if (cont.TryGetComponent<Page>(out var pageComp))
            pageComp.Show(0);
        if (createButton && !buttons.ContainsKey(cardsTypeName))
        {
            var btn = InGameUI.Instance?.GetButtonToShowPlant(buttonName, buttonName);
            if (btn != null)
            {
                buttons[cardsTypeName] = btn;
                btn.clickEvent ??= new UnityEvent();
                btn.clickEvent.RemoveAllListeners();
                btn.clickEvent.AddListener(() => ShowCards(cardsTypeName));
            }
        }
        if (show) ShowCards(cardsTypeName);
        return UniTask.CompletedTask;
    }

    public void DeleteCards(string name)
    {
        if (cardPagesContainer == null) return;
        var t = cardPagesContainer.Find(name);
        if (t != null) Destroy(t.gameObject);
    }

    public void HideCards(string name)
    {
        if (cardPagesContainer == null) return;
        var t = cardPagesContainer.Find(name);
        if (t != null) t.gameObject.SetActive(false);
    }

    private void InitCardGroup()
    {
        if (groupsInitialized) return;
        groupsInitialized = true;
        var list = GameAPP.config?.savedCardGroups;
        if (list == null) return;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null && !string.IsNullOrEmpty(list[i].name))
                RegisterGroupButton(list[i].name, list[i]);
        }
    }

    private void EnsureTowerCards()
    {
        if (cardPagesContainer == null) return;
        var existing = cardPagesContainer.Find(TowerCardGroup);
        if (existing != null && existing.GetComponentsInChildren<CardUI>(true).Length > 0)
        {
            if (existing.GetComponent<Page>() == null) existing.gameObject.AddComponent<Page>();
            return;
        }
        var list = TowerData.UnlockPlantLevel != null ? TowerData.UnlockPlantLevel.Keys.ToList() : new List<PlantType>();
        if (list.Count == 0)
        {
            foreach (int id in CoreEnums.baiscPlants) list.Add((PlantType)id);
        }
        CreateNewTypeofCards(TowerCardGroup, list, null, false, "塔防植物", false, true);
    }
public Transform LateCreateCardPage(string name)
    {
        return CreateCardPage(CreateCardContainer(name));
    }
    private void OnCreateUltimateCard(CardUI card)
    {
        if (card == null) return;
        bool unlocked = GameAPP.developerMode
            || CreatePlant.Instance == null
            || !CreatePlant.Instance.LimTravelWithMessage(card.theSeedType, false);
        card.disabled = !unlocked;
        if (!unlocked)
        {
            card.SetLibraryUnlockCheck(_ => false);
            ApplyLockedSlotVisual(card);
        }
    }
public void OnStartGame()
    {
        var cards = InGameUI.Instance?.Cards;
        if (cards != null)
        {
            GameAPP.lastCards.Clear();
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null)
                    GameAPP.lastCards.Add(new GameAPP.LastCards { theSeedType = cards[i].theSeedType, isExtra = cards[i].isExtra });
            }
        }
        gameObject.SetActive(false);
    }
private void RegisterGroupButton(string name, SavedCardGroup group)
    {
        if (string.IsNullOrEmpty(name) || group == null) return;
        var ui = InGameUI.Instance;
        var btn = ui != null ? (ui.GetButtonSelectGroup(name, name) ?? ui.GetButtonToShowPlant(name, name)) : null;
        if (btn == null) return;
        savedGroupPairs[btn] = group;
        var hit = btn.HitGraphic;
        if (hit != null)
        {
            hit.raycastTarget = true;
            UISafeAreaAdapter.EnsureTouchTarget(hit);
        }
        var label = btn.transform.Find("text")?.GetComponent<Graphic>();
        if (label != null) label.raycastTarget = false;
        var removeTf = btn.transform.Find("Remove");
        if (removeTf != null)
        {
            removeTf.gameObject.SetActive(true);
            if (removeTf.TryGetComponent<UIButton>(out var removeBtn))
            {
                var rHit = removeBtn.HitGraphic;
                if (rHit != null)
                {
                    rHit.raycastTarget = true;
                    UISafeAreaAdapter.EnsureTouchTarget(rHit);
                }
                foreach (var childImg in removeTf.GetComponentsInChildren<Graphic>(true))
                    if (childImg != rHit) childImg.raycastTarget = false;
                removeBtn.clickEvent ??= new UnityEvent();
                removeBtn.clickEvent.RemoveAllListeners();
                removeBtn.clickEvent.AddListener(() => RemoveCardGroup(btn));
            }
        }
        btn.clickEvent ??= new UnityEvent();
        btn.clickEvent.RemoveAllListeners();
        btn.clickEvent.AddListener(() =>
        {
            if (group.savedCards == null) return;
            var hud = ResolveHud();
            if (hud != null && hud.UsesAuthoredHud)
            {
                foreach (var go in hud.cardOnBank.ToArray())
                    if (go != null) hud.RemoveCardFromBank(go);
                foreach (var sc in group.savedCards)
                {
                    if (sc == null) continue;
                    CardUI existing = null;
                    if (hud.Bottom != null)
                    {
                        foreach (var candidate in hud.Bottom.GetComponentsInChildren<CardUI>(true))
                        {
                            if (candidate != null && !candidate.isSelected
                                && candidate.theSeedType == (int)sc.plantType && candidate.isExtra == sc.extra)
                            {
                                existing = candidate;
                                break;
                            }
                        }
                    }
                    if (existing != null)
                    {
                        hud.AddCardToBank(existing.gameObject);
                    }
                    else
                    {
                        var created = hud.CreateAndAddCard((int)sc.plantType, true, true, reuseExisting: false);
                        if (created != null)
                        {
                            created.isExtra = sc.extra;
                            if (sc.extra)
                            {
                                created.theSeedCost *= 2;
                                created.ApplyExtraCardVisual(true);
                            }
                            created.gameObject.name = sc.extra
                                ? $"PreSelectCard_{(int)sc.plantType}_Extra"
                                : $"PreSelectCard_{(int)sc.plantType}";
                        }
                    }
                }
            }
            else if (ui != null)
            {
                foreach (var c in ui.Cards.ToList()) ui.RemoveCardFromBank(c);
                var destination = cardPagesContainer != null ? CreateCardContainer(name) : transform;
                foreach (var sc in group.savedCards)
                {
                    if (sc == null) continue;
                    var card = CreateCard(sc.plantType, destination);
                    if (card != null)
                    {
                        card.isExtra = sc.extra;
                        ui.AddCardToBank(card, true);
                    }
                }
            }
            CountUpdate();
        });
    }
public void RemoveCardGroup(UIButton groupButton)
    {
        if (groupButton == null) return;
        if (savedGroupPairs.TryGetValue(groupButton, out var g))
        {
            GameAPP.config?.savedCardGroups?.Remove(g);
            savedGroupPairs.Remove(groupButton);
            SaveInfo.Instance?.SavePlayerData();
        }
        if (Application.isPlaying) Destroy(groupButton.gameObject);
        else DestroyImmediate(groupButton.gameObject);
    }
    public void SaveCardGroup()
    {
        GameAPP.config ??= new GameConfig();
        GameAPP.config.EnsureDefaults();
        var groups = GameAPP.config.savedCardGroups;
        if (groups.Count >= 9)
        {
            InGameText.Instance?.ShowText("自定义卡组数量已达上限", 2.5f, -400f);
            return;
        }
        var selected = new List<CardUI>();
        var hud = ResolveHud();
        if (hud != null && hud.UsesAuthoredHud && hud.cardOnBank != null)
        {
            foreach (var go in hud.cardOnBank)
                if (go != null && go.TryGetComponent<CardUI>(out var card)) selected.Add(card);
        }
        if (selected.Count == 0 && InGameUI.Instance?.Cards != null)
        {
            foreach (var card in InGameUI.Instance.Cards)
                if (card != null) selected.Add(card);
        }
        if (selected.Count == 0)
        {
            InGameText.Instance?.ShowText("请先选择至少一张卡牌", 2.5f, -400f);
            return;
        }
        int num = groups.Count + 1;
        while (groups.Any(g => g != null && g.name == $"卡组{num}")) num++;
        string groupName = $"卡组{num}";
        var group = new SavedCardGroup { name = groupName, savedCards = new List<SavedCard>() };
        foreach (var card in selected)
            group.savedCards.Add(new SavedCard { plantType = (PlantType)card.theSeedType, extra = card.isExtra });
        groups.Add(group);
        RegisterGroupButton(groupName, group);
        SaveInfo.Instance?.SavePlayerData();
        GameAPP.PlaySound(26);
        InGameText.Instance?.ShowText($"成功保存{selected.Count}张卡牌至自定义卡组中", 2.5f, -400f);
    }
    private UniTask SetAllCards()
    {
        var all = EvolutionCardIndex.GetRegisteredIds().Select(id => (PlantType)id).ToList();
        return CreateNewTypeofCards(AllCardGroup, all, AttachDuplicateExtraCard, true, "全部植物");
    }

    internal UniTask SetColorfulCards()
    {
        var specials = TypeConfiguration.GetPlants(PlantCategory.SpecialCardPlants);
        var set = new HashSet<int>();
        var list = new List<PlantType>();
        if (specials != null)
        {
            foreach (int id in specials)
            {
                if (set.Add(id)) list.Add((PlantType)id);
            }
        }
        foreach (int id in new[] { 1109, 227 })
        {
            if ((GameAPP.prePlantPrefab[id] != null || GameAPP.plantPrefab[id] != null) && set.Add(id))
                list.Add((PlantType)id);
        }
        if ((Lawnf.TravelAdvanced((AdvBuff)5002) || GameAPP.developerMode)
            && (GameAPP.prePlantPrefab[300] != null || GameAPP.plantPrefab[300] != null)
            && set.Add(300))
        {
            list.Add((PlantType)300);
        }
        return CreateNewTypeofCards(ColorCardGroup, list, card => { ApplyBasicPlantLock(card); AttachDuplicateExtraCard(card); }, true, "彩卡植物");
    }

    public UniTask SetNormalCards()
    {
        var added = new HashSet<int>();
        var basics = new List<PlantType>();
        foreach (AdvantureCardLayout slot in ((AdvantureCardLayout[])Enum.GetValues(typeof(AdvantureCardLayout))).OrderBy(s => (int)s))
        {
            if (slot.TryConvertTo<PlantType>(out var pt))
            {
                int id = (int)pt;
                if (added.Add(id))
                    basics.Add(pt);
            }
        }
        foreach (int id in CoreEnums.baiscPlants.OrderBy(x => x))
        {
            if (added.Add(id)) basics.Add((PlantType)id);
        }
        foreach (int id in CoreEnums.nightSnowPlants.OrderBy(x => x))
        {
            if (added.Add(id)) basics.Add((PlantType)id);
        }
        PlantDataManager.UpdateUnlockStatus(); // unlocks can come from mini-games/Survival, not only Adventure
        return CreateNewTypeofCards(NormalCardGroup, basics, card => { ApplyBasicPlantLock(card); AttachDuplicateExtraCard(card); }, true, "普通植物");
    }

    private static readonly Color LockedCardTint = new Color(0.4f, 0.4f, 0.4f, 1f);

    // Basic plants unlock through Adventure progress (PlantDataManager holds the per-level rules),
    // matching the PC game. Modes that grant every plant keep the full roster.
    private void ApplyBasicPlantLock(CardUI card)
    {
        if (card == null || GameAPP.developerMode || UIMgr.UsesEasyTravel(board)) return;
        if (board != null && board.boardTag.allCards) return;
        if (GameAPP.theBoardType == (int)LevelType.StarAdvanture) return;

        card.SetLibraryUnlockCheck(PlantDataManager.IsUnlocked);
        if (card.CanSelectFromLibrary) return;

        ApplyLockedSlotVisual(card);
    }

    private static void ApplyLockedSlotVisual(CardUI card)
    {
        GameObject slot = card.parent != null ? card.parent : card.gameObject;
        foreach (var img in slot.GetComponentsInChildren<Image>(true))
            img.color = LockedCardTint;
        if (slot.transform.childCount > 0)
        {
            var bgCost = slot.transform.GetChild(0).Find("Cost")?.GetComponent<TMP_Text>();
            if (bgCost != null) bgCost.text = "未解锁";
        }
    }

    public CardUI SetTreasureCard(TreasureCardData data, Transform targetPage)
    {
        if (data == null || targetPage == null) return null;
        var card = CreateCard(data.thePlantType, targetPage);
        if (card != null)
        {
            card.data = data;
            card.Durability = data.durability;
            card.MaxDurability = data.maxDurability;
        }
        return card;
    }

    private void SetTreasureCards()
    {
        if (TreasureData.treasureCards == null) return;
        var cont = CreateCardContainer(TreasureCardGroup);
        var pg = cont.childCount > 0 ? cont.GetChild(0) : CreateCardPage(cont);
        foreach (var cd in TreasureData.treasureCards)
        {
            if (cd != null && !cd.inGraden) SetTreasureCard(cd, pg);
        }
        if (cont.TryGetComponent<Page>(out var pageComp)) pageComp.Show(0);
    }

    public void SetUltimateCards()
    {
        var ultis = EvolutionCardIndex.GetRegisteredIds()
            .Where(id => EvolutionCardIndex.IsAdvanced(id) && id != 5001)
            .Select(id => (PlantType)id)
            .ToList();
        CreateNewTypeofCards(UltimateCardGroup, ultis, card => { OnCreateUltimateCard(card); AttachDuplicateExtraCard(card); }, true, "究极植物");
    }

    public void ShowCards(string name)
    {
        activeGroupName = name;
        if (cardPagesContainer == null) return;
        Transform matched = null;
        for (int i = 0; i < cardPagesContainer.childCount; i++)
        {
            var ch = cardPagesContainer.GetChild(i);
            if (ch == null) continue;
            bool hit = ch.name == name;
            ch.gameObject.SetActive(hit);
            if (hit) matched = ch;
        }
        if (matched == null && cardPagesContainer.childCount > 0)
        {
            matched = cardPagesContainer.GetChild(0);
            matched.gameObject.SetActive(true);
            activeGroupName = matched.name;
        }
        if (matched != null)
        {
            page = matched.GetComponent<Page>();
            if (page == null)
            {
                page = matched.gameObject.AddComponent<Page>();
            }
            page.Show(page.Current);
            BindPageButtons();
        }
        HighlightTabs();
    }

    private void BindPageButtons()
    {
        if (page == null) return;
        if (lastPage != null)
        {
            lastPage.gameObject.SetActive(true);
            lastPage.clickEvent ??= new UnityEvent();
            lastPage.clickEvent.RemoveAllListeners();
            lastPage.clickEvent.AddListener(() => { page?.LastPage(); CountUpdate(); });
        }
        if (nextPage != null)
        {
            nextPage.gameObject.SetActive(true);
            nextPage.clickEvent ??= new UnityEvent();
            nextPage.clickEvent.RemoveAllListeners();
            nextPage.clickEvent.AddListener(() => { page?.NextPage(); CountUpdate(); });
        }
    }

    private void HighlightTabs()
    {
        foreach (var kv in buttons)
        {
            var btn = kv.Value;
            if (btn == null) continue;
            bool selected = kv.Key == activeGroupName;
            if (btn.HitGraphic != null)
                btn.HitGraphic.color = selected ? new Color32(255, 224, 148, 255) : Color.white;
        }
    }

    private void Start()
    {
        if (board == null) board = Board.Instance;
        if (board != null && board.boardTag.isTreasure)
        {
            SetTreasureCards();
            ShowCards(TreasureCardGroup);
        }
        else if (board != null && board.boardTag.isGarden)
        {
            if (InGameUI.Instance?.showCardLayout != null)
            {
                foreach (Transform ch in InGameUI.Instance.showCardLayout)
                    ch.gameObject.SetActive(false);
            }
            var plants = ZenGarden.GardenUI.Data?.allPlants != null
                ? ZenGarden.GardenUI.Data.allPlants.Where(p => p != null).Select(p => p.thePlantType).Distinct().ToList()
                : new List<PlantType>();
            CreateNewTypeofCards(GardenCardGroup, plants, null, true, "花园植物", false, true);
        }
        else
        {
            if (board != null && board.boardTag.allCards || GameAPP.developerMode)
                SetAllCards().Forget();
            bool hasUlti = GameAPP.developerMode || UIMgr.UsesEasyTravel(board);
            if (hasUlti && (board == null || (!board.boardTag.isTowerDefence && !board.boardTag.isExchange)))
                SetUltimateCards();
        }
        if (board == null || (!board.boardTag.isTreasure && !board.boardTag.isTowerDefence))
            InitCardGroup();
        ShowCards(activeGroupName);
        CountUpdate();
    }

    private InGameUIMgr ResolveHud()
    {
        var parentHud = GetComponentInParent<InGameUIMgr>();
        return parentHud != null ? parentHud : InGameUIMgr.Instance;
    }
}
