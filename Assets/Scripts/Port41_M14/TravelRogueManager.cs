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
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;

public class TravelRogueManager : MonoBehaviour
{
    public class CardGainEffect
    {
    public Vector3 origin;
    public TravelRogueCardData card;
    public int quality;
    
    public CardGainEffect() { }
    
    }

    public class ItemGainEffect
    {
    public TravelRogueEquipmentId id;
    public string source;
    public bool tool;
    public int ordinal;
    public int quality;
    public Vector3 origin;
    
    public ItemGainEffect() { }
    
    }

    public sealed class PlantSyncCard
    {
    public TravelRogueCardData card;
    public TravelRoguePlantData snapshot;
    public int sunCost;
    
    public PlantSyncCard() { }
    
    }

    public sealed class PlantSyncTarget
    {
    public Plant plant;
    public TravelRoguePlant component;
    public List<PlantSyncCard> cards;
    
    public PlantSyncTarget() { }
    
    }

    public static TravelRogueManager Instance;
    private static TravelRogueRunData run;
    private static readonly Dictionary<TravelRogueEquipmentId, Sprite> equipmentIcons = new Dictionary<TravelRogueEquipmentId, Sprite>();
    private static readonly HashSet<ZombieType> rangedSpawns;
    private static readonly HashSet<ZombieType> rewardSpawns;
    private Board board;
    private MultipleChoiceMenu3 menu;
    private TravelRoguePreparation preparation;
    private bool bossSpawned;
    private bool transitioning;
    private bool enteredRun;
    private bool combatReady;
    private bool roundIncomeSettled;
    private bool victoryAwardSpawned;
    private readonly Dictionary<int, CardUI> cardViews = new Dictionary<int, CardUI>();
    private readonly List<int> removedCardViews = new List<int>();
    private readonly CardUI[] activeCardSlots;
    private int checkpointMaxRound;
    private readonly HashSet<int> scaledZombies;
    private readonly List<PlantType>[] plantPools;
    private float debugCombatSpeed;
    private MultipleChoiceMenu difficultyMenu;
    private bool applyingShopExperience;
    private float hexClock;
    private float hexClockSaveElapsed;
    private int lastHexTimerSecond;
    private readonly HashSet<TravelRogueEquipmentId> investmentEquipmentKinds;
    private TravelRogueRunData itemGainRun;
    private readonly Dictionary<TravelRogueEquipmentId, int> itemGainCounts = new Dictionary<TravelRogueEquipmentId, int>();
    private readonly Dictionary<TravelRogueEquipmentId, int> currentItemGainCounts = new Dictionary<TravelRogueEquipmentId, int>();
    private Vector3 itemGainOrigin;
    private int itemGainOriginFrame;
    private CardUI heldPlantSyncCard;
    private float previousManualSyncTimeScale;
    private int previousManualSyncStatus;
    public bool ManualPlantSynchronization { get; private set; }
    private UIButton plantSyncButton;
    private TMP_Text plantSyncCostLabel;
    private bool autoPlantSyncAvailable;
    private bool plantSyncCardsDirty;
    private bool plantSyncPlanDirty;
    private long plantSyncSunCost;
    private long displayedPlantSyncCost;
    private readonly List<PlantSyncCard> plantSyncCards = new List<PlantSyncCard>();
    private readonly List<PlantSyncTarget> plantSyncTargets = new List<PlantSyncTarget>();
    private readonly List<Plant> plantSyncPlants = new List<Plant>();
    private readonly List<bool> plantSyncLiving = new List<bool>();
    private readonly int[] availablePlantCounts;
    private readonly HashSet<PlantType> shopPlants;
    private readonly HashSet<PlantType> shopExcludedPlants;
    private readonly HashSet<PlantType> ownedShopPlantTypes;
    private readonly List<PlantType> ownedShopPlants = new List<PlantType>();
    private MultipleChoiceMenu3 shopEntryMenu;
    private TravelRogueShopAnimator shopAnimator;
    private GameObject shopEntryBlocker;
    private bool shopEntering;
    private bool shopExiting;
    private bool shopRefreshing;
    private bool shopPresented;
    private bool showingShop;
    private int shopInputReleasedFrame;
    private TravelRogueShopOddsPopup shopOddsPopup;
    private TravelRogueEquipmentPopup optionEquipmentPopup;

    private bool ChoicePending => run != null && run.choices != null && run.choices.Count > 0;
    private TravelRogueConfig Config => TravelRogueConfig.Instance;
    public int CurrentBenchLimit => run?.BenchLimit ?? TravelRogueRunData.benchCapacity;
    public static TravelRogueNode CurrentNode => run != null ? NodeAt(run.nodeIndex) : TravelRogueNode.Battle;
    public bool DebugReady => Instance == this && run != null && (board != null || Board.Instance != null);
    public TravelRoguePlantData HeldPlantSyncSnapshot { get; private set; }
    public PlantType HeldPlantSyncType { get; private set; }
    private TravelRogueHexState HexState => run != null ? (run.hexState ?? (run.hexState = new TravelRogueHexState())) : null;
    public TravelRoguePlant HoveredPlantSyncTarget { get; private set; }
    private bool InvestmentChoicePending => InvestmentState?.choices != null && InvestmentState.choices.Count > 0;
    public float InvestmentGlobalDamageAmplification
    {
        get
        {
            if (run == null) return 0f;
            float bonus = 0f;
            if (run.HasHex(HexType.胜利还是胜利)) bonus += Mathf.Max(0, run.winStreak) * 0.05f;
            if (run.HasHex(HexType.和平手枪祝福)) bonus += 0.3f;
            if (run.HasHex(HexType.价值投资彩)) bonus += Mathf.Min(1.5f, (board != null ? board.thePoints : 0f) / 10000f * 0.15f);
            return bonus;
        }
    }
    private bool InvestmentPreservesStreak => run != null && (run.HasHex(HexType.基本保障) || run.HasHex(HexType.超级小推车保护));
    private bool InvestmentPurchaseAllowed => run == null || !run.HasHex(HexType.躺平);
    private bool InvestmentRefreshAllowed => run == null || !run.HasHex(HexType.武力刷新) || run.freeRefreshes > 0;
    private TravelRogueInvestmentState InvestmentState => run != null ? (run.investmentState ?? (run.investmentState = new TravelRogueInvestmentState())) : null;
    public static bool IsLevel => GameLevel.LevelManager.TryGetLevelData(out var ld) && ld is TravelRogueLevelData;
    private bool ItemChoicePending => run?.itemChoice != null && run.itemChoice.item != TravelRogueEquipmentId.None;
    public static string LevelName => run != null ? $"异界远征 {NodeNumber(run.nodeIndex)} - {NodeName(CurrentNode)}" : "异界远征";
    private int MaximumInterest
    {
        get
        {
            int cap = Config != null ? Config.interestCap : 500;
            if (run?.HasHex(HexType.开源节流) == true) cap = Mathf.Max(cap, 900);
            if (run?.HasHex(HexType.利息上调) == true) cap = Mathf.Max(cap, 1000);
            return cap;
        }
    }
    public MultipleChoiceMenu3 Menu => menu;
    private bool PlantSynchronizationAllowed => run != null && (run.phase == TravelRoguePhase.Shop || run.phase == TravelRoguePhase.Opening || run.phase == TravelRoguePhase.Intermission);
    private bool PrismaticEquipmentChoicePending => PrismaticState != null && PrismaticState.endorsement == TravelRogueEquipmentId.None && run != null && run.HasHex(HexType.独家代言);
    private TravelRoguePrismaticInvestmentState PrismaticState => run != null ? (run.prismaticInvestmentState ?? (run.prismaticInvestmentState = new TravelRoguePrismaticInvestmentState())) : null;
    private float PrismaticStreakMultiplier => run != null && run.HasHex(HexType.伟大征服) ? 3f : 1f;
    private float PrismaticZombieDifficultyMultiplier => run != null && run.HasHex(HexType.伟大征服) ? 1f + 0.1f * run.winStreak : 1f;
    public static TravelRogueRunData Run => run;
    public bool ShopEntering => shopEntering;
    public bool ShopExiting => shopExiting;
    public static bool ShopInputBlocked => Instance != null && (Instance.shopEntering || Instance.shopExiting || Instance.shopRefreshing);
    public bool ShopRefreshing => shopRefreshing;
    private int Stage => run != null && Config != null ? Config.StageAt(run.nodeIndex) : 1;
    private string Wallet => $"积分:{(board != null ? Mathf.RoundToInt(board.thePoints) : 0)}  血量:{(run != null ? run.health : 0)}/{(run != null ? run.maxHealth : 100)}  商店Lv.{ (run != null ? run.shopLevel : 1) }";

    public TravelRogueManager()
    {
        activeCardSlots = new CardUI[14];
        plantPools = new List<PlantType>[4];
        availablePlantCounts = new int[4];
        shopPlants = new HashSet<PlantType>();
        shopExcludedPlants = new HashSet<PlantType>();
        ownedShopPlantTypes = new HashSet<PlantType>();
        scaledZombies = new HashSet<int>();
        investmentEquipmentKinds = new HashSet<TravelRogueEquipmentId>();
    }
    private void AddHexGift(int quality)
    {
        if (run == null) return;
        int q = Mathf.Clamp(quality, 1, 5);
        var reward = Config != null ? Config.RollGiftReward(q) : null;
        var g = new TravelRogueGiftData
        {
            id = ++run.nextId,
            quality = q,
            kind = reward != null ? reward.kind : TravelRogueGiftRewardKind.Points,
            amount = reward != null ? UnityEngine.Random.Range(reward.amount, Mathf.Max(reward.amount, reward.maxAmount) + 1) : 200 * q,
            item = reward != null ? reward.item : TravelRogueEquipmentId.BasicEquipmentBox
        };
        PrepareGiftReward(g, reward?.quality ?? q);
        if (run.gifts == null) run.gifts = new List<TravelRogueGiftData>();
        run.gifts.Add(g);
    }
    public void AdvanceNode()
    {
        EnterNextNode();
    }
    private void AdvancePreparedNode()
    {
        EnterNextNode();
    }
    private bool OwnsBoard(Board owner)
    {
        return Instance == this && board != null && board == Board.Instance && board == owner;
    }

    private void ApplyCatShop()
    {
        if (run?.offers == null) return;
        RollShopOffers(5, 3, true, false, false);
    }
    private void ApplyHexSelection(HexType hex)
    {
        if (run == null) return;
        OnInvestmentSelected(hex);
        OnPrismaticInvestmentSelected(hex);
        switch ((int)hex)
        {
            case (int)HexType.买断制:
                if (board != null) board.thePoints += 1500;
                break;
            case (int)HexType.伟大征服:
                GrantInvestmentExperience(12);
                break;
            case (int)HexType.全都要银:
            case (int)HexType.全都要金:
                InvestmentState.extraSupplyReduction += 2;
                InvestmentState.supplyAllRemaining += hex == HexType.全都要金 ? 2 : 1;
                break;
            case (int)HexType.好运来:
                GrantRandomEquipment(true, 2);
                break;
            case (int)HexType.经验到账:
                GrantInvestmentExperience(10);
                break;
            case (int)HexType.和平手枪祝福:
                GrantEquipment(TravelRogueEquipmentId.TacticalHandCannon, false);
                break;
            case (int)HexType.生命之花祝福:
                GrantEquipment(TravelRogueEquipmentId.LifeFlower, false);
                break;
            case (int)HexType.量产型装甲祝福:
                GrantEquipment(TravelRogueEquipmentId.TacticalShield, false);
                break;
            case 100:
                if (board != null) board.thePoints += 1000f;
                break;
            case 103:
                for (int i = 0; i < 3; i++)
                {
                    var u = RollCardWithQuality(4);
                    if (u != null) run.ForceReceiveCard(u);
                }
                if (run.items == null) run.items = new List<TravelRogueEquipmentId>();
                run.items.Add(TravelRogueEquipmentId.UltimateImitater);
                run.freeRefreshes += 4;
                break;
            case 104:
                if (board != null) board.thePoints += (Stage == 2 ? 2600f : 4500f);
                break;
            case 105:
                ApplyCatShop();
                break;
            case 107:
                run.freeRefreshes += 1437;
                if (HexState != null) HexState.rapidRefreshRemaining = 30f;
                hexClock = Time.realtimeSinceStartup;
                hexClockSaveElapsed = 0f;
                break;
            case 109:
                AddHexGift(3);
                break;
            case 111:
                if (board != null) board.thePoints += Mathf.Max(0, run.maxHealth - run.health) * 100f;
                break;
            case 113:
                if (HexState != null) HexState.wholesalePending = true;
                break;
            case 114:
                if (board != null)
                {
                    int oldH = run.health;
                    int newH = Mathf.Max(1, Mathf.FloorToInt(board.thePoints / 100f));
                    run.health = newH;
                    run.maxHealth = Mathf.Max(run.maxHealth, run.health);
                    board.thePoints = oldH * 100f;
                }
                break;
            case 115:
                if (run.items == null) run.items = new List<TravelRogueEquipmentId>();
                run.items.Add(TravelRogueEquipmentId.BasicEquipmentBox);
                if (HexState != null) HexState.supplyBoxesRemaining = 5;
                break;
            case 116:
                for (int i = 0; i < 2; i++) GrantEquipment(RandomEquipmentOfGrade(false), false, false);
                break;
            case 118:
                if (run.items == null) run.items = new List<TravelRogueEquipmentId>();
                run.items.Add(TravelRogueEquipmentId.LuckyBuffToken);
                break;
            case 119:
                if (run.items == null) run.items = new List<TravelRogueEquipmentId>();
                run.items.Add(TravelRogueEquipmentId.LuckyBuffToken);
                if (board != null) board.thePoints += 2000f;
                break;
            case 202301:
                float proceeds = LiquidateInvestmentCards(2);
                if (board != null) board.thePoints += proceeds;
                InvestmentState.freePurchases += 6;
                break;
        }
        UpdateLevelText();
    }
    private bool ApplyInvestmentExperience()
    {
        if (InvestmentState == null || applyingShopExperience) return false;
        applyingShopExperience = true;
        bool upgraded = false;
        try
        {
            while (run.shopLevel < 9 && InvestmentState.upgradeCredit >= ShopUpgradeBaseCost())
            {
                InvestmentState.upgradeCredit -= ShopUpgradeBaseCost();
                RaiseShopLevel();
                upgraded = true;
            }
        }
        finally { applyingShopExperience = false; }
        return upgraded;
    }
    private bool ApplyShopQualityFloor(TravelRogueCardData card)
    {
        if (card == null || run == null) return false;
        int minQ = HasPrismaticCard(card.plant) ? 4 : 1;
        if (card.quality < minQ)
        {
            card.quality = minQ;
            if (Config != null) card.price = Config.CardPrice(PlantGroup(card.plant), card.quality);
            return true;
        }
        return false;
    }
    private void ApplySpawnPlan(bool forCombat)
    {
        if (run == null) return;
        var plan = GetSpawnPlan(run.nodeIndex);
        if (plan == null) return;
        run.spawnPlan = plan.waves;
        run.spawnPlanNode = run.nodeIndex;
        run.spawnTypes = SpawnPool();
    }
    private static List<object> AvailablePlantBuffs(PlantType plant)
    {
        return (int)plant < 0 ? new List<object>() : new List<object> { 1, 2, 3 };
    }
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        board = GetComponent<Board>();
        if (board == null) board = Board.Instance;
        if (board != null && board.gameObject.GetComponent<TravelRogueEquipmentRuntime>() == null)
            board.gameObject.AddComponent<TravelRogueEquipmentRuntime>();
        EventManager.AddListener_obj(GameEvent.OnZombieSpawn, OnZombieSpawn, this);
    }
    private void BeginShopEntry()
    {
        if (menu == null) return;
        shopPresented = true;
        PlayShopAnimation("Enter", null);
    }
    private bool BeginShopRefresh() => run?.phase == TravelRoguePhase.Shop && RefreshShop();
    private void BuildPlantPools()
    {
        for (int i = 0; i < 4; i++)
        {
            if (plantPools[i] == null) plantPools[i] = new List<PlantType>();
            else plantPools[i].Clear();
        }
        if (GameAPP.plantPrefab != null)
        {
            foreach (PlantType pt in Enum.GetValues(typeof(PlantType)))
            {
                int id = (int)pt;
                if (id < 0 || GameAPP.plantPrefab[id] == null) continue;
                if (TypeMgr.IsWaterPlant(pt) || TypeMgr.RedPlant.Contains(pt)) continue;
                if (!Lawnf.IsBasicPlant(id) && !Lawnf.IsSuperPlant(id) && !Lawnf.IsUltiPlant(id) && !MixData.TryGetParents(id, out _, out _))
                    continue;
                if (PlantDataManager.GetPlantData(id).plantHealth <= 0f) continue;
                int g = (int)PlantGroup(pt);
                if (!plantPools[g].Contains(pt)) plantPools[g].Add(pt);
            }
        }
        if (plantPools[0].Count == 0) plantPools[0].Add(PlantType.Peashooter);
    }
    public bool BuyOffer(int index)
    {
        if (run?.phase != TravelRoguePhase.Shop || run.offers == null || index < 0 || index >= run.offers.Count) return false;
        if (!InvestmentPurchaseAllowed) { Notice("当前海克斯限制购买卡牌"); return false; }
        var card = run.offers[index];
        if (card == null || card.sold) return false;
        ApplyShopQualityFloor(card);
        int cost = InvestmentCardPrice(card, Discount(card.price));
        bool freePurchase = InvestmentState != null && InvestmentState.freePurchases > 0;
        if (freePurchase) cost = 0;
        if (!run.CanReceiveCard(card)) { Notice("卡槽已满"); return false; }
        if (cost > 0 && !SpendPoints(cost)) { Notice("积分不足"); return false; }
        if (freePurchase) InvestmentState.freePurchases--;
        card.sold = true;
        card.purchaseCost = cost;
        run.ReceiveCard(card);
        OnInvestmentBought(card);
        RebuildCards(false);
        ShowShop();
        Save(false);
        return true;
    }
    public bool CanAffordPlantSynchronization(CardUI view)
    {
        if (!CanUsePlantSyncCard(view) || board == null) return false;
        var data = view.travelRogueCard;
        var snapshot = data.Snapshot();
        int sunCost = Config?.CardSunCost(data) ?? view.theSeedCost;
        return plantSyncTargets.Any(target => target?.plant != null && target.component?.data != null
            && target.component.data.SynchronizationUnits((PlantType)target.plant.thePlantType, snapshot) is int units
            && units > 0 && board.theSun >= SyncCharge(PlantSyncSunCost(sunCost, units)));
    }
    private void CancelShopEntry() => FinishShopEntry();
    private bool CanUsePlantSyncCard(CardUI view) => PlantSynchronizationAllowed && view != null
        && view.travelRogueCard != null && run.ActiveCards.Contains(view.travelRogueCard);
    public static TravelRogueRunData Capture()
    {
        if (Instance != null)
        {
            Instance.CaptureCooldowns();
            Instance.CaptureDamageReport();
        }
        return run;
    }
    private void CaptureCooldowns()
    {
        foreach (var kv in cardViews)
        {
            if (kv.Value != null && kv.Value.travelRogueCard != null)
                kv.Value.travelRogueCard.cooldown = kv.Value.CD;
        }
    }
    private void CaptureDamageReport()
    {
        if (run == null) return;
        var report = board?.damageReporter?.ReportDic;
        if (report == null) return;
        if (run.damageReport == null) run.damageReport = new List<TravelRogueDamageRecord>();
        foreach (var kv in report)
        {
            if (kv.Value <= 0L) continue;
            var rec = run.damageReport.FirstOrDefault(r => r != null && r.plant == kv.Key);
            if (rec == null)
            {
                rec = new TravelRogueDamageRecord { plant = kv.Key, damage = kv.Value };
                run.damageReport.Add(rec);
            }
            else if (kv.Value > rec.damage)
            {
                rec.damage = kv.Value;
            }
        }
    }
    public void CaptureEquipmentPrivileges(TravelRoguePlantData snapshot)
    {
        if (snapshot == null || snapshot.equipmentPrivilegeCaptured) return;
        snapshot.equipmentPrivilegeCaptured = true;
        if (snapshot.equipmentSources != null && snapshot.ultimateSources != null)
        {
            for (int i = 0; i < snapshot.equipmentSources.Count; i++)
            {
                string src = snapshot.equipmentSources[i];
                if (HasEquipmentPrivilege(src) && !snapshot.ultimateSources.Contains(src))
                    snapshot.ultimateSources.Add(src);
            }
        }
    }
    internal static TravelRogueRunData CaptureForSave()
    {
        var current = Capture();
        current?.NormalizeEquipment();
        current?.NormalizeCardSlots();
        return current;
    }
    internal void CaptureItemGainOrigin(Vector3 origin) { itemGainOrigin = origin; itemGainOriginFrame = Time.frameCount; }
    public string CardDescription(TravelRogueCardData card, bool includeEquipment = true)
    {
        if (card == null) return string.Empty;
        string name = Lawnf.GetName((int)card.plant);
        string line = $"{name} [{TravelRogueConfig.QualityName(card.quality)}] 阳光:{Config?.CardSunCost(card) ?? 100}";
        if (includeEquipment && card.equipment != null && card.equipment.Count > 0)
        {
            card.EnsureEquipmentSources();
            line += "\n装备: " + string.Join(", ", card.equipment.Select((eq, i) => EquipmentName(eq, card.equipmentSources[i])));
        }
        return line;
    }
    internal static int CardEquipmentMaterial(TravelRogueCardData card, TravelRogueEquipmentId id)
    {
        if (card?.equipment == null) return -1;
        for (int i = 0; i < card.equipment.Count; i++)
            if (TravelRogueEquipmentCatalog.Match(card.equipment[i], id) != null) return i;
        return -1;
    }
    private Option CardOption(TravelRogueCardData card, Action click, string action)
    {
        bool equipped = card?.equipment?.Count > 0;
        return new Option
        {
            secondaryText = equipped ? "查看装备" : string.Empty,
            secondaryEnabled = equipped,
            secondaryClick = () =>
            {
                if (menu == null || !equipped) return;
                if (optionEquipmentPopup == null) optionEquipmentPopup = TravelRogueEquipmentPopup.Create(menu.transform);
                var selected = EventSystem.current?.currentSelectedGameObject;
                optionEquipmentPopup.ShowCard(this, card, selected != null ? selected.transform as RectTransform : null);
            },
            title = card != null ? $"{Lawnf.GetName((int)card.plant)} ({TravelRogueConfig.QualityName(card.quality)})" : string.Empty,
            text = $"{CardDescription(card)}\n[{action}]",
            plant = card != null ? card.plant : (PlantType)254,
            quality = card != null ? card.quality : 1,
            frameType = MultipleChoiceMenu3.Frame(card != null ? card.quality : 1),
            click = click
        };
    }
    public int CardSellPrice(int id)
    {
        if (run?.cards == null) return 0;
        var c = run.cards.FirstOrDefault(x => x != null && x.id == id);
        return c != null ? run.CardValue(c) : 0;
    }
    public CardUI CardView(int id)
    {
        return cardViews.TryGetValue(id, out var view) ? view : null;
    }
    private void CheckMowerLoss()
    {
        if (run == null || board == null || board.mowerArray == null) return;
        int alive = 0;
        for (int i = 0; i < board.mowerArray.Length; i++)
            if (board.mowerArray[i] != null) alive++;
        if (alive < run.roundMowerCount) run.lostMowerThisRound = true;
    }
    private void CheckPlantSynchronizationAtCombatStart()
    {
        RebuildPlantSyncPlan();
        RefreshPlantSynchronizationButton();
    }
    private void CloseMenu()
    {
        FinishShopEntry();
        if (shopOddsPopup != null)
        {
            shopOddsPopup.Hide();
            Destroy(shopOddsPopup.gameObject);
            shopOddsPopup = null;
        }
        if (menu != null)
        {
            menu.OnExit();
            menu.gameObject.SetActive(false);
            Destroy(menu.gameObject);
        }
        menu = null;
        preparation = null;
        shopAnimator = null;
    }
    internal void CollectItemGainEffects(TravelRoguePreparation owner)
    {
        if (run == null || owner == null) return;
        if (!ReferenceEquals(itemGainRun, run))
        {
            itemGainRun = run;
            currentItemGainCounts.Clear();
        }
        var nextCounts = new Dictionary<TravelRogueEquipmentId, int>();
        if (run.inventory != null)
            foreach (var eq in run.inventory)
                if (eq != TravelRogueEquipmentId.None)
                    nextCounts[eq] = nextCounts.TryGetValue(eq, out int c) ? c + 1 : 1;
        foreach (var kv in nextCounts)
        {
            int prev = currentItemGainCounts.TryGetValue(kv.Key, out int p) ? p : 0;
            for (int k = prev; k < kv.Value; k++)
            {
                Vector3 origin = Time.frameCount - itemGainOriginFrame <= 4 ? itemGainOrigin : Vector3.zero;
                owner.EnqueueItemGainEffect(new ItemGainEffect
                {
                    id = kv.Key,
                    tool = false,
                    ordinal = k,
                    quality = ItemGainQuality(kv.Key),
                    origin = origin
                });
            }
        }
        currentItemGainCounts.Clear();
        foreach (var kv in nextCounts) currentItemGainCounts[kv.Key] = kv.Value;
    }
    public bool CombineInventoryItems(int firstIndex, int secondIndex)
    {
        if (run?.inventory == null || firstIndex == secondIndex) return false;
        if (firstIndex < 0 || secondIndex < 0 || firstIndex >= run.inventory.Count || secondIndex >= run.inventory.Count) return false;
        var recipe = TravelRogueEquipmentCatalog.Match(run.inventory[firstIndex], run.inventory[secondIndex]);
        if (recipe == null) return false;
        int lo = Mathf.Min(firstIndex, secondIndex), hi = Mathf.Max(firstIndex, secondIndex);
        run.RemoveInventoryAt(hi);
        run.RemoveInventoryAt(lo);
        run.AddInventory(recipe.result);
        int craftedSlot = run.inventory.Count - 1;
        if (ConvertCraftedReward(recipe.result, run.InventorySourceAt(craftedSlot)))
            run.RemoveInventoryAt(craftedSlot);
        OnHexEquipmentCrafted();
        OnInvestmentCrafted();
        Save(false);
        return true;
    }
    public void CompleteRound()
    {
        if (run?.phase != TravelRoguePhase.Combat || roundIncomeSettled || !OwnsBoard(board)) return;
        combatReady = false;
        CheckMowerLoss();
        bool won = run.health > 0;
        SettleRoundIncome(won);
        OnHexBattleEnded(won);
        OnInvestmentBattleEnded(won);
        OnPrismaticInvestmentBattleEnded(won);
        var route = Config != null ? Config.BuildRoute(run.stageCount) : null;
        if (route != null && run.nodeIndex >= route.Count - 1)
        {
            run.phase = TravelRoguePhase.Finished;
            FinishRun();
            return;
        }
        EnterNextNode(afterCombat: true);
    }
    public bool ConsumeCardEquipmentUse(CardUI card, out bool freeSun, out bool freeCooldown)
    {
        freeSun = false;
        freeCooldown = false;
        if (run == null || card?.travelRogueCard == null) return false;
        freeSun = run.ConsumeCardEquipmentUse(card.travelRogueCard, TravelRogueEquipmentId.MiniSunII);
        freeCooldown = run.ConsumeCardEquipmentUse(card.travelRogueCard, TravelRogueEquipmentId.ChargedBatteryII);
        if (freeSun || freeCooldown) RefreshCardStats();
        return freeSun || freeCooldown;
    }
    public static int ContractQuality(TravelRogueEquipmentId id)
    {
        switch (id)
        {
            case TravelRogueEquipmentId.WoodContract: return 1;
            case TravelRogueEquipmentId.SilverContract: return 2;
            case TravelRogueEquipmentId.GoldContract: return 3;
            case TravelRogueEquipmentId.DiamondContract: return 4;
            default: return 0;
        }
    }
    private bool ConvertInvestmentCraftedEquipment(TravelRogueCardData card, int slot)
    {
        if (run == null || !run.HasHex(HexType.好运来) || card == null || card.equipment == null
            || slot < 0 || slot >= card.equipment.Count) return false;
        card.EnsureEquipmentSources();
        var eq = card.equipment[slot];
        if (!ConvertCraftedReward(eq, card.equipmentSources[slot])) return false;
        card.equipment.RemoveAt(slot);
        card.equipmentSources.RemoveAt(slot);
        RefreshCardStats();
        return true;
    }
    private bool ConvertCraftedReward(TravelRogueEquipmentId id, string source)
    {
        if (run?.HasHex(HexType.好运来) != true || TravelRogueEquipmentCatalog.Find(id) == null) return false;
        GrantInvestmentItem(IsUltimateEquipment(id, source)
            ? TravelRogueEquipmentId.UltimateEquipmentBox : TravelRogueEquipmentId.LuckyEquipmentToken);
        return true;
    }
    private static int CopyQuality(TravelRogueEquipmentId id) => id == TravelRogueEquipmentId.UltimateImitater ? 6 : (id == TravelRogueEquipmentId.Imitater ? 5 : 0);
    private static List<ZombieSpawnData> CopyWave(IEnumerable<ZombieSpawnData> wave) => wave != null ? new List<ZombieSpawnData>(wave) : new List<ZombieSpawnData>();
    private void CreatePlantSynchronizationButton()
    {
        if (plantSyncButton != null || InGameUI.Instance == null) return;
        plantSyncButton = InGameUI.Instance.CreateLeftButton("一键同步", _ =>
        {
            if (ManualPlantSynchronization) ReturnFromManualPlantSync();
            else SynchronizeAllPlants();
        });
        if (plantSyncButton != null)
        {
            plantSyncButton.name = "PlantSyncButton";
            plantSyncButton.Interactable = PlantSynchronizationAllowed;
            plantSyncCostLabel = plantSyncButton.GetComponentInChildren<TextMeshProUGUI>(true);
        }
    }
    private void CreateShopInputBlocker()
    {
        if (shopEntryBlocker != null) return;
        var host = menu != null ? menu.transform as RectTransform : (GameAPP.canvasUp != null ? GameAPP.canvasUp.transform as RectTransform : null);
        if (host == null) return;
        var go = new GameObject("ShopInputBlocker", typeof(RectTransform), typeof(Image));
        go.layer = host.gameObject.layer;
        go.transform.SetParent(host, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0f);
        img.raycastTarget = true;
        go.SetActive(false);
        shopEntryBlocker = go;
    }
    private TravelRogueSpawnPlanData CreateSpawnPlan(int index, Nullable<RandomZombieType> selectedRoute)
    {
        var cfg = Config;
        var node = NodeAt(index);
        int waveCount = cfg != null && run != null ? cfg.Waves(node, run.difficulty) : 5;
        var plan = new TravelRogueSpawnPlanData
        {
            nodeIndex = index,
            route = selectedRoute ?? RandomZombieType.Default,
            waves = new List<TravelRogueSpawnWaveData>()
        };
        for (int w = 0; w < waveCount; w++)
        {
            var waveData = new TravelRogueSpawnWaveData();
            int n = Mathf.Clamp(3 + w + index, 3, 18);
            for (int k = 0; k < n; k++)
                waveData.zombies.Add(new ZombieSpawnData { zombieType = GetSpawnZombie(w), row = k % 5 });
            plan.waves.Add(waveData);
        }
        return plan;
    }
    private TravelRogueCardData DebugCard(string[] args, int index)
    {
        int id = DebugNumber(args, index, 1, int.MaxValue, -1);
        return run?.cards?.FirstOrDefault(c => c != null && c.id == id);
    }
    private string DebugCardCommand(string[] args) => DebugStatus();
    private void DebugClearZombies(bool rewards)
    {
        if (board?.zombieArray == null) return;
        foreach (var go in board.zombieArray)
            if (go != null && go.TryGetComponent<Zombie>(out var z)) z.Die(rewards ? 0 : 2);
    }
    public List<TravelRogueEquipmentId> DebugEquipment() => run?.inventory ?? new List<TravelRogueEquipmentId>();
    private string DebugEquipmentCommand(string[] args, bool tool)
    {
        int raw = DebugNumber(args, 1, 1, 200, 1);
        var eq = (TravelRogueEquipmentId)raw;
        if (tool) GrantInvestmentItem(eq, 1);
        else GrantEquipment(eq, false, false);
        return $"Granted {ItemName(eq)}";
    }
    public string DebugExecute(string command)
    {
        if (string.IsNullOrWhiteSpace(command)) return DebugStatus();
        var args = command.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        switch (args[0].ToLowerInvariant())
        {
            case "pts":
            case "points":
                if (board != null) board.thePoints += DebugNumber(args, 1, -100000, 1000000, 1000);
                return DebugStatus();
            case "refresh": return DebugOffers(args);
            case "hex": return DebugHexCommand(args);
            case "equip": return DebugEquipmentCommand(args, false);
            case "item": return DebugEquipmentCommand(args, true);
            case "jump": DebugJump(DebugNumber(args, 1, 0, 50, 0)); return DebugStatus();
            case "clear": DebugClearZombies(true); return DebugStatus();
            case "ready": DebugReadyCards(); return "Ready";
            default: return DebugStatus();
        }
    }
    private static T DebugFind<T>(IEnumerable<T> values, string token, Func<T, string> name, Func<T, string> identity)
    {
        if (values == null || string.IsNullOrEmpty(token)) return default(T);
        foreach (var v in values)
        {
            if (string.Equals(name?.Invoke(v), token, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(identity?.Invoke(v), token, StringComparison.OrdinalIgnoreCase))
                return v;
        }
        return default(T);
    }
    private string DebugHexCommand(string[] args)
    {
        int raw = DebugNumber(args, 1, 100, 999999, 100);
        ReceiveInvestmentHex((HexType)raw);
        Save(false);
        return $"Selected Hex {(HexType)raw}";
    }
    public List<TravelRogueEquipmentId> DebugItems() => run?.items ?? new List<TravelRogueEquipmentId>();
    private void DebugJump(int index)
    {
        if (run == null) return;
        run.nodeIndex = Mathf.Max(0, index);
        CloseMenu();
        OnHexNodeStarted();
        OpenShop();
    }
    private static int DebugNumber(string[] args, int index, int min, int max, int fallback = -2147483648)
    {
        if (args != null && index >= 0 && index < args.Length && int.TryParse(args[index], out int val))
            return Mathf.Clamp(val, min, max);
        return fallback;
    }
    private string DebugOffers(string[] args)
    {
        RollShopOffers(5, 0, false, true, false);
        ShowShop();
        return "Offers refreshed";
    }
    private string DebugPlant(string[] args) => DebugStatus();
    public List<PlantType> DebugPlants() => Enum.GetValues(typeof(PlantType)).Cast<PlantType>().Take(64).ToList();
    public void DebugReadyCards()
    {
        foreach (var kv in cardViews)
            if (kv.Value != null) kv.Value.CD = kv.Value.fullCD;
    }
    private void DebugRefresh(bool cards = false)
    {
        if (cards) RollShopOffers(5, 0, false, true, false);
        ReturnToPhase();
    }
    private void DebugRequireCombat() { if (run != null && run.phase != TravelRoguePhase.Combat) StartCombat(false); }
    private void DebugRequireShop() { if (run != null && run.phase != TravelRoguePhase.Shop) OpenShop(); }
    private string DebugSpawn(string[] args)
    {
        OnWaveStarted();
        return "Spawned";
    }
    public string DebugStatus() => run != null ? $"Node={run.nodeIndex} Phase={run.phase} Pts={(board != null ? board.thePoints : 0):0} HP={run.health}/{run.maxHealth} Cards={run.cards?.Count ?? 0}" : "NoRun";
    private void DebugStopCombat()
    {
        combatReady = false;
        DebugClearZombies(false);
        OpenShop();
    }
    public List<ZombieType> DebugZombies() => SpawnPool();
    private int Discount(int price)
    {
        if (run == null) return Mathf.Max(0, price);
        float mult = 1f;
        if (HexState != null && HexState.wholesalePending) mult *= 0.8f;
        if (run.HasHex(HexType.降本增效)) mult *= 0.85f;
        return Mathf.Max(0, Mathf.RoundToInt(price * mult));
    }
    public bool DropItemOnCard(TravelRogueItemCell cell, TravelRogueCardData card)
    {
        if (cell == null || card == null) return false;
        if (cell.Tool) return UseItemOnCard(cell.Id, cell.Index, card);
        if (run?.inventory == null || cell.Index < 0 || cell.Index >= run.inventory.Count
            || run.inventory[cell.Index] != cell.Id) return false;
        return EquipToCard(card, cell.Index);
    }
    private void EnsureSpawnPlan(int index)
    {
        if (run == null) return;
        if (run.spawnPlans == null) run.spawnPlans = new List<TravelRogueSpawnPlanData>();
        if (!run.spawnPlans.Any(p => p != null && p.nodeIndex == index && SpawnPlanValid(p)))
            run.spawnPlans.Add(CreateSpawnPlan(index, run.spawnRoute));
    }
    private void EnterNextNode(bool afterCombat = false)
    {
        if (run == null) return;
        CloseMenu();
        var route = Config != null ? Config.BuildRoute(run.stageCount) : new List<TravelRogueNode> { TravelRogueNode.Battle };
        run.nodeIndex++;
        if (run.nodeIndex >= route.Count)
        {
            run.phase = TravelRoguePhase.Finished;
            FinishRun();
            return;
        }
        run.homeEnteredThisRound = false;
        run.lostMowerThisRound = false;
        roundIncomeSettled = false;
        if (!run.shopLocked) run.offers?.Clear();
        OnHexNodeStarted();
        if (afterCombat)
        {
            run.phase = TravelRoguePhase.Intermission;
            Save(false);
            PlayRoundInterlude().Forget();
        }
        else OpenNodePreparation();
    }
    private void OpenNodePreparation()
    {
        var node = CurrentNode;
        if (node == TravelRogueNode.Supply)
        {
            run.phase = TravelRoguePhase.Supply;
            ShowSupply();
        }
        else if (node == TravelRogueNode.Encounter)
        {
            run.phase = TravelRoguePhase.Encounter;
            ShowEncounter();
        }
        else
        {
            run.phase = TravelRoguePhase.Shop;
            OpenShop();
        }
        UpdateLevelText();
        Save(false);
    }
    public void EnterRun()
    {
        if (enteredRun) return;
        if (board == null) board = GetComponent<Board>();
        if (board == null) board = Board.Instance;
        if (board == null || board != Board.Instance) return;
        Instance = this;
        enteredRun = true;
        if (run == null) run = NewRun();
        if (board != null)
        {
            if (board.thePoints <= 0f && Config != null)
                board.thePoints = Config.startingPoints > 0 ? Config.startingPoints : 1000;
            if (board.theSun <= 0 && Config != null)
                board.theSun = Config.startingSun > 0 ? Config.startingSun : 1000;
        }
        if (resumeBoard != null && board != null)
        {
            var restored = resumeBoard;
            resumeBoard = null;
            board.theSun = restored.theBoardSun;
            board.thePoints = restored.theBoardPoints;
            if (restored.plants != null)
            {
                foreach (var saved in restored.plants)
                {
                    if (saved == null || CreatePlant.Instance == null) continue;
                    var unit = CreatePlant.Instance.SetPlant(saved.thePlantColumn, saved.thePlantRow,
                        (int)saved.thePlantType, null, default, true);
                    if (unit != null && unit.TryGetComponent<Plant>(out var plant)) saved.LoadData(plant);
                }
            }
        }
        BuildPlantPools();
        RestoreDamageReport();
        RebuildCards(false);
        UpdateLevelText();
        OnHexNodeStarted();
        ReturnToPhase();
    }
    public string EquipmentDescription(TravelRogueEquipmentId id, string source)
    {
        var data = Config?.Equipment(id);
        if (data == null) return ItemDescription(id);
        bool ult = IsUltimateEquipment(id, source);
        string eff = TravelRogueEquipmentCatalog.Effect(data, ult);
        if (string.IsNullOrEmpty(eff) || eff == data.effect) return data.Description;
        return string.IsNullOrEmpty(data.effect) ? $"{data.Description}\n{eff}" : data.Description.Replace(data.effect, eff);
    }
    public string EquipmentName(TravelRogueEquipmentId id, string source)
    {
        string baseName = ItemName(id);
        return IsUltimateEquipment(id, source) ? $"究极-{baseName}" : baseName;
    }
    public bool EquipToCard(TravelRogueCardData card, int inventoryIndex)
    {
        if (card == null || run?.cards?.Contains(card) != true || run.inventory == null
            || inventoryIndex < 0 || inventoryIndex >= run.inventory.Count) return false;
        if (TryPrismaticEquipmentFusion(card, inventoryIndex))
            return true;
        var eq = run.inventory[inventoryIndex];
        string src = run.InventorySourceAt(inventoryIndex);
        card.EnsureEquipmentSources();
        int matchIdx = CardEquipmentMaterial(card, eq);
        if (matchIdx >= 0)
        {
            var recipe = TravelRogueEquipmentCatalog.Match(card.equipment[matchIdx], eq);
            if (recipe != null)
            {
                card.equipment[matchIdx] = recipe.result;
                card.equipmentSources[matchIdx] = Guid.NewGuid().ToString("N");
                run.RemoveInventoryAt(inventoryIndex);
                ConvertInvestmentCraftedEquipment(card, matchIdx);
                OnHexEquipmentCrafted();
                OnInvestmentCrafted();
                RebuildCards(false);
                Save(false);
                return true;
            }
        }
        if (card.equipment.Count >= 3) return false;
        card.equipment.Add(eq);
        card.equipmentSources.Add(src);
        run.RemoveInventoryAt(inventoryIndex);
        RebuildCards(false);
        return true;
    }
    private void FailRound(int damage)
    {
        if (run == null) return;
        run.health = Mathf.Max(0, run.health - Mathf.Max(0, damage));
        OnInvestmentHealthLost(damage);
        if (run.health <= 0 && !TryHexRescue())
            FailRun();
    }
    public void FailRun()
    {
        if (transitioning || !OwnsBoard(board)) return;
        transitioning = true;
        combatReady = false;
        board.droppedAwardOrOver = true;
        if (run != null) run.phase = TravelRoguePhase.Finished;
        CloseMenu();
        Save(false);
        UIMgr.EnterLoseMenu("生命值已耗尽");
    }
    private static bool FillEquipmentChoice(TravelRogueItemChoiceData choice)
    {
        if (choice == null || choice.equipment == null) return false;
        choice.equipment.Clear();
        bool basic = choice.item == TravelRogueEquipmentId.BasicEquipmentBox;
        var pool = basic ? Enumerable.Range(1, 6).Select(id => (TravelRogueEquipmentId)id).ToList()
            : TravelRogueEquipmentCatalog.Recipes.Select(recipe => recipe.result).Distinct().ToList();
        int count = Mathf.Min(pool.Count, ItemChoiceCount(choice.item));
        while (choice.equipment.Count < count)
        {
            int pick = UnityEngine.Random.Range(0, pool.Count);
            choice.equipment.Add(pool[pick]);
            pool.RemoveAt(pick);
        }
        return choice.equipment.Count > 0;
    }
    private void FinishRun()
    {
        CloseMenu();
        victoryAwardSpawned = true;
        if (board != null)
        {
            board.droppedAwardOrOver = true;
            Lawnf.SetAward(board, Vector2.zero);
        }
        Save(false);
        GameAPP.PlaySound(32);
    }
    private void FinishShopEntry()
    {
        shopEntering = false;
        shopExiting = false;
        shopRefreshing = false;
        if (shopEntryBlocker != null) shopEntryBlocker.SetActive(false);
    }
    public TravelRogueSpawnPlanData GetSpawnPlan(int index)
    {
        EnsureSpawnPlan(index);
        return run?.spawnPlans?.FirstOrDefault(p => p != null && p.nodeIndex == index);
    }
    public static ZombieType GetSpawnZombie(int wave)
    {
        var pool = SpawnWavePool(wave);
        return pool.Count > 0 ? pool[UnityEngine.Random.Range(0, pool.Count)] : ZombieType.NormalZombie;
    }
    private string GiftRewardDescription(int quality) => $"开启{TravelRogueConfig.QualityName(quality)}战利品礼盒";
    private static string GiftRewardText(TravelRogueGiftRewardData reward)
    {
        if (reward == null) return string.Empty;
        return $"{reward.kind}:{reward.amount}";
    }
    private void GrantEquipment(TravelRogueEquipmentId id, bool randomReward = true, bool ultimate = false)
    {
        if (run == null || id == TravelRogueEquipmentId.None) return;
        if (!ultimate && id != TravelRogueEquipmentId.BasicEquipmentBox && TryConvertInvestmentEquipment(id, randomReward))
            return;
        if (randomReward && id == TravelRogueEquipmentId.BasicEquipmentBox)
            id = Config != null ? Config.RandomBasicEquipment() : (TravelRogueEquipmentId)UnityEngine.Random.Range(1, 7);
        string src = Guid.NewGuid().ToString("N");
        if (ultimate) GrantEquipmentPrivilege(src);
        run.AddInventory(id, src);
        RefreshShopArea();
    }
    private bool GrantEquipmentPrivilege(string source)
    {
        var state = PrismaticState;
        if (state == null || string.IsNullOrEmpty(source) || HasEquipmentPrivilege(source)) return false;
        state.privilegedSources ??= new List<string>();
        state.privilegedSources.Add(source);
        return true;
    }
    private void GrantInvestmentCards(int quality, int count, PlantType fixedPlant = (PlantType)(-1), List<CardGainEffect> effects = null, int sourceIndex = 0)
    {
        if (run == null) return;
        for (int i = 0; i < count; i++)
        {
            TravelRogueCardData c = (int)fixedPlant >= 0
                ? new TravelRogueCardData { id = ++run.nextId, plant = fixedPlant, quality = quality, price = 100 * quality }
                : RollCardWithQuality(quality);
            if (c != null) run.ForceReceiveCard(c);
        }
        RebuildCards(false);
    }
    private void GrantInvestmentExperience(int amount)
    {
        if (amount <= 0 || InvestmentState == null || run.shopLevel >= 9) return;
        InvestmentState.upgradeCredit += 100 * amount;
        ApplyInvestmentExperience();
    }
    private void GrantInvestmentItem(TravelRogueEquipmentId item, int count = 1)
    {
        if (run == null || item == TravelRogueEquipmentId.None) return;
        if (run.items == null) run.items = new List<TravelRogueEquipmentId>();
        for (int i = 0; i < count; i++) run.items.Add(item);
    }
    private void GrantPrismaticHolidayPack()
    {
        AddHexGift(4);
        GrantRandomEquipment(false, 1);
    }
    private void GrantRandomEquipment(bool basic, int count = 1)
    {
        for (int i = 0; i < count; i++)
            GrantEquipment(RandomEquipmentOfGrade(basic), false, false);
    }
    private bool HasItem(TravelRogueEquipmentId id, int index) => run?.items != null && index >= 0 && index < run.items.Count && run.items[index] == id;
    private bool HasPrismaticCard(PlantType plant) => run?.cards != null && run.cards.Any(c => c != null && c.plant == plant && c.quality >= 5);
    private bool HasSupremeRedCard(PlantType plant) => run?.cards != null && run.cards.Any(c => c != null && c.plant == plant && c.quality >= 6);
    private void HealTeam(int amount)
    {
        if (run == null || amount <= 0) return;
        run.health = Mathf.Min(run.maxHealth, run.health + amount);
        UpdateLevelText();
    }
    private Option HexOption(HexType id, List<HexType> choices, List<HexType> refreshed, Action select, Action refresh, bool showDifficulty)
    {
        bool canRefresh = refreshed == null || !refreshed.Contains(id);
        var definition = TravelRogueHexCatalog.Find(id);
        return new Option
        {
            title = definition?.name ?? id.ToString(),
            text = definition?.description ?? $"海克斯效果: {id}",
            showPreview = false,
            click = select,
            secondaryText = canRefresh ? "刷新" : string.Empty,
            secondaryEnabled = canRefresh,
            secondaryClick = refresh
        };
    }
    private List<HexType> HexRefreshPool(List<HexType> choices, HexType current)
    {
        int stage = run.draftStage > 0 ? run.draftStage : Stage;
        return TravelRogueHexCatalog.All.Where(def => def.Available(stage) && !run.HasHex(def.id)
            && def.id != current && (choices == null || !choices.Contains(def.id))).Select(def => def.id).Distinct().ToList();
    }
    public static Sprite Icon(TravelRogueEquipmentId id)
    {
        if (id == TravelRogueEquipmentId.None) return null;
        if (equipmentIcons.TryGetValue(id, out var sprite) && sprite != null) return sprite;
        string name = id switch
        {
            TravelRogueEquipmentId.Wheat => "大麦",
            TravelRogueEquipmentId.BasicEquipmentBox => "基础装备盒子",
            TravelRogueEquipmentId.AdvancedEquipmentBox => "进阶装备盒子",
            TravelRogueEquipmentId.UltimateEquipmentBox => "究极装备盒",
            TravelRogueEquipmentId.WoodContract => "木头植物礼盒",
            TravelRogueEquipmentId.SilverContract => "白银植物礼盒",
            TravelRogueEquipmentId.GoldContract => "黄金植物礼盒",
            TravelRogueEquipmentId.DiamondContract => "钻石植物礼盒",
            TravelRogueEquipmentId.EquipmentForge => "装备锻造器",
            TravelRogueEquipmentId.LuckyEquipmentToken => "好运令牌",
            TravelRogueEquipmentId.LuckyBuffToken => "好运令牌-词条",
            TravelRogueEquipmentId.ExpertInvitation => "究极邀请函",
            TravelRogueEquipmentId.PrivilegeCard => "究极装备卡",
            _ => ItemName(id)
        };
        sprite = Resources.Load<Sprite>("ui/travelrogue/" + name);
        if (sprite != null) equipmentIcons[id] = sprite;
        return sprite;
    }
    private string IncomeDescription()
    {
        var inc = run?.lastIncome;
        return inc != null ? $"上轮收益: 基础{inc.basePoints} + 连胜{inc.streakPoints} + 利息{inc.interestPoints} = {inc.Total}" : string.Empty;
    }
    private int InterestPoints(float balance)
    {
        if (Config == null || run?.HasHex(HexType.买断制) == true) return 0;
        return Config.InterestPoints(balance, MaximumInterest);
    }
    private int InvestmentCardPrice(TravelRogueCardData card, int price) => Mathf.Max(0, price);
    public float InvestmentCooldownMultiplier() => run != null && run.HasHex(HexType.和平手枪祝福) ? 0.85f : 1f;
    private int InvestmentEquipmentKindCount()
    {
        investmentEquipmentKinds.Clear();
        if (run?.inventory != null)
            foreach (var eq in run.inventory)
                if (eq != TravelRogueEquipmentId.None) investmentEquipmentKinds.Add(eq);
        if (run?.cards != null)
            foreach (var c in run.cards)
                if (c?.equipment != null)
                    foreach (var eq in c.equipment)
                        if (eq != TravelRogueEquipmentId.None) investmentEquipmentKinds.Add(eq);
        return investmentEquipmentKinds.Count;
    }
    public float InvestmentHealingMultiplier() => run != null && run.HasHex(HexType.生命之花祝福) ? 1.05f : 1f;
    private int InvestmentHealthDamageBonus() => run != null && run.HasHex(HexType.恶魔契约) ? 2 : 0;
    public float InvestmentPlantDamageBonus(TravelRoguePlant plant) => InvestmentGlobalDamageAmplification;
    public float InvestmentPlantHealthMultiplier(TravelRoguePlant plant) => run != null && run.HasHex(HexType.生命之花祝福) ? 1.15f : 1f;
    public float InvestmentPlantTakenMultiplier(TravelRoguePlant plant) => run != null && run.HasHex(HexType.量产型装甲祝福) ? 0.85f : 1f;
    private TravelRogueInvestmentProgress InvestmentProgress(HexType hex) => InvestmentState?.progress?.FirstOrDefault(p => p != null && p.hex == hex);
    private int InvestmentRefreshCost() => Config != null ? Config.refreshCost : 200;
    public float InvestmentShieldMultiplier()
    {
        if (run != null && run.HasHex((HexType)230501))
            return 1.05f;
        return 1f;
    }
    private int InvestmentSupplyCount(int count = 5) => Mathf.Max(1, count - (run.HasHex(HexType.全都要) ? 2 : 0)
        - (InvestmentState?.extraSupplyReduction ?? 0));
    private int InvestmentUpgradeCost(int baseCost) => Mathf.Max(0, baseCost);
    public static bool IsChoiceItem(TravelRogueEquipmentId id) => IsEquipmentChoiceItem(id) || id == TravelRogueEquipmentId.LuckyBuffToken || id == TravelRogueEquipmentId.ExpertInvitation;
    internal static bool IsEquipmentChoiceItem(TravelRogueEquipmentId id) => id == TravelRogueEquipmentId.BasicEquipmentBox || id == TravelRogueEquipmentId.AdvancedEquipmentBox || id == TravelRogueEquipmentId.UltimateEquipmentBox || id == TravelRogueEquipmentId.LuckyEquipmentToken;
    private bool IsLivingPlantSyncTarget(Plant plant) => plant != null && plant.thePlantHealth > 0;
    public bool IsPointerOnPlantSyncButton(Vector2 screenPosition) => plantSyncButton != null && plantSyncButton.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(plantSyncButton.transform as RectTransform, screenPosition);
    private static bool HasEquipmentPrivilege(string source) => !string.IsNullOrEmpty(source)
        && run?.prismaticInvestmentState?.privilegedSources?.Contains(source) == true;
    public bool IsUltimateEquipment(TravelRogueEquipmentId id, string source) => HasEquipmentPrivilege(source);
    private static int ItemChoiceCount(TravelRogueEquipmentId id) => id == TravelRogueEquipmentId.LuckyEquipmentToken
        ? 10 : IsEquipmentChoiceItem(id) ? 4 : 3;
    public static Color ItemColor(TravelRogueEquipmentId id) => TravelRoguePlant.QualityColor(ItemGainQuality(id));
    public static string ItemDescription(TravelRogueEquipmentId id)
    {
        switch (id)
        {
            case TravelRogueEquipmentId.Wrench: return "将一张卡牌已装备的装备全部卸下放回背包";
            case TravelRogueEquipmentId.Imitater: return "复制一张非红卡植物卡";
            case TravelRogueEquipmentId.UltimateImitater: return "复制任意品质植物卡";
            case TravelRogueEquipmentId.Wheat: return "随机重塑一张卡牌为同品质植物";
            case TravelRogueEquipmentId.BasicEquipmentBox: return "自选一件基础装备";
            case TravelRogueEquipmentId.AdvancedEquipmentBox: return "自选一件合成高级装备";
            case TravelRogueEquipmentId.UltimateEquipmentBox: return "自选一件高级装备并赋予究极效果";
            case TravelRogueEquipmentId.EquipmentForge: return "直接合成两件基础装备或升级";
            case TravelRogueEquipmentId.EquipmentDie: return "随机重铸一件装备为另一件装备";
            case TravelRogueEquipmentId.LuckyEquipmentToken: return "随机获得多件装备";
            case TravelRogueEquipmentId.LuckyBuffToken: return "为卡牌/队伍选择一条旅行增益词条";
            case TravelRogueEquipmentId.PrivilegeCard: return "使一件装备获得究极强化倍率";
            default:
                var ed = TravelRogueConfig.Instance?.Equipment(id);
                return ed != null ? ed.Description : ItemName(id);
        }
    }
    private static int ItemGainQuality(TravelRogueEquipmentId id)
    {
        if (id >= TravelRogueEquipmentId.TacticalKnife && id <= TravelRogueEquipmentId.ChargedBattery) return 2;
        if (id >= TravelRogueEquipmentId.TacticalKnifeII && id <= TravelRogueEquipmentId.SolarBattery) return 4;
        if (id == TravelRogueEquipmentId.UltimateEquipmentBox || id == TravelRogueEquipmentId.UltimateImitater || id == TravelRogueEquipmentId.PrivilegeCard) return 5;
        return 3;
    }
    public static string ItemName(TravelRogueEquipmentId id)
    {
        switch (id)
        {
            case TravelRogueEquipmentId.Wrench: return "扳手";
            case TravelRogueEquipmentId.Imitater: return "模仿者";
            case TravelRogueEquipmentId.UltimateImitater: return "究极模仿者";
            case TravelRogueEquipmentId.Wheat: return "麦穗";
            case TravelRogueEquipmentId.BasicEquipmentBox: return "基础装备箱";
            case TravelRogueEquipmentId.WoodContract: return "木质契约";
            case TravelRogueEquipmentId.SilverContract: return "白银契约";
            case TravelRogueEquipmentId.GoldContract: return "黄金契约";
            case TravelRogueEquipmentId.DiamondContract: return "钻石契约";
            case TravelRogueEquipmentId.AdvancedEquipmentBox: return "高级装备箱";
            case TravelRogueEquipmentId.EquipmentForge: return "装备重铸炉";
            case TravelRogueEquipmentId.LuckyEquipmentToken: return "幸运装备币";
            case TravelRogueEquipmentId.ExpertInvitation: return "专家邀请函";
            case TravelRogueEquipmentId.EquipmentDie: return "装备骰子";
            case TravelRogueEquipmentId.PrivilegeCard: return "特权卡";
            case TravelRogueEquipmentId.UltimateEquipmentBox: return "究极装备箱";
            case TravelRogueEquipmentId.LuckyBuffToken: return "幸运词条币";
            default:
                var ed = TravelRogueConfig.Instance?.Equipment(id);
                return ed != null && !string.IsNullOrEmpty(ed.name) ? ed.name : id.ToString();
        }
    }
    private float LiquidateInvestmentCards(int multiplier)
    {
        if (run?.cards == null) return 0f;
        float total = 0f;
        foreach (var card in run.cards)
        {
            if (card == null) continue;
            total += run.CardValue(card) * Mathf.Max(1, multiplier);
            if (card.equipment == null || card.equipment.Count == 0) continue;
            card.EnsureEquipmentSources();
            run.AddInventoryRange(card.equipment, card.equipmentSources);
        }
        run.cards.Clear();
        run.NormalizeCardSlots();
        return total;
    }
    private List<Command> ManagementCommands()
    {
        return new List<Command>
        {
            new Command("队伍总览", ShowCards),
            new Command("伤害统计", ShowLeaderPreview),
            new Command("已有海克斯", ShowOwnedHexes),
            new Command("波次预览", ShowStageSpawns),
            new Command("返回商店", ShowShop)
        };
    }
    private void MatureInvestment(TravelRogueInvestmentProgress p)
    {
        if (p == null || p.done) return;
        p.done = true;
        if (board != null && p.amount > 0f) board.thePoints += p.amount;
    }
    private void ShowAbandonConfirmation()
    {
        Show("放弃本次远征？", new List<Option>(), new List<Command>
        {
            new Command("确认放弃", AbandonRun),
            new Command("返回商店", ShowShop)
        });
    }

    private void AbandonRun()
    {
        if (run == null || board != Board.Instance) return;
        if (!EvolutionModeSaves.Current.MarkTravelRogueAbandoned())
        {
            Notice("无法保存放弃状态，请重试。");
            return;
        }
        run = null;
        resumeBoard = null;
        CloseMenu();
        UIMgr.EnterMainMenu();
    }

    private string MenuNodeDescription()
    {
        int idx = run != null ? run.nodeIndex : 0;
        var node = CurrentNode;
        Color c = TravelRoguePlant.QualityColor((int)node);
        return $"当前节点：{NodeNumber(idx)} - <color=#{ColorUtility.ToHtmlStringRGB(c)}>{NodeName(node)}</color> | {Wallet}";
    }
    public bool MergeCards(int firstId, int secondId, int thirdId)
    {
        if (run == null || !run.MergeCardTriple(firstId, secondId, thirdId)) return false;
        RebuildCards(false);
        return true;
    }
    public bool MoveCard(bool fromReserve, int fromSlot, bool toReserve, int toSlot)
    {
        if (run == null || !run.MoveCard(fromReserve, fromSlot, toReserve, toSlot)) return false;
        RebuildCards(false);
        return true;
    }
    private static TravelRogueRunData NewRun()
    {
        var cfg = TravelRogueConfig.Instance;
        int hp = cfg != null && cfg.startingHealth > 0 ? cfg.startingHealth : 100;
        var r = new TravelRogueRunData
        {
            stageCount = cfg != null && cfg.stageCount > 0 ? cfg.stageCount : 3,
            difficulty = TravelRogueDifficulty.Easy,
            nodeIndex = 0,
            shopLevel = 1,
            openingShop = true,
            nextId = 1,
            health = hp,
            maxHealth = hp,
            phase = TravelRoguePhase.Shop,
            items = new List<TravelRogueEquipmentId> { TravelRogueEquipmentId.Wrench },
            hexState = new TravelRogueHexState(),
            investmentState = new TravelRogueInvestmentState(),
            prismaticInvestmentState = new TravelRoguePrismaticInvestmentState(),
            equipmentBattle = new TravelRogueEquipmentBattleState()
        };
        return r;
    }
    public static TravelRogueNode NodeAt(int index)
    {
        var cfg = TravelRogueConfig.Instance;
        int stages = run != null ? run.stageCount : 3;
        var route = cfg != null ? cfg.BuildRoute(stages) : new List<TravelRogueNode> { TravelRogueNode.Battle };
        if (route == null || route.Count == 0) return TravelRogueNode.Battle;
        return route[Mathf.Clamp(index, 0, route.Count - 1)];
    }
    public static string NodeName(TravelRogueNode node)
    {
        switch (node)
        {
            case TravelRogueNode.Reward: return "奖励战";
            case TravelRogueNode.Battle: return "常规战斗";
            case TravelRogueNode.Supply: return "补给站";
            case TravelRogueNode.Encounter: return "奇遇事件";
            case TravelRogueNode.Boss: return "首领决战";
            default: return "节点";
        }
    }
    public static string NodeNumber(int index)
    {
        var cfg = TravelRogueConfig.Instance;
        int stage = cfg != null ? cfg.StageAt(index) : 1;
        int round = cfg != null ? cfg.RoundInStage(index) + 1 : index + 1;
        return $"{stage}-{round}";
    }
    private static float[] NormalizedShopOdds(IList<float> weights, int count)
    {
        var res = new float[count];
        if (weights == null) return res;
        float sum = 0f;
        int n = Mathf.Min(count, weights.Count);
        for (int i = 0; i < n; i++) sum += Mathf.Max(0f, weights[i]);
        if (sum <= 0f) return res;
        for (int i = 0; i < n; i++) res[i] = Mathf.Max(0f, weights[i]) / sum;
        return res;
    }
    public void Notice(string text)
    {
        if (InGameText.Instance != null && !string.IsNullOrEmpty(text))
            InGameText.Instance.EnableText(text, 2.5f);
        GameAPP.PlaySound(26);
    }
    private void OnDestroy()
    {
        FinishShopEntry();
        CloseMenu();
        EventManager.RemoveListener(GameEvent.OnZombieSpawn, OnZombieSpawn);
        if (Instance == this) Instance = null;
    }
    private void OnHexBattleEnded(bool won)
    {
        if (won && CurrentNode == TravelRogueNode.Boss && run?.HasHex(HexType.恶魔契约) == true)
            HealTeam(50);
        if (won && run?.HasHex(HexType.以战养战) == true)
            HealTeam(3);
    }
    private void OnHexEquipmentCrafted()
    {
        if (run?.HasHex(HexType.装备批发商) == true && board != null)
            board.thePoints += 150f;
    }
    private void OnHexNodeStarted()
    {
        if (HexState != null && run != null && HexState.lastNode != run.nodeIndex)
        {
            HexState.lastNode = run.nodeIndex;
            HexState.spentInNode = false;
            HexState.refreshCount = 0;
            HexState.killBoxesThisNode = 0;
            if (HexState.supplyBoxesRemaining > 0)
            {
                HexState.supplyBoxesRemaining--;
                GrantEquipment(RandomEquipmentOfGrade(true), false, false);
            }
        }
        OnInvestmentNodeStarted();
        OnPrismaticInvestmentNodeStarted();
    }
    private void OnHexShopEntered(bool keepOffers = false)
    {
        if (run?.HasHex(HexType.猫瓜严选) == true && !keepOffers)
            ApplyCatShop();
    }
    private void OnHexZombieKilled(Zombie zombie)
    {
        if (run.HasHex(HexType.要就给) && HexState.killBoxesThisNode < 3 && UnityEngine.Random.value < 0.01f)
        {
            HexState.killBoxesThisNode++;
            AddHexGift(UnityEngine.Random.Range(1, 5));
            Save(false);
        }
    }
    private void OnInvestmentBattleEnded(bool won)
    {
        if (InvestmentState != null && won) InvestmentState.battleStreak++;
        else if (InvestmentState != null) InvestmentState.battleStreak = 0;
    }
    private void OnInvestmentBattleStarted()
    {
        if (InvestmentState != null && run != null)
            InvestmentState.lastBattleStart = run.nodeIndex;
    }
    private void OnInvestmentBought(TravelRogueCardData card)
    {
        if (card == null) return;
        int boughtQuality = card.quality;
        if (run != null && run.HasHex((HexType)202201) && boughtQuality == 2)
        {
            var progress = InvestmentProgress((HexType)202201);
            if (progress != null && !progress.done)
            {
                progress.done = true;
                card.quality = 3;
            }
        }
    }
    private void OnInvestmentCrafted()
    {
        if (run?.HasHex(HexType.武力刷新) == true && InvestmentState.craftRewardsThisNode < 3)
        {
            run.freeRefreshes += 2;
            InvestmentState.craftRewardsThisNode++;
        }
    }
    private void OnInvestmentHealthLost(int amount)
    {
        if (amount <= 0 || run == null || !run.HasHex((HexType)130501)) return;
        var progress = InvestmentProgress((HexType)130501);
        if (progress == null) return;
        progress.counter += amount;
        while (progress.counter >= 20)
        {
            progress.counter -= 20;
            if (board != null) board.thePoints += 500f;
            GrantEquipment(RandomEquipmentOfGrade(true), true, false);
        }
    }
    private void OnInvestmentNodeStarted()
    {
        if (InvestmentState != null && run != null && InvestmentState.lastNode != run.nodeIndex)
        {
            InvestmentState.lastNode = run.nodeIndex;
            InvestmentState.spentInNode = false;
            InvestmentState.refreshCount = 0;
            InvestmentState.craftRewardsThisNode = 0;
        }
    }
    private void OnInvestmentRefreshed()
    {
        if (InvestmentState != null) InvestmentState.refreshCount++;
    }
    private void OnInvestmentSelected(HexType hex)
    {
        if (InvestmentState?.progress == null) return;
        InvestmentState.progress.Add(new TravelRogueInvestmentProgress { hex = hex, remainingNodes = 2 });
    }
    private void OnInvestmentSpent(int cost)
    {
        if (InvestmentState != null && cost > 0)
            InvestmentState.spentInNode = true;
    }
    private void OnInvestmentUpgraded() => PayInvestmentMilestones();
    private void OnPrismaticInvestmentBattleEnded(bool won)
    {
        if (PrismaticState != null && run != null) PrismaticState.lastBattleEnded = run.nodeIndex;
    }
    private void OnPrismaticInvestmentBattleStarted()
    {
        if (PrismaticState != null && run != null) PrismaticState.lastBattleStarted = run.nodeIndex;
        RefreshCardStats();
    }
    private void OnPrismaticInvestmentNodeStarted()
    {
        if (PrismaticState == null || PrismaticState.lastNode == run.nodeIndex) return;
        PrismaticState.lastNode = run.nodeIndex;
        if (run.HasHex(HexType.买断制)) GrantInvestmentExperience(4);
    }
    private void OnPrismaticInvestmentRefreshed(bool paid)
    {
        if (paid && run != null && run.HasHex(HexType.淘金客))
            GrantInvestmentExperience(1);
    }
    private void OnPrismaticInvestmentSelected(HexType hex)
    {
        if (PrismaticState?.progress == null) return;
        PrismaticState.progress.Add(new TravelRoguePrismaticInvestmentProgress { hex = hex, selectedNode = run != null ? run.nodeIndex : 0 });
    }
    private void OnPrismaticInvestmentShopUpgraded()
    {
        if (run == null || !run.HasHex(HexType.四费晋升)) return;
        var c = RollShopCardWithQuality(4, null);
        if (c != null) run.ForceReceiveCard(c);
    }
    private void OnPrismaticInvestmentSupplyReceived(List<CardGainEffect> effects, int sourceIndex)
    {
        if (run == null || PrismaticState == null || PrismaticState.lastSupplyNode == run.nodeIndex) return;
        PrismaticState.lastSupplyNode = run.nodeIndex;
        if (run.HasHex(HexType.独家代言))
        {
            var c = RollCardWithQuality(3);
            if (c != null) ReceiveCardWithEffect(c, sourceIndex, effects);
        }
    }
    internal bool SpawnCurrentWave(Board current)
    {
        if (current == null || current != board || run?.phase != TravelRoguePhase.Combat) return false;
        if (run.spawnPlanNode != run.nodeIndex || run.spawnPlan == null || run.spawnPlan.Count == 0)
            ApplySpawnPlan(true);
        int rows = Mathf.Min(current.roadNum, current.roadType.Length);
        int waveIndex = current.theWave - 1;
        if (rows <= 0 || waveIndex < 0 || run.spawnPlan == null ||
            waveIndex >= run.spawnPlan.Count) return false;
        var wave = run.spawnPlan[waveIndex];
        if (wave?.zombies == null || wave.zombies.Count == 0) return false;
        foreach (var spawn in wave.zombies)
        {
            if (spawn == null) continue;
            int id = (int)spawn.zombieType;
            int row = Mathf.Clamp(spawn.row, 0, rows - 1);
            if (current.roadType[row] == 1 && !CreateZombie.CanSpawnOnWater(id))
                row = Array.FindIndex(current.roadType, 0, rows, type => type != 1);
            if (row >= 0) current.SpawnAndCountWaveZombie(id, row);
        }
        return true;
    }

    public void OnWaveStarted()
    {
        if (board == null || run == null) return;
        if (CurrentNode == TravelRogueNode.Boss && !bossSpawned && board.theWave >= board.theMaxWave)
        {
            bossSpawned = true;
            var bosses = RollBosses(Stage);
            if (CreateZombie.Instance != null)
            {
                for (int i = 0; i < bosses.Count; i++)
                {
                    int row = i % Mathf.Max(1, board.roadNum);
                    CreateZombie.Instance.SetZombie(9, row, (int)bosses[i], 0f, false);
                }
            }
        }
    }
    private void OnZombieSpawn(object value)
    {
        if (!(value is Zombie z) || z == null || z.isMindControlled || !OwnsBoard(z.board) || run?.phase != TravelRoguePhase.Combat || Config == null) return;
        int id = z.GetInstanceID();
        if (!scaledZombies.Add(id)) return;
        float mult = Config.basicHealthMultiplier * TravelRogueConfig.DifficultyHealthMultiplier(run.difficulty)
            * TravelRogueHexCatalog.ZombieMultiplier(run.hexes, run.futuresHexes) * PrismaticZombieDifficultyMultiplier;
        mult *= 1f + run.nodeIndex * Mathf.Max(0f, Config.healthPerRound) + Mathf.Max(0, Stage - 1) * Mathf.Max(0f, Config.healthPerStage);
        if (CurrentNode == TravelRogueNode.Encounter)
            mult *= TravelRogueConfig.EncounterHealthMultiplier(run.encounterDifficulty);
        else if (CurrentNode == TravelRogueNode.Boss && TypeConfiguration.HasZombieCategory(z.theZombieType, ZombieCategory.LeaderZombies) && Config.bossHealthMultipliers != null && Config.bossHealthMultipliers.Length > 0)
            mult *= Config.bossHealthMultipliers[Mathf.Clamp(Stage - 1, 0, Config.bossHealthMultipliers.Length - 1)];
        mult = Mathf.Max(0.25f, mult);
        z.theHealth *= mult;
        z.theMaxHealth = Mathf.Max(1, Mathf.RoundToInt(z.theMaxHealth * mult));
        if (z.theFirstArmorMaxHealth > 0)
        {
            z.theFirstArmorHealth = Mathf.RoundToInt(z.theFirstArmorHealth * mult);
            z.theFirstArmorMaxHealth = Mathf.RoundToInt(z.theFirstArmorMaxHealth * mult);
        }
        if (z.theSecondArmorMaxHealth > 0)
        {
            z.theSecondArmorHealth = Mathf.RoundToInt(z.theSecondArmorHealth * mult);
            z.theSecondArmorMaxHealth = Mathf.RoundToInt(z.theSecondArmorMaxHealth * mult);
        }
        z.theSpeed *= 1f + Mathf.Max(0, Stage - 1) * Mathf.Max(0f, Config.speedPerStage);
    }
    private void OpenAllGifts()
    {
        if (run?.gifts == null || run.gifts.Count == 0) return;
        foreach (var g in run.gifts.ToList()) OpenGift(g);
        ShowGifts();
        GameAPP.PlaySound(66);
    }
    public bool OpenChoiceItem(TravelRogueEquipmentId id, int itemIndex)
    {
        if (Instance != this || !IsChoiceItem(id) || !HasItem(id, itemIndex)) return false;
        var choice = new TravelRogueItemChoiceData { item = id, itemIndex = itemIndex };
        if (id != TravelRogueEquipmentId.LuckyBuffToken && !FillEquipmentChoice(choice)) return false;
        run.itemChoice = choice;
        Save(false);
        return id == TravelRogueEquipmentId.LuckyBuffToken ? ShowPlantBuffChoice(choice) : ShowItemChoice();
    }
    public bool OpenGift(TravelRogueGiftData gift)
    {
        if (!OwnsBoard(board) || run?.phase != TravelRoguePhase.Shop || gift == null || run.gifts?.Remove(gift) != true) return false;
        string msg = TakeGift(gift, null);
        if (!string.IsNullOrEmpty(msg)) Notice(msg);
        RebuildCards(false);
        Save(false);
        return true;
    }
    private void OpenManagement() => ShowCards();
    private bool OpenPlantBuffChoice(int itemIndex, TravelRogueCardData card)
    {
        if (run == null || card == null) return false;
        run.itemChoice = new TravelRogueItemChoiceData { item = TravelRogueEquipmentId.LuckyBuffToken, itemIndex = itemIndex, targetCardId = card.id };
        return ShowPlantBuffChoice(run.itemChoice);
    }
    private void OpenRoundPreparation()
    {
        run.phase = TravelRoguePhase.Shop;
        OpenShop();
    }
    private void OpenShop(bool resume = false)
    {
        if (run == null) return;
        run.phase = TravelRoguePhase.Shop;
        CreatePlantSynchronizationButton();
        RebuildPlantSyncPlan();
        bool keepOffers = run.offers?.Count > 0;
        OnHexShopEntered(keepOffers);
        if (run.offers == null || run.offers.Count == 0)
            RollShopOffers(5, 0, false, false, false);
        if (!resume || !keepOffers) run.shopLocked = false;
        ShowShop();
        Save(false);
    }
    private void PayInvestmentMilestones()
    {
        if (InvestmentState?.progress == null || run == null) return;
        for (int i = 0; i < InvestmentState.progress.Count; i++)
        {
            var p = InvestmentState.progress[i];
            if (p == null || p.done) continue;
            if (p.remainingNodes > 0) p.remainingNodes--;
            if (p.remainingNodes <= 0) MatureInvestment(p);
        }
    }
    private TravelRogueCardData PlantBuffChoiceCard(TravelRogueItemChoiceData choice) => run?.cards?.FirstOrDefault(c => c != null && choice != null && c.id == choice.targetCardId);
    public float PlantEquipmentScale(TravelRoguePlantData snapshot, string source)
    {
        if (snapshot != null && !string.IsNullOrEmpty(source) && snapshot.ultimateSources != null && snapshot.ultimateSources.Contains(source))
            return 2f;
        return HasEquipmentPrivilege(source) ? 2f : 1f;
    }
    public static TravelRoguePlantGroup PlantGroup(PlantType plant)
    {
        if (Lawnf.IsUltiPlant((int)plant)) return TravelRoguePlantGroup.Ultimate;
        if (Lawnf.IsSuperPlant((int)plant)) return TravelRoguePlantGroup.Super;
        if (Lawnf.IsBasicPlant((int)plant)) return TravelRoguePlantGroup.Basic;
        return TravelRoguePlantGroup.Fusion;
    }
    private bool PlantSyncPlanChanged()
    {
        if (plantSyncCardsDirty || plantSyncPlanDirty) return true;
        int n = board?.plantArray != null ? board.plantArray.Count(g => g != null) : 0;
        return n != plantSyncPlants.Count;
    }
    private static int PlantSyncSunCost(int fullCost, int units) => Mathf.Max(0, Mathf.RoundToInt(fullCost * 0.25f * Mathf.Max(1, units)));
    private static long SyncCharge(long cost) => Lawnf.TravelDebuff(37) ? (long)Math.Round(cost * 1.5d) : cost;

    public TravelRoguePlant PlantSyncTargetAt(CardUI view, Vector2 screenPosition)
    {
        if (view?.travelRogueCard == null || Camera.main == null) return null;
        Vector2 world = Camera.main.ScreenToWorldPoint(screenPosition);
        var snap = heldPlantSyncCard == view && HeldPlantSyncSnapshot != null
            ? HeldPlantSyncSnapshot : view.travelRogueCard.Snapshot();
        for (int i = 0; i < plantSyncTargets.Count; i++)
        {
            var t = plantSyncTargets[i];
            if (t?.component != null && t.plant != null && t.component.data != null &&
                t.component.data.CanSynchronize((PlantType)t.plant.thePlantType, snap) &&
                t.component.IsPointerOnSyncIcon(world))
                return t.component;
        }
        return null;
    }
    private void PlayCardGainEffects(List<CardGainEffect> effects) { preparation?.Refresh(); }
    private async UniTask PlayRoundInterlude()
    {
        if (run?.phase != TravelRoguePhase.Intermission) return;
        var current = run;
        int node = current.nodeIndex;
        board.droppedAwardOrOver = true;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.InInterlude;
        Time.timeScale = GameSpeedMgr.Normalize(GameAPP.gameSpeed);
        float delay = Mathf.Max(0f, Config.intermissionDelay);
        GameAPP.PlaySound(32);
        InGameText.Instance?.EnableText("更多的僵尸要来了！", delay);
        if (await UniTask.Delay(TimeSpan.FromSeconds(delay), true, PlayerLoopTiming.Update,
            this.GetCancellationTokenOnDestroy()).SuppressCancellationThrow()) return;
        if (!OwnsBoard(board) || run != current || run.nodeIndex != node || run.phase != TravelRoguePhase.Intermission) return;
        InGameText.Instance?.TimeOver();
        int completedNode = Mathf.Max(0, run.nodeIndex - 1);
        int stage = Config.StageAt(completedNode);
        int round = Config.RoundInStage(completedNode) + 1;
        run.stagesWithHex ??= new List<int>();
        if (round == (stage == 1 ? 2 : 1) && !run.stagesWithHex.Contains(stage))
        {
            run.draftStage = stage;
            run.phase = TravelRoguePhase.Hex;
            ShowHex();
            return;
        }
        OpenNodePreparation();
    }
    private void PlayShopAnimation(string trigger, Action next)
    {
        FinishShopEntry();
        if (shopAnimator != null) shopAnimator.Play(trigger, next, FinishShopEntry);
        else next?.Invoke();
    }
    private bool PrepareGiftReward(TravelRogueGiftData gift, int rewardQuality)
    {
        if (gift == null) return false;
        if (gift.kind == TravelRogueGiftRewardKind.Equipment && gift.equipment == TravelRogueEquipmentId.None)
            gift.equipment = RandomEquipmentOfGrade(rewardQuality <= 1);
        if (gift.kind == TravelRogueGiftRewardKind.Cards)
        {
            gift.cards ??= new List<TravelRogueCardData>();
            while (gift.cards.Count < Mathf.Max(1, gift.amount))
            {
                var card = RollCardWithQuality(Mathf.Clamp(rewardQuality, 1, 5));
                if (card == null) break;
                gift.cards.Add(card);
            }
        }
        return true;
    }
    private static SaveBoardData resumeBoard;

    public static void PrepareRun(SurvivalData saved)
    {
        bool resumable = saved?.travelRogueRun != null && !saved.travelRogueAbandoned
            && saved.travelRogueRun.phase != TravelRoguePhase.Finished;
        resumeBoard = resumable ? saved.boardData : null;
        run = resumable ? saved.travelRogueRun : NewRun();
        run.NormalizeEquipment();
        run.NormalizeCardSlots();
    }
    private void PrepareShopPlantPools(HashSet<PlantType> excluded = null)
    {
        if (plantPools[0] == null || plantPools[0].Count == 0) BuildPlantPools();
        shopExcludedPlants.Clear();
        if (excluded != null)
            foreach (var p in excluded) shopExcludedPlants.Add(p);
        ownedShopPlants.Clear();
        ownedShopPlantTypes.Clear();
        if (run?.cards != null)
        {
            foreach (var c in run.cards)
            {
                if (c != null && ownedShopPlantTypes.Add(c.plant) && !shopExcludedPlants.Contains(c.plant))
                    ownedShopPlants.Add(c.plant);
            }
        }
        for (int i = 0; i < 4; i++)
            availablePlantCounts[i] = plantPools[i] != null ? plantPools[i].Count(p => !shopExcludedPlants.Contains(p)) : 0;
    }
    private void PrepareUpcomingSpawns()
    {
        if (run == null) return;
        EnsureSpawnPlan(UpcomingCombatNode());
    }
    public TravelRogueEquipmentId PreviewEquipmentOnCard(TravelRogueCardData card, int inventoryIndex, out bool ultimate)
    {
        ultimate = false;
        if (card == null || run?.inventory == null || inventoryIndex < 0 || inventoryIndex >= run.inventory.Count)
            return TravelRogueEquipmentId.None;
        var eq = run.inventory[inventoryIndex];
        if (PrismaticFusionSlot(card, inventoryIndex) >= 0)
        {
            ultimate = true;
            return eq;
        }
        int matchIdx = CardEquipmentMaterial(card, eq);
        if (matchIdx >= 0)
        {
            var r = TravelRogueEquipmentCatalog.Match(card.equipment[matchIdx], eq);
            return r != null ? r.result : eq;
        }
        return eq;
    }
    public float PrismaticEquipmentScale(TravelRogueEquipmentId id, string sourceGuid) => HasEquipmentPrivilege(sourceGuid) ? 2f : 1f;
    public string PrismaticInventoryHint(int inventoryIndex) => run != null && IsUltimateEquipment(inventoryIndex < run.inventory.Count ? run.inventory[inventoryIndex] : TravelRogueEquipmentId.None, run.InventorySourceAt(inventoryIndex)) ? "究极强化(x2)" : string.Empty;
    public float PrismaticPlantDamageBonus(TravelRoguePlant plant) => PrismaticState != null && PrismaticState.endorsement != TravelRogueEquipmentId.None && plant?.data?.equipment?.Contains(PrismaticState.endorsement) == true ? 0.4f : 0f;
    public float PrismaticPlantHealthMultiplier(TravelRoguePlant plant) => PrismaticState != null && PrismaticState.endorsement != TravelRogueEquipmentId.None && plant?.data?.equipment?.Contains(PrismaticState.endorsement) == true ? 1.3f : 1f;
    private List<TravelRoguePlant> PrismaticPlants() => board?.plantArray != null ? board.plantArray.Where(g => g != null).Select(g => g.GetComponent<TravelRoguePlant>()).Where(tp => tp != null).ToList() : new List<TravelRoguePlant>();
    private TravelRoguePrismaticInvestmentProgress PrismaticProgress(HexType hex) => PrismaticState?.progress?.FirstOrDefault(p => p != null && p.hex == hex);
    private TravelRogueEquipmentId PrismaticRewardEquipment(TravelRogueEquipmentId id) => id == TravelRogueEquipmentId.None ? RandomEquipmentOfGrade(false) : id;
    private void QueueInvestmentChoice(TravelRogueHexTier tier, bool fromFutures = false)
    {
        if (InvestmentState == null) return;
        if (InvestmentState.choices == null) InvestmentState.choices = new List<TravelRogueInvestmentChoice>();
        InvestmentState.choices.Add(new TravelRogueInvestmentChoice { tier = tier, fromFutures = fromFutures });
    }
    private void RaiseShopLevel()
    {
        if (run == null || run.shopLevel >= 9) return;
        run.shopLevel = Mathf.Min(9, run.shopLevel + 1);
        OnInvestmentUpgraded();
        OnPrismaticInvestmentShopUpgraded();
        if (run.HasHex(HexType.内鬼交易))
        {
            RollShopOffers();
            foreach (var offer in run.offers.OrderByDescending(card => card.price).Take(3))
            {
                offer.sold = true;
                run.ForceReceiveCard(offer);
            }
        }
        UpdateLevelText();
        GameAPP.PlaySound(5);
    }
    private TravelRogueEquipmentId RandomEquipmentOfGrade(bool basic)
    {
        if (basic) return Config != null ? Config.RandomBasicEquipment() : (TravelRogueEquipmentId)UnityEngine.Random.Range(1, 7);
        return (TravelRogueEquipmentId)UnityEngine.Random.Range(7, 28);
    }
    private void RebuildCards(bool captureCooldowns = true)
    {
        if (captureCooldowns) CaptureCooldowns();
        cardViews.Clear();
        removedCardViews.Clear();
        if (run == null) return;
        var active = run.ActiveCards.ToList();
        var existingCards = InGameUI.Instance?.cards != null ? InGameUI.Instance.cards.Where(c => c != null).ToList() : new List<CardUI>();
        for (int i = 0; i < activeCardSlots.Length; i++) activeCardSlots[i] = null;
        for (int i = 0; i < active.Count && i < activeCardSlots.Length; i++)
        {
            var data = active[i];
            var view = i < existingCards.Count ? existingCards[i]
                : InGameUIMgr.Instance?.CreateAndAddCard((int)data.plant, true, true, false);
            if (view != null)
            {
                view.travelRogueCard = data;
                view.ChangeCardSprite(data.plant);
                view.theSeedCost = Config != null ? Config.CardSunCost(data) : view.theSeedCost;
                view.travelRogueCooldownScale = Config != null ? Config.CardCooldownMultiplier(data) : 1f;
                view.disabled = false;
                if (data.cooldown > 0f) view.CD = Mathf.Min(view.fullCD, data.cooldown);
                activeCardSlots[i] = view;
                cardViews[data.id] = view;
            }
        }
        for (int i = active.Count; i < existingCards.Count; i++)
        {
            var view = existingCards[i];
            InGameUIMgr.Instance?.RemoveCardFromBank(view.gameObject);
            view.gameObject.SetActive(false);
            Destroy(view.gameObject);
        }
        plantSyncCardsDirty = true;
        RefreshCardStats();
        preparation?.Refresh();
    }
    private void RebuildPlantSyncPlan()
    {
        plantSyncCards.Clear();
        plantSyncTargets.Clear();
        plantSyncPlants.Clear();
        plantSyncLiving.Clear();
        plantSyncSunCost = 0;
        if (run != null)
        {
            foreach (var c in run.ActiveCards)
            {
                if (c == null) continue;
                plantSyncCards.Add(new PlantSyncCard
                {
                    card = c,
                    snapshot = c.Snapshot(),
                    sunCost = Config != null ? Config.CardSunCost(c) : 100
                });
            }
        }
        if (board?.plantArray != null)
        {
            for (int i = 0; i < board.plantArray.Length; i++)
            {
                var go = board.plantArray[i];
                if (go == null) continue;
                var p = go.GetComponent<Plant>();
                if (!IsLivingPlantSyncTarget(p)) continue;
                plantSyncPlants.Add(p);
                plantSyncLiving.Add(true);
                if (p.TryGetComponent<TravelRoguePlant>(out var tp) && tp.data != null)
                {
                    var matching = plantSyncCards.Where(sc => tp.data.CanSynchronize((PlantType)p.thePlantType, sc.snapshot)).ToList();
                    if (matching.Count > 0)
                    {
                        plantSyncTargets.Add(new PlantSyncTarget { plant = p, component = tp, cards = matching });
                        int units = tp.data.SynchronizationUnits((PlantType)p.thePlantType, matching[0].snapshot);
                        plantSyncSunCost += PlantSyncSunCost(matching[0].sunCost, units);
                    }
                }
            }
        }
        plantSyncCardsDirty = false;
        plantSyncPlanDirty = false;
    }
    private bool ReceiveCardWithEffect(TravelRogueCardData card, int optionIndex, List<CardGainEffect> effects)
    {
        if (run == null || card == null || !run.ForceReceiveCard(card)) return false;
        effects?.Add(new CardGainEffect { card = card, quality = card.quality });
        RebuildCards(false);
        return true;
    }
    private void ReceiveInvestmentHex(HexType hex, bool fromFutures = false)
    {
        if (run == null || run.HasHex(hex)) return;
        run.hexes ??= new List<HexType>();
        run.hexes.Add(hex);
        if (fromFutures)
        {
            run.futuresHexes ??= new List<HexType>();
            run.futuresHexes.Add(hex);
        }
        ApplyHexSelection(hex);
    }
    private bool ReceiveInvestmentSupply(List<TravelRogueCardData> choices, TravelRogueCardData selected, List<CardGainEffect> effects)
    {
        if (selected == null || run == null) return false;
        run.ForceReceiveCard(selected);
        run.choices?.Clear();
        RebuildCards(false);
        return true;
    }
    private void RefillRewardMowers()
    {
        if (CurrentNode == TravelRogueNode.Reward && combatReady)
            ResetMowers();
    }
    public bool ReforgeInventoryItem(TravelRogueEquipmentId id, int itemIndex, int equipmentIndex)
    {
        if (run?.inventory == null || !HasItem(id, itemIndex)) return false;
        if (equipmentIndex < 0 || equipmentIndex >= run.inventory.Count) return false;
        var nextEq = RollReforgedEquipment(id, run.inventory[equipmentIndex]);
        if (nextEq == TravelRogueEquipmentId.None) return false;
        run.ReplaceInventory(equipmentIndex, nextEq);
        run.items.RemoveAt(itemIndex);
        RefreshShopArea();
        return true;
    }
    private string RefreshButtonText() => run != null && run.freeRefreshes > 0 ? $"免费刷新 ({run.freeRefreshes})" : $"刷新商店 ({(Config != null ? Config.refreshCost : 200)})";
    private void RefreshCardStats()
    {
        if (run?.cards == null) return;
        foreach (var c in run.cards)
        {
            if (c == null) continue;
            if (CardView(c.id) is CardUI ui && ui != null)
            {
                if (Config != null)
                {
                    ui.theSeedCost = Config.CardSunCost(c);
                    ui.travelRogueCooldownScale = Config.CardCooldownMultiplier(c);
                }
            }
        }
    }
    private bool RefreshHexOption(HexType expected)
    {
        if (run?.hexChoices == null) return false;
        int idx = run.hexChoices.IndexOf(expected);
        if (idx < 0 || run.hexRefreshedChoices?.Contains(expected) == true) return false;
        var pool = HexRefreshPool(run.hexChoices, expected);
        if (pool.Count == 0) return false;
        run.hexChoices[idx] = pool[UnityEngine.Random.Range(0, pool.Count)];
        if (run.hexRefreshedChoices == null) run.hexRefreshedChoices = new List<HexType>();
        run.hexRefreshedChoices.Add(run.hexChoices[idx]);
        Save(false);
        ShowHex();
        return true;
    }
    private bool RefreshInvestmentOption(TravelRogueInvestmentChoice choice, HexType expected) => RefreshHexOption(expected);
    private void BeginManualPlantSync()
    {
        if (board == null || !PlantSynchronizationAllowed || ManualPlantSynchronization || plantSyncButton == null)
            return;
        CloseMenu();
        previousManualSyncTimeScale = Time.timeScale;
        previousManualSyncStatus = GameAPP.theGameStatus;
        ManualPlantSynchronization = true;
        // Pause the simulation while the normal live-board touch router stays active.
        Time.timeScale = 0f;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
        RefreshPlantSynchronizationButton();
    }

    private void ReturnFromManualPlantSync()
    {
        if (!ManualPlantSynchronization) return;
        Mouse.Instance?.CancelManualPlantSync();
        ManualPlantSynchronization = false;
        HeldPlantSyncSnapshot = null;
        heldPlantSyncCard = null;
        HoveredPlantSyncTarget = null;
        Time.timeScale = previousManualSyncTimeScale;
        GameAPP.theGameStatus = previousManualSyncStatus;
        RefreshPlantSynchronizationButton();
        ShowShop();
    }

    private void RefreshPlantSynchronizationButton()
    {
        if (plantSyncButton != null)
        {
            bool hasWork = PlantSynchronizationAllowed && plantSyncCards.Count > 0 && plantSyncTargets.Count > 0;
            plantSyncButton.gameObject.SetActive(ManualPlantSynchronization || hasWork);
            plantSyncButton.Interactable = ManualPlantSynchronization ||
                (hasWork && board != null && board.theSun >= SyncCharge(plantSyncSunCost));
        }
        if (plantSyncCostLabel != null)
        {
            string text = ManualPlantSynchronization ? "返回商店" : plantSyncSunCost > 0 ? $"同步 {plantSyncSunCost}" : "同步";
            if (plantSyncCostLabel.text != text) plantSyncCostLabel.text = text;
        }
    }
    public bool RefreshShop()
    {
        if (run?.phase != TravelRoguePhase.Shop || !InvestmentRefreshAllowed) return false;
        bool paid = false;
        if (run.freeRefreshes > 0) run.freeRefreshes--;
        else
        {
            int cost = Config != null ? Config.refreshCost : 200;
            if (!SpendPoints(cost)) { Notice("积分不足"); return false; }
            paid = true;
        }
        RollShopOffers(5, 0, false, true, paid);
        ShowShop();
        Save(false);
        return true;
    }
    public void RefreshShopArea()
    {
        preparation?.Refresh();
        if (menu != null && run?.phase == TravelRoguePhase.Shop) ShowShop();
    }
    public void RegisterKill(Zombie zombie, int reason)
    {
        if (zombie == null || !OwnsBoard(zombie.board) || run?.phase != TravelRoguePhase.Combat || zombie.isMindControlled) return;
        OnHexZombieKilled(zombie);
        float chance = Config != null ? Config.giftChance : 0.15f;
        if (CurrentNode != TravelRogueNode.Reward) return;
        if (run.giftDropNode != run.nodeIndex)
        {
            run.giftDropNode = run.nodeIndex;
            run.giftDropCount = 0;
        }
        if (run.giftDropCount >= 10) return;
        if (UnityEngine.Random.value < chance)
        {
            int[] weights = Config != null ? Config.RewardGiftQualityWeights(Stage) : new[] { 65, 25, 10, 0, 0 };
            int q = Mathf.Clamp(TravelRogueConfig.WeightedIndex(weights) + 1, 1, 5);
            var reward = Config != null ? Config.RollGiftReward(q) : new TravelRogueGiftRewardData { kind = TravelRogueGiftRewardKind.Points, amount = 150, maxAmount = 150, quality = q };
            var gift = new TravelRogueGiftData
            {
                id = ++run.nextId,
                quality = q,
                x = zombie.transform.position.x,
                y = zombie.transform.position.y,
                amount = reward != null ? UnityEngine.Random.Range(reward.amount, Mathf.Max(reward.amount, reward.maxAmount) + 1) : 150,
                equipment = TravelRogueEquipmentId.None,
                kind = reward != null ? reward.kind : TravelRogueGiftRewardKind.Points,
                item = reward != null ? reward.item : TravelRogueEquipmentId.None
            };
            PrepareGiftReward(gift, reward?.quality ?? q);
            run.giftDropCount++;
            if (run.gifts == null) run.gifts = new List<TravelRogueGiftData>();
            run.gifts.Add(gift);
            TravelRogueGift.Create(this, gift);
            Save(false);
        }
    }
    private void ReplaceInvestmentCard(TravelRogueCardData card, int quality)
    {
        if (card == null) return;
        var next = RollCardWithQuality(quality);
        if (next != null) card.plant = next.plant;
    }
    private void ResetMowers()
    {
        if (board == null || run == null) return;
        var cm = board.GetComponent<CreateMower>();
        if (cm != null && board.roadType != null)
            cm.SetMower(board.roadType);
        int count = 0;
        if (board.mowerArray != null)
            for (int i = 0; i < board.mowerArray.Length; i++)
                if (board.mowerArray[i] != null) count++;
        run.roundMowerCount = count;
    }
    private void RestoreDamageReport()
    {
        if (run?.damageReport == null) return;
        long best = -1;
        for (int i = 0; i < run.damageReport.Count; i++)
        {
            var r = run.damageReport[i];
            if (r != null && r.damage > best) { best = r.damage; run.damageLeader = r.plant; }
        }
    }
    private void ReturnInvestmentEquipment(TravelRogueCardData card) { UnequipCard(card); }
    private void ReturnToPhase()
    {
        if (run == null) return;
        switch (run.phase)
        {
            case TravelRoguePhase.Difficulty:
                // Older checkpoints can still be waiting at the opening difficulty screen.
                StartOpeningShop();
                break;
            case TravelRoguePhase.Intermission:
                PlayRoundInterlude().Forget();
                break;
            case TravelRoguePhase.Hex:
                ShowHex();
                break;
            case TravelRoguePhase.Supply:
                ShowSupply();
                break;
            case TravelRoguePhase.Encounter:
                ShowEncounter();
                break;
            case TravelRoguePhase.Opening:
                StartOpeningShop();
                break;
            case TravelRoguePhase.Shop:
                if (ItemChoicePending && HasItem(run.itemChoice.item, run.itemChoice.itemIndex))
                {
                    if (run.itemChoice.item == TravelRogueEquipmentId.LuckyBuffToken) ShowPlantBuffChoice(run.itemChoice);
                    else ShowItemChoice();
                    break;
                }
                if (run.openingShop) StartOpeningShop();
                else OpenShop(resume: true);
                break;
            case TravelRoguePhase.Combat:
                StartCombat(true);
                break;
            case TravelRoguePhase.Finished:
                FinishRun();
                break;
            default:
                OpenShop();
                break;
        }
    }
    private List<ZombieType> RollBosses(int stage)
    {
        int cnt = Config != null && run != null ? Config.BossCount(stage, run.difficulty) : 1;
        var list = new List<ZombieType>();
        var pool = TypeConfiguration.GetZombies(ZombieCategory.LeaderZombies).ToList();
        while (list.Count < cnt && pool.Count > 0)
        {
            int pick = UnityEngine.Random.Range(0, pool.Count);
            list.Add((ZombieType)pool[pick]);
            pool.RemoveAt(pick);
        }
        return list;
    }
    public TravelRogueCardData RollCard() => RollShopCardWithQuality(0, null);
    private TravelRogueCardData RollCardWithQuality(int quality, HashSet<PlantType> excluded = null)
    {
        if (plantPools[0] == null || plantPools[0].Count == 0) BuildPlantPools();
        var weights = Config != null && run != null ? (int[])Config.PlantGroupWeights(run.shopLevel).Clone() : new[] { 70, 20, 8, 2 };
        for (int g = 0; g < 4; g++)
        {
            if (plantPools[g] == null || !plantPools[g].Any(p => excluded == null || !excluded.Contains(p)))
                weights[g] = 0;
        }
        int grp = TravelRogueConfig.WeightedIndex(weights);
        if (grp < 0 || plantPools[grp] == null || plantPools[grp].Count == 0)
        {
            grp = 0;
            for (int g = 0; g < 4; g++)
                if (plantPools[g] != null && plantPools[g].Count > 0) { grp = g; break; }
        }
        var pool = plantPools[grp].Where(p => excluded == null || !excluded.Contains(p)).ToList();
        if (pool.Count == 0) pool = plantPools[grp];
        if (pool == null || pool.Count == 0) return null;
        var pt = pool[UnityEngine.Random.Range(0, pool.Count)];
        int q = quality > 0 ? quality : (Config != null && run != null ? TravelRogueConfig.WeightedIndex(Config.ShopQualityWeights(run.shopLevel)) + 1 : 1);
        q = Mathf.Clamp(q, 1, quality > 0 ? TravelRogueConfig.maxCardQuality : 4);
        int price = Config != null ? Config.CardPrice((TravelRoguePlantGroup)grp, q) : 100 * q;
        return new TravelRogueCardData { id = run != null ? ++run.nextId : 1, plant = pt, quality = q, price = price };
    }
    private void RollInvestmentChoices(TravelRogueInvestmentChoice choice)
    {
        if (run == null || choice == null) return;
        if (run.hexChoices == null) run.hexChoices = new List<HexType>();
        run.hexChoices.Clear();
        run.hexChoices.Add(HexType.特战资金);
        run.hexChoices.Add(HexType.经验到账);
        run.hexChoices.Add(HexType.免费午餐);
    }
    private TravelRogueCardData RollOwnedShopCard(int quality)
    {
        if (ownedShopPlants.Count == 0) return null;
        var pt = ownedShopPlants[UnityEngine.Random.Range(0, ownedShopPlants.Count)];
        int q = quality > 0 ? quality : (Config != null && run != null ? TravelRogueConfig.WeightedIndex(Config.ShopQualityWeights(run.shopLevel)) + 1 : 1);
        q = Mathf.Clamp(q, 1, 4);
        int price = Config != null ? Config.CardPrice(PlantGroup(pt), q) : 100 * q;
        return new TravelRogueCardData { id = run != null ? ++run.nextId : 1, plant = pt, quality = q, price = price };
    }
    private TravelRogueEquipmentId RollReforgedEquipment(TravelRogueEquipmentId tool, TravelRogueEquipmentId original)
    {
        if (Config == null) return TravelRogueEquipmentId.TacticalKnife;
        return Config.RandomOtherEquipment(original);
    }
    private TravelRogueCardData RollShopCardWithQuality(int quality, HashSet<PlantType> excluded = null)
    {
        PrepareShopPlantPools(excluded);
        TravelRogueCardData card = null;
        if (ownedShopPlants.Count > 0 && Config != null && run != null &&
            UnityEngine.Random.value < Config.ShopOwnedPlantChance(run.shopLevel))
        {
            card = RollOwnedShopCard(quality);
        }
        if (card == null)
            card = RollCardWithQuality(quality, excluded ?? shopExcludedPlants);
        if (card == null && ownedShopPlants.Count > 0)
            card = RollOwnedShopCard(quality);
        if (card != null) ApplyShopQualityFloor(card);
        return card;
    }
    private void RollShopOffers(int count = 5, int quality = 0, bool unique = false, bool refresh = false, bool paid = false)
    {
        if (run == null) return;
        if (run.offers == null) run.offers = new List<TravelRogueCardData>();
        run.offers.Clear();
        var used = unique ? new HashSet<PlantType>() : null;
        for (int i = 0; i < count; i++)
        {
            var c = RollShopCardWithQuality(quality, used);
            if (c != null)
            {
                run.offers.Add(c);
                used?.Add(c.plant);
            }
        }
        if (refresh)
        {
            OnInvestmentRefreshed();
            OnPrismaticInvestmentRefreshed(paid);
        }
    }
    private void Save(bool combatStart = false)
    {
        if (run == null) return;
        if (combatStart) CaptureCooldowns();
        var captured = CaptureForSave();
        if (board != null)
        {
            EvolutionModeSaves.Current.SaveTravelRogue(new SurvivalData
            {
                savedTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                travelRogueRun = captured,
                boardData = SaveBoardData.Capture(board)
            });
        }
    }
    public void SaveCardEquipmentUse(CardUI card) { if (ConsumeCardEquipmentUse(card, out _, out _)) Save(false); }
    private void SelectHex(HexType hex)
    {
        if (run == null) return;
        if (run.phase != TravelRoguePhase.Hex || run.hexChoices?.Contains(hex) != true) return;
        if (run.HasHex(hex)) return;
        run.stagesWithHex ??= new List<int>();
        int stage = run.draftStage > 0 ? run.draftStage : Stage;
        run.draftStage = 0;
        if (!run.stagesWithHex.Contains(stage)) run.stagesWithHex.Add(stage);
        run.hexChoices?.Clear();
        run.hexRefreshedChoices?.Clear();
        ReceiveInvestmentHex(hex);
        CaptureCooldowns();
        RebuildCards(false);
        OpenNodePreparation();
    }
    private void SelectSpawnRoute()
    {
        var routes = Config != null ? Config.SpawnRoutesForStage(Stage) : new List<RandomZombieType> { RandomZombieType.Default };
        var opts = routes.Select(r => new Option
        {
            title = SpawnRouteName(r),
            text = $"选择出怪路线: {SpawnRouteName(r)}",
            showPreview = false,
            click = () => { if (run != null) run.spawnRoute = r; ApplySpawnPlan(false); ShowStageSpawns(); }
        }).ToList();
        Show("选择僵尸路线", opts, ManagementCommands(), true);
    }
    public bool SellCard(int id)
    {
        if (run?.cards == null) return false;
        var card = run.cards.FirstOrDefault(x => x != null && x.id == id);
        if (card == null) return false;
        int val = run.CardValue(card);
        if (card.equipment != null && card.equipment.Count > 0)
        {
            card.EnsureEquipmentSources();
            run.AddInventoryRange(card.equipment, card.equipmentSources);
        }
        run.cards.Remove(card);
        run.NormalizeCardSlots();
        if (board != null) board.thePoints += val;
        RebuildCards(false);
        UpdateLevelText();
        Save(false);
        return true;
    }
    public bool SellPreparationCard(int id) => SellCard(id);
    private void SettleRoundIncome(bool won)
    {
        if (run == null || roundIncomeSettled) return;
        roundIncomeSettled = true;
        int basePts = Config != null ? Config.clearPoints : 500;
        if (CurrentNode == TravelRogueNode.Boss && Config != null)
            basePts += Config.bossClearBonus;
        if (won && !run.homeEnteredThisRound)
            run.winStreak++;
        else if (!InvestmentPreservesStreak)
            run.winStreak = 0;

        float balance = board != null ? board.thePoints : 0f;
        int interest = InterestPoints(balance);
        int streakPts = Config != null ? Mathf.RoundToInt(Config.StreakPoints(run.winStreak) * PrismaticStreakMultiplier) : 0;
        var inc = new TravelRogueIncomeData
        {
            basePoints = basePts,
            streakPoints = streakPts,
            interestPoints = interest,
            bonusPoints = 0,
            interestBalance = balance,
            winStreak = run.winStreak,
            lostMower = run.lostMowerThisRound,
            homeEntered = run.homeEnteredThisRound
        };
        run.lastIncome = inc;
        if (board != null) board.thePoints += inc.Total;
    }
    private string ShopDescription() => $"{Wallet} | {IncomeDescription()}";
    public int[] ShopPlantCounts() => (int[])availablePlantCounts.Clone();
    public float[] ShopPlantOdds(int level)
    {
        var odds = new float[plantPools.Length];
        foreach (var plant in ShopPlantProbabilities(level))
            odds[(int)PlantGroup(plant.Key)] += plant.Value;
        return odds;
    }
    public float[] ShopQualityOdds(int level)
    {
        var weights = Config.ShopQualityWeights(level);
        var raw = NormalizedShopOdds(weights, weights.Length);
        var odds = new float[4];
        if (raw.Sum() == 0f) odds[0] = 1f;
        for (int i = 0; i < raw.Length; i++) odds[Mathf.Min(i, 3)] += raw[i];
        float floorChance = ShopPlantProbabilities(level).Where(p => HasPrismaticCard(p.Key)).Sum(p => p.Value);
        for (int i = 0; i < 3; i++)
        {
            float raised = odds[i] * floorChance;
            odds[i] -= raised;
            odds[3] += raised;
        }
        return odds;
    }
    private Dictionary<PlantType, float> ShopPlantProbabilities(int level)
    {
        PrepareShopPlantPools();
        var weights = Config.PlantGroupWeights(level).Select((weight, i) =>
            availablePlantCounts[i] > 0 ? (float)weight : 0f).ToArray();
        var groups = NormalizedShopOdds(weights, weights.Length);
        if (groups.Sum() == 0f)
        {
            int first = Array.FindIndex(availablePlantCounts, count => count > 0);
            if (first >= 0) groups[first] = 1f;
        }
        float ownedChance = ownedShopPlants.Count > 0 ? Config.ShopOwnedPlantChance(level) : 0f;
        var probabilities = new Dictionary<PlantType, float>();
        for (int i = 0; i < plantPools.Length; i++)
        {
            if (availablePlantCounts[i] == 0) continue;
            float chance = (1f - ownedChance) * groups[i] / availablePlantCounts[i];
            foreach (var plant in plantPools[i]) probabilities[plant] = chance;
        }
        foreach (var plant in ownedShopPlants)
        {
            probabilities.TryGetValue(plant, out float chance);
            probabilities[plant] = chance + ownedChance / ownedShopPlants.Count;
        }
        return probabilities;
    }
    private int ShopUpgradeBaseCost()
    {
        int lvl = run != null ? Mathf.Max(1, run.shopLevel) : 1;
        int baseCost = Config != null ? Config.shopUpgradeCost : 400;
        int step = Config != null ? Config.shopUpgradeStep : 200;
        int price = Mathf.Max(1, baseCost + (lvl - 1) * step);
        return run?.HasHex(HexType.内鬼交易) == true ? Mathf.CeilToInt(price * 0.75f) : price;
    }
    private int ShopUpgradeCost()
    {
        int credit = InvestmentState != null ? InvestmentState.upgradeCredit : 0;
        return Mathf.Max(0, ShopUpgradeBaseCost() - credit);
    }
    private int ShopUpgradeHealthCost() => Mathf.CeilToInt(ShopUpgradeCost() / 100f);
    private void Show(string title, List<Option> options, List<Command> commands, bool resetPage = true)
    {
        FinishShopEntry();
        showingShop = false;
        if (menu == null)
        {
            var canvas = GameAPP.canvas != null && GameAPP.canvas.activeInHierarchy
                ? GameAPP.canvas : GameAPP.canvasUp;
            var asset = Resources.Load<GameObject>("ui/prefabs/MultipleChoiceMenu3");
            if (canvas == null || !canvas.activeInHierarchy || asset == null
                || !asset.TryGetComponent<MultipleChoiceMenu3>(out var prefab))
            {
                Debug.LogError("TravelRogue shop requires its choice menu prefab and an active game canvas.");
                return;
            }
            menu = Instantiate(prefab, canvas.transform, false);
            menu.gameObject.SetActive(true);
            menu.ApplyTravelShopLayout();
            if (board != null && board.theInGameUI != null)
                menu.HideObjects(new[] { board.theInGameUI });
            menu.SetPaused(true);
            preparation = menu.GetComponentInChildren<TravelRoguePreparation>(true);
            shopAnimator = menu.GetComponentInChildren<TravelRogueShopAnimator>(true);
            if (preparation != null) preparation.Bind(this);
        }
        if (preparation != null) preparation.SetVisible(false);
        menu.SetContent(title, MenuNodeDescription(), options, commands, resetPage);
    }
    private void ShowAlmanac() => UIMgr.EnterAlmanac(false);
    private void ShowCards()
    {
        if (run?.cards == null) return;
        var opts = run.cards.Where(c => c != null).Select(c => CardOption(c, () => { if (SellCard(c.id)) ShowCards(); }, $"出售 +{run.CardValue(c)}")).ToList();
        Show("当前卡牌阵容", opts, ManagementCommands(), true);
        if (preparation != null)
        {
            preparation.SetVisible(true);
            preparation.Refresh();
        }
    }
    private void ShowDifficulty()
    {
        var opts = new List<Option>
        {
            new Option { title = "简单", text = "僵尸基础血量 x1", showPreview = false, click = () => ChooseDifficulty(TravelRogueDifficulty.Easy) },
            new Option { title = "普通", text = "僵尸基础血量 x2", showPreview = false, click = () => ChooseDifficulty(TravelRogueDifficulty.Normal) },
            new Option { title = "困难", text = "僵尸基础血量 x4", showPreview = false, click = () => ChooseDifficulty(TravelRogueDifficulty.Hard) }
        };
        Show("选择难度", opts, new List<Command>(), true);
    }
    private void ChooseDifficulty(TravelRogueDifficulty difficulty)
    {
        if (run == null || run.nodeIndex != 0) return;
        run.difficulty = difficulty;
        if (run.openingShop || run.phase == TravelRoguePhase.Difficulty) StartOpeningShop();
        else OpenShop(true);
    }
    private void ShowEncounter()
    {
        var opts = new List<Option>
        {
            new Option { title = "补充积分", text = "获得 500 积分并跳过奇遇战斗", showPreview = false, click = () => { if (board != null) board.thePoints += 500f; EnterNextNode(); } },
            new Option { title = "迎战奇遇", text = "提升奇遇难度并获得丰厚战利品", showPreview = false, click = () => { if (run != null) run.encounterDifficulty = Mathf.Min(4, run.encounterDifficulty + 1); StartCombat(false); } }
        };
        Show("奇遇事件", opts, new List<Command>(), true);
    }
    private void ShowGifts()
    {
        if (run?.gifts == null) return;
        var opts = run.gifts.Select(g => new Option
        {
            title = $"{TravelRogueConfig.QualityName(g.quality)}战利品礼盒",
            text = GiftRewardDescription(g.quality),
            showPreview = false,
            click = () => { if (OpenGift(g)) ShowGifts(); }
        }).ToList();
        Show("战利品礼盒", opts, new List<Command> { new Command("全部开启", OpenAllGifts), new Command("返回", ShowShop) }, true);
    }
    private void ShowHex()
    {
        if (run == null) { OpenRoundPreparation(); return; }
        if (run.hexChoices == null || run.hexChoices.Count == 0)
        {
            run.hexChoices = TravelRogueHexCatalog.RollChoices(run.draftStage > 0 ? run.draftStage : Stage, run.hexes);
            Save(false);
        }
        if (run.hexChoices.Count == 0) { OpenNodePreparation(); return; }
        if (run.hexRefreshedChoices == null) run.hexRefreshedChoices = new List<HexType>();
        var opts = new List<Option>();
        var pool = run.hexChoices.ToList();
        for (int i = 0; i < pool.Count; i++)
        {
            var hx = pool[i];
            opts.Add(HexOption(hx, run.hexChoices, run.hexRefreshedChoices, () => SelectHex(hx), () => RefreshHexOption(hx), true));
        }
        Show("选择海克斯强化", opts, new List<Command>(), true);
        if (pool.Count <= 3 && pool.All(hex => TravelRogueHexCatalog.Find(hex)?.sourceId > 0)
            && menu != null && menu.PushPrefab(Resources.Load<GameObject>("ui/prefabs/TravelInvestMenu")) is TravelInvestMenu invest)
            invest.BindRogueChoices(opts);
    }
    private bool ShowInvestmentChoice()
    {
        if (!InvestmentChoicePending) return false;
        var ch = InvestmentState.choices[0];
        RollInvestmentChoices(ch);
        ShowHex();
        return true;
    }
    private bool ShowItemChoice()
    {
        if (!ItemChoicePending) return false;
        var ch = run.itemChoice;
        var opts = new List<Option>();
        for (int i = 0; i < ch.equipment.Count; i++)
        {
            int idx = i;
            var eq = ch.equipment[i];
            opts.Add(new Option
            {
                title = ItemName(eq),
                text = ItemDescription(eq),
                showPreview = false,
                click = () => TakeItemChoice(ch, idx)
            });
        }
        Show($"选择{ItemName(ch.item)}", opts, new List<Command>(), true);
        return true;
    }
    private void ShowLeaderPreview()
    {
        var opts = (run?.damageReport ?? new List<TravelRogueDamageRecord>())
            .OrderByDescending(r => r.damage)
            .Select(r => new Option { title = Lawnf.GetName((int)r.plant), text = $"累计输出: {r.damage}", plant = r.plant })
            .ToList();
        Show("累计伤害统计", opts, ManagementCommands(), true);
    }
    private void ShowOwnedHexes()
    {
        var opts = (run?.hexes ?? new List<HexType>()).Select(id =>
        {
            var def = TravelRogueHexCatalog.Find(id);
            var tier = def?.tier == TravelRogueHexTier.Prismatic ? "棱彩" : def?.tier == TravelRogueHexTier.Gold ? "黄金" : "白银";
            string futures = run.futuresHexes?.Contains(id) == true ? "\n期货奖励，不提高僵尸生命。" : string.Empty;
            return new Option { title = $"[{tier}] {def?.name ?? id.ToString()}", text = (def?.description ?? string.Empty) + futures, showPreview = false };
        }).ToList();
        Show("已拥有海克斯", opts, ManagementCommands(), true);
    }
    private bool ShowPlantBuffChoice(TravelRogueItemChoiceData choice)
    {
        if (choice == null || run == null) return false;
        var target = PlantBuffChoiceCard(choice);
        var titles = new[] { "", "攻击专精", "生命专精", "攻速专精" };
        string unit = target != null ? Lawnf.GetName((int)target.plant) : "全队";
        var opts = AvailablePlantBuffs(target?.plant ?? default)
            .Select(buff => new Option { title = titles[(int)buff],
                text = $"{unit}获得{titles[(int)buff]}", showPreview = false,
                click = () => TakePlantBuffChoice(choice, buff) }).ToList();
        Show("选择词条增益", opts, new List<Command>(), true);
        return true;
    }
    private bool ShowPrismaticEquipmentChoice()
    {
        if (!PrismaticEquipmentChoicePending) return false;
        var choices = new[] { TravelRogueEquipmentId.RapidDamage, TravelRogueEquipmentId.WarGodShield, TravelRogueEquipmentId.SolarBattery };
        var opts = choices.Select(eq => new Option
        {
            title = ItemName(eq),
            text = ItemDescription(eq),
            showPreview = false,
            click = () => { PrismaticState.endorsement = eq; GrantEquipment(eq, false, true); ReturnToPhase(); }
        }).ToList();
        Show("选择独家代言装备", opts, new List<Command>(), true);
        return true;
    }
    private void ShowShop()
    {
        if (run == null) return;
        var opts = new List<Option>();
        if (run.offers != null)
        {
            for (int i = 0; i < run.offers.Count; i++)
            {
                int idx = i;
                var offer = run.offers[i];
                if (offer != null && !offer.sold) ApplyShopQualityFloor(offer);
                string price = InvestmentState?.freePurchases > 0 ? "免费购买" : $"购买 {Discount(offer?.price ?? 0)}";
                var presentingRun = run;
                var opt = CardOption(offer, () =>
                {
                    if (Instance != this || run != presentingRun || run.offers == null
                        || idx >= run.offers.Count || run.offers[idx] != offer) return;
                    BuyOffer(idx);
                }, price);
                if (offer != null && offer.sold) { opt.sold = true; opt.enabled = false; }
                opts.Add(opt);
            }
        }
        var cmds = new List<Command>
        {
            new Command(RefreshButtonText(), () => BeginShopRefresh(), InvestmentRefreshAllowed),
            new Command(run.HasHex(HexType.恶魔契约) ? $"升级商店 ({ShopUpgradeHealthCost()} 生命)" : $"升级商店 ({ShopUpgradeCost()})", () => UpgradeShop(), run.shopLevel < 9),
            new Command(run.shopLocked ? "解锁商店" : "锁定商店", ToggleShopLock),
            new Command("队伍与装备", OpenManagement),
            new Command("商店概率", ShowShopOdds),
            new Command($"一键同步 ({SyncCharge(plantSyncSunCost)} 阳光)", SynchronizeAllPlants,
                plantSyncTargets.Count != 0 && board != null && board.theSun >= SyncCharge(plantSyncSunCost)),
            new Command("放弃本局", ShowAbandonConfirmation),
            new Command("进入下一关", () => TryExitShop(() => StartCombat(false)))
        };
        if (run.nodeIndex == 0) cmds.Insert(cmds.Count - 1, new Command("选择难度", ShowDifficulty));
        if (run.gifts?.Count > 0) cmds.Insert(cmds.Count - 1, new Command($"开启礼盒 ({run.gifts.Count})", ShowGifts));
        if (plantSyncTargets.Count > 0 && plantSyncButton != null)
        {
            cmds.Insert(cmds.Count - 1, new Command("手动同步", BeginManualPlantSync));
        }
        Show("融合商店", opts, cmds, true);
        showingShop = true;
    }
    private void ShowShopOdds()
    {
        if (menu == null || !UIModalInput.CanReceive(menu)) return;
        if (shopOddsPopup == null) shopOddsPopup = TravelRogueShopOddsPopup.Create(menu.transform.parent);
        shopOddsPopup?.Show(this, menu);
    }
    public void ShowSpawnRound(int index)
    {
        var plan = GetSpawnPlan(index);
        var opts = new List<Option>();
        if (plan?.waves != null)
        {
            for (int i = 0; i < plan.waves.Count; i++)
                opts.Add(new Option { title = $"第 {i + 1} 波", text = $"预计 {plan.waves[i]?.zombies?.Count ?? 0} 只僵尸", showPreview = false });
        }
        Show($"节点 {NodeNumber(index)} 出怪详情", opts, ManagementCommands(), true);
    }
    public void ShowStageSpawns()
    {
        if (run == null) return;
        ShowSpawnRound(UpcomingCombatNode());
    }
    private void ShowSupply()
    {
        if (run == null) return;
        if (run.choices == null || run.choices.Count == 0)
        {
            run.choices = new List<TravelRogueCardData>();
            int count = InvestmentSupplyCount();
            for (int i = 0; i < count; i++)
            {
                var card = RollCardWithQuality(0);
                if (card == null) continue;
                card.equipment.Add(RandomEquipmentOfGrade(Stage < 3));
                card.EnsureEquipmentSources();
                run.choices.Add(card);
            }
            Save(false);
        }
        var opts = run.choices.Select(c => CardOption(c, () =>
        {
            if (run.phase != TravelRoguePhase.Supply || !run.choices.Contains(c)) return;
            if (run.HasHex(HexType.全都要) || InvestmentState.supplyAllRemaining > 0)
            {
                foreach (var offer in run.choices) run.ForceReceiveCard(offer);
                if (InvestmentState.supplyAllRemaining > 0) InvestmentState.supplyAllRemaining--;
            }
            else run.ForceReceiveCard(c);
            run.choices.Clear();
            RebuildCards(false);
            EnterNextNode();
        }, "免费领取")).ToList();
        Show("选择补给", opts, new List<Command> { new Command("全部跳过 (+300积分)", () => { if (board != null) board.thePoints += 300f; run.choices.Clear(); EnterNextNode(); }) }, true);
    }
    private bool SpawnPlanValid(TravelRogueSpawnPlanData plan) => plan != null && plan.waves != null && plan.waves.Count > 0;
    public static List<ZombieType> SpawnPool()
    {
        var cfg = TravelRogueConfig.Instance;
        int idx = run != null ? run.nodeIndex : 0;
        int waves = cfg != null && run != null ? cfg.Waves(NodeAt(idx), run.difficulty) : 5;
        var set = new HashSet<ZombieType>();
        for (int w = 0; w < Mathf.Max(1, waves); w++)
            set.UnionWith(SpawnWavePool(w));
        return set.ToList();
    }
    private static int SpawnProgress(int wave)
    {
        if (run != null && TravelRogueConfig.Instance != null)
            return TravelRogueConfig.Instance.SpawnProgress(run.nodeIndex, wave, run.stageCount, run.difficulty);
        return Mathf.Max(1, wave);
    }
    private static string SpawnRouteName(RandomZombieType route)
    {
        switch (route)
        {
            case RandomZombieType.Machine: return "机械系";
            case RandomZombieType.Animal: return "动物系";
            case RandomZombieType.Pea: return "射手系";
            case RandomZombieType.Snow: return "冰雪系";
            case RandomZombieType.Air: return "飞行系";
            default: return "常规混合";
        }
    }
    public static bool SpawnTypeUnlocked(ZombieType type, int stage) => (int)type >= 0 && (stage >= 1 || (int)type <= 10);
    private static List<ZombieType> SpawnWavePool(int wave)
    {
        var cfg = TravelRogueConfig.Instance;
        int idx = run != null ? run.nodeIndex : 0;
        int stage = cfg != null ? cfg.StageAt(idx) : 1;
        var route = run != null ? run.spawnRoute : RandomZombieType.Default;
        if (cfg != null && !cfg.SpawnRouteUnlocked(route, stage))
            route = RandomZombieType.Default;
        var pool = GameLevel.RogueShooting.ShootingManager.GetZombiePool(SpawnProgress(wave), route, 5) ?? new List<ZombieType>();
        pool.RemoveAll(t => !SpawnTypeUnlocked(t, stage));
        if (pool.Count == 0)
            pool.Add(ZombieType.NormalZombie);
        return pool.Distinct().ToList();
    }
    public bool SpendPoints(int cost)
    {
        if (cost < 0 || board == null) return false;
        if (board.thePoints + 0.01f < cost) return false;
        board.thePoints = Mathf.Max(0f, board.thePoints - cost);
        if (HexState != null) { HexState.spentSinceShop = true; HexState.spentInNode = true; }
        if (InvestmentState != null) InvestmentState.spentInNode = true;
        OnInvestmentSpent(cost);
        UpdateLevelText();
        return true;
    }
    private void StartCombat(bool resume = false)
    {
        if (run == null) return;
        CloseMenu();
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
        Time.timeScale = GameSpeedMgr.Normalize(GameAPP.gameSpeed);
        run.phase = TravelRoguePhase.Combat;
        combatReady = true;
        roundIncomeSettled = false;
        bossSpawned = false;
        scaledZombies.Clear();
        if (!resume)
        {
            run.equipmentBattle = new TravelRogueEquipmentBattleState { node = run.nodeIndex };
            if (board != null)
            {
                board.theWave = 0;
                board.theMaxWave = Config != null ? Config.Waves(CurrentNode, run.difficulty) : 5;
                board.newZombieWaveCountDown = Config != null ? Config.FirstWaveDelay(run.nodeIndex) : 15f;
                board.droppedAwardOrOver = false;
            }
            ApplySpawnPlan(true);
            ResetMowers();
        }
        CheckPlantSynchronizationAtCombatStart();
        RebuildCards(false);
        OnInvestmentBattleStarted();
        OnPrismaticInvestmentBattleStarted();
        TravelRogueEquipmentRuntime.Instance?.RefreshGlobalStats();
        Save(true);
    }
    private void StartOpeningShop()
    {
        if (run == null) return;
        if (run.cards == null) run.cards = new List<TravelRogueCardData>();
        if (run.cards.Count == 0)
        {
            var starters = new[] { PlantType.Peashooter, PlantType.SunFlower, PlantType.WallNut };
            for (int i = 0; i < starters.Length; i++)
            {
                var c = new TravelRogueCardData { id = ++run.nextId, plant = starters[i], quality = 1, price = 100 };
                run.ReceiveCard(c);
            }
        }
        run.openingShop = false;
        RebuildCards(false);
        OpenShop();
    }
    public static string StatLine(TravelRogueEquipmentData item, float scale = 1f)
    {
        if (item == null) return string.Empty;
        return $"{item.name} (x{scale:0.#}): {item.Description}";
    }
    private void SynchronizeAllPlants()
    {
        if (!PlantSynchronizationAllowed || board == null) return;
        RebuildPlantSyncPlan();
        if (board.theSun < SyncCharge(plantSyncSunCost))
        {
            Notice("阳光不足");
            return;
        }
        int total = 0;
        bool any = false;
        for (int i = 0; i < plantSyncTargets.Count; i++)
        {
            var t = plantSyncTargets[i];
            if (t?.component != null && t.plant != null && t.cards != null && t.cards.Count > 0)
            {
                var card = t.cards[0];
                var type = (PlantType)t.plant.thePlantType;
                int units = t.component.data.SynchronizationUnits(type, card.snapshot);
                if (units > 0 && t.component.Synchronize(type, card.snapshot))
                {
                    total += PlantSyncSunCost(card.sunCost, units);
                    any = true;
                }
            }
        }
        if (any)
        {
            board.UseSun(total);
            Save(false);
            GameAPP.PlaySound(20);
        }
        RebuildPlantSyncPlan();
        RefreshPlantSynchronizationButton();
        if (menu != null && run?.phase == TravelRoguePhase.Shop) ShowShop();
    }
    private void SynchronizePlants() => SynchronizeAllPlants();
    private string TakeGift(TravelRogueGiftData gift, List<CardGainEffect> effects)
    {
        if (run == null || gift == null) return string.Empty;
        switch (gift.kind)
        {
            case TravelRogueGiftRewardKind.Points:
                if (board != null) board.thePoints += Mathf.Max(0, gift.amount);
                return $"开启礼盒获得 {gift.amount} 积分";
            case TravelRogueGiftRewardKind.Equipment:
                GrantEquipment(gift.equipment, false, false);
                return $"开启礼盒获得装备 {ItemName(gift.equipment)}";
            case TravelRogueGiftRewardKind.Item:
                if (run.items == null) run.items = new List<TravelRogueEquipmentId>();
                run.items.Add(gift.item);
                return $"开启礼盒获得道具 {ItemName(gift.item)}";
            case TravelRogueGiftRewardKind.FreeRefreshes:
                run.freeRefreshes += Mathf.Max(1, gift.amount);
                return $"开启礼盒获得 {Mathf.Max(1, gift.amount)} 次免费刷新";
            case TravelRogueGiftRewardKind.Cards:
                if (gift.cards == null || gift.cards.Count < Mathf.Max(1, gift.amount))
                {
                    // Old saves retained the box tier, reward kind and quantity.
                    var table = Config.giftRewards?.ElementAtOrDefault(Mathf.Max(0, gift.quality - 1));
                    var entry = table?.rewards?.FirstOrDefault(r => r != null && r.kind == gift.kind
                        && gift.amount >= r.amount && gift.amount <= Mathf.Max(r.amount, r.maxAmount));
                    PrepareGiftReward(gift, entry?.quality ?? gift.quality);
                }
                foreach (var card in gift.cards) run.ForceReceiveCard(card);
                return $"开启礼盒获得 {gift.cards.Count} 张卡牌";
            default:
                return string.Empty;
        }
    }
    private void TakeItemChoice(TravelRogueItemChoiceData choice, int index)
    {
        if (Instance != this || choice?.equipment == null || run?.itemChoice != choice
            || !HasItem(choice.item, choice.itemIndex) || index < 0 || index >= choice.equipment.Count) return;
        bool ult = choice.item == TravelRogueEquipmentId.UltimateEquipmentBox;
        run.items.RemoveAt(choice.itemIndex);
        run.itemChoice = null;
        GrantEquipment(choice.equipment[index], false, ult);
        Save(false);
        ReturnToPhase();
        GameAPP.PlaySound(10);
    }
    private void TakePlantBuffChoice(TravelRogueItemChoiceData choice, object buff)
    {
        if (Instance != this || choice == null || run?.itemChoice != choice
            || !HasItem(TravelRogueEquipmentId.LuckyBuffToken, choice.itemIndex)
            || !(buff is int stat) || stat < 1 || stat > 3) return;
        var target = PlantBuffChoiceCard(choice);
        if (choice.targetCardId > 0 && target == null) return;
        if (TravelMgr.Instance != null)
        {
            TravelMgr.Instance.data ??= new TravelData();
            var data = TravelMgr.Instance.data;
            var plants = target != null ? new[] { target.plant }
                : run.ActiveCards.Select(card => card.plant).Distinct().ToArray();
            foreach (var type in plants)
            {
                if (stat == 1) data.AddDamage(type, .1f);
                else if (stat == 2) data.AddHealth(type, .1f);
                else data.AddSpeed(type, .1f);
            }
        }
        run.items.RemoveAt(choice.itemIndex);
        run.itemChoice = null;
        Save(false);
        ReturnToPhase();
        GameAPP.PlaySound(66);
    }
    private void ToggleShopLock()
    {
        if (run == null) return;
        run.shopLocked = !run.shopLocked;
        ShowShop();
        Save(false);
    }
    private bool TryConvertInvestmentEquipment(TravelRogueEquipmentId id, bool randomReward)
    {
        var data = TravelRogueConfig.Instance?.Equipment(id);
        if (data == null || !randomReward || run == null)
            return false;
        if (data.basic && run.HasHex(HexType.自由市场))
        {
            GrantInvestmentItem(TravelRogueEquipmentId.BasicEquipmentBox, 1);
            return true;
        }
        if (!data.basic && run.HasHex(HexType.好运来))
        {
            GrantInvestmentItem(TravelRogueEquipmentId.LuckyEquipmentToken, 1);
            return true;
        }
        return false;
    }
    private bool TryExitShop(Action next)
    {
        if (run != null && run.HasOverflowCards)
        {
            Notice("请先处理溢出卡位后再出发");
            return false;
        }
        next?.Invoke();
        return true;
    }
    private bool TryHexRescue()
    {
        if (run == null || HexState == null || HexState.rescueUsed || !run.HasHex(HexType.超级小推车保护))
            return false;
        HexState.rescueUsed = true;
        run.health = 40;
        run.maxHealth = Mathf.Max(run.maxHealth, run.health);
        board.thePoints += 6000f;
        Save(false);
        return true;
    }
    internal int PrismaticFusionSlot(TravelRogueCardData card, int inventoryIndex)
    {
        if (run?.HasHex(HexType.融合召唤) != true || card?.equipment == null || run.inventory == null
            || inventoryIndex < 0 || inventoryIndex >= run.inventory.Count) return -1;
        var id = run.inventory[inventoryIndex];
        if (Config.Equipment(id)?.basic != false || IsUltimateEquipment(id, run.InventorySourceAt(inventoryIndex))) return -1;
        card.EnsureEquipmentSources();
        for (int i = 0; i < card.equipment.Count; i++)
            if (card.equipment[i] == id && !IsUltimateEquipment(id, card.equipmentSources[i])) return i;
        return -1;
    }
    private bool TryPrismaticEquipmentFusion(TravelRogueCardData card, int inventoryIndex)
    {
        int matchSlot = PrismaticFusionSlot(card, inventoryIndex);
        if (matchSlot < 0) return false;
        var eqId = run.inventory[inventoryIndex];
        run.RemoveInventoryAt(inventoryIndex);
        string targetSource = card.equipmentSources[matchSlot];
        GrantEquipmentPrivilege(targetSource);
        bool converted = ConvertInvestmentCraftedEquipment(card, matchSlot);
        if (converted)
            PrismaticState?.privilegedSources?.Remove(targetSource);

        CollectItemGainEffects(preparation);
        RebuildCards(false);
        RefreshCardStats();
        Save(false);
        RefreshShopArea();

        string msg = converted
            ? "融合召唤：好运来将究极成品转为究极装备盒"
            : $"融合召唤：获得究极-{ItemName(eqId)}";
        InGameText.Instance?.ShowText(msg, 3f, true);
        return true;
    }
    public bool TrySynchronizePlant(CardUI view, Vector2 screenPosition)
    {
        if (!CanUsePlantSyncCard(view) || board == null) return false;
        var target = PlantSyncTargetAt(view, screenPosition);
        if (target == null || target.Plant == null || target.data == null) return false;
        var card = view.travelRogueCard;
        var snap = card.Snapshot();
        var type = (PlantType)target.Plant.thePlantType;
        int units = target.data.SynchronizationUnits(type, snap);
        int cost = PlantSyncSunCost(Config?.CardSunCost(card) ?? view.theSeedCost, units);
        if (units <= 0 || board.theSun < SyncCharge(cost) || !target.Synchronize(type, snap)) return false;
        board.UseSun(cost);
        Save(false);
        RebuildPlantSyncPlan();
        RefreshPlantSynchronizationButton();
        GameAPP.PlaySound(20);
        return true;
    }
    public bool UnequipCard(TravelRogueCardData card)
    {
        if (card == null || run?.cards?.Contains(card) != true || card.equipment == null || card.equipment.Count == 0) return false;
        card.EnsureEquipmentSources();
        run.AddInventoryRange(card.equipment, card.equipmentSources);
        card.equipment.Clear();
        card.equipmentSources.Clear();
        RebuildCards(false);
        return true;
    }
    private int UpcomingCombatNode()
    {
        if (run == null || Config == null) return 0;
        var route = Config.BuildRoute(run.stageCount);
        for (int i = run.nodeIndex; i < route.Count; i++)
            if (route[i] != TravelRogueNode.Supply) return i;
        return run.nodeIndex;
    }
    private void Update()
    {
        UpdateHexClock(true);
        UpdatePlantSynchronization();
        RefillRewardMowers();
    }
    private void UpdateHexClock(bool persist = true)
    {
        if (HexState == null || HexState.rapidRefreshRemaining <= 0f) return;
        float dt = Time.unscaledDeltaTime;
        HexState.rapidRefreshRemaining = Mathf.Max(0f, HexState.rapidRefreshRemaining - dt);
        hexClockSaveElapsed += dt;
        bool expired = HexState.rapidRefreshRemaining <= 0f;
        if (expired)
        {
            run.freeRefreshes = 0;
            if (showingShop && menu != null && !menu.InputBlocked && run.phase == TravelRoguePhase.Shop) ShowShop();
        }
        if (persist && (expired || hexClockSaveElapsed >= 1f))
        {
            hexClockSaveElapsed = 0f;
            Save(false);
        }
    }
    private void UpdateLevelText()
    {
        if (InGameUI.Instance == null || InGameUI.Instance.levelNameText == null) return;
        string txt = LevelName;
        for (int i = 0; i < InGameUI.Instance.levelNameText.Count; i++)
        {
            if (InGameUI.Instance.levelNameText[i] != null)
                InGameUI.Instance.levelNameText[i].text = txt;
        }
    }
    private void UpdatePlantSynchronization()
    {
        if (PlantSyncPlanChanged()) RebuildPlantSyncPlan();
        var held = ManualPlantSynchronization ? Mouse.Instance?.theCardOnMouse : null;
        if (held != heldPlantSyncCard)
        {
            heldPlantSyncCard = held;
            var data = held != null ? held.travelRogueCard : null;
            HeldPlantSyncSnapshot = data?.Snapshot();
            HeldPlantSyncType = data != null ? data.plant : default;
        }
        RefreshPlantSynchronizationButton();
    }
    public bool UpgradeShop()
    {
        if (run?.phase != TravelRoguePhase.Shop || run.shopLevel >= 9) return false;
        if (run.HasHex(HexType.恶魔契约))
        {
            int cost = ShopUpgradeHealthCost();
            if (run.health <= cost) { Notice("生命不足"); return false; }
            run.health -= cost;
            OnInvestmentHealthLost(cost);
        }
        else if (!SpendPoints(ShopUpgradeCost())) { Notice("积分不足"); return false; }
        if (InvestmentState != null) InvestmentState.upgradeCredit = Mathf.Max(0, InvestmentState.upgradeCredit - ShopUpgradeBaseCost());
        RaiseShopLevel();
        RebuildCards();
        ShowShop();
        Save(false);
        return true;
    }
    private bool UseItemOnCard(TravelRogueEquipmentId id, int index, TravelRogueCardData card)
    {
        if (!HasItem(id, index) || card == null || run.cards?.Contains(card) != true) return false;
        switch (id)
        {
            case TravelRogueEquipmentId.Wrench:
                if (!UnequipCard(card)) return false;
                run.items.RemoveAt(index);
                return true;
            case TravelRogueEquipmentId.Imitater:
            case TravelRogueEquipmentId.UltimateImitater:
                if (id == TravelRogueEquipmentId.Imitater && card.quality >= 6) return false;
                var copy = new TravelRogueCardData
                {
                    id = ++run.nextId,
                    plant = card.plant,
                    quality = card.quality,
                    price = card.price,
                    purchaseCost = card.purchaseCost
                };
                if (!run.CanReceiveCard(copy)) return false;
                run.ReceiveCard(copy);
                run.items.RemoveAt(index);
                RebuildCards(false);
                return true;
            case TravelRogueEquipmentId.Wheat:
                var rerolled = RollCardWithQuality(card.quality, new HashSet<PlantType> { card.plant });
                if (rerolled == null) return false;
                card.plant = rerolled.plant;
                run.items.RemoveAt(index);
                RebuildCards(false);
                return true;
            case TravelRogueEquipmentId.PrivilegeCard:
                card.EnsureEquipmentSources();
                if (card.equipmentSources.Count == 0 || !GrantEquipmentPrivilege(card.equipmentSources[0]))
                    return false;
                run.items.RemoveAt(index);
                RebuildCards(false);
                Save(false);
                return true;
            default:
                if (OpenPlantBuffChoice(index, card)) return true;
                return false;
        }
    }
    private bool ValidItemChoice(TravelRogueItemChoiceData choice) => choice != null && choice.item != TravelRogueEquipmentId.None;
    public bool ZombieEnterHouse(Zombie zombie)
    {
        if (zombie == null || !OwnsBoard(zombie.board) || run == null) return false;
        if (run.phase != TravelRoguePhase.Combat)
        {
            zombie.Die(2);
            return true;
        }
        run.homeEnteredThisRound = true;
        int wave = board != null ? board.theWave : 0;
        int dmg = Config != null
            ? Config.HomeEntryDamage(run.nodeIndex, wave, run.stageCount, run.difficulty)
            : 10;
        dmg += InvestmentHealthDamageBonus();
        run.health = Mathf.Max(0, run.health - Mathf.Max(1, dmg));
        OnInvestmentHealthLost(dmg);
        if (run.health <= 0 && !TryHexRescue())
            FailRun();
        if (zombie != null) zombie.Die(2);
        UpdateLevelText();
        return true;
    }

    public void ApplyCardToSpawnedPlant(Plant plant)
    {
        if (plant == null || !OwnsBoard(plant.board) || run == null) return;
        var card = run.ActiveCards.FirstOrDefault(c => c != null && (int)c.plant == plant.thePlantType)
                   ?? run.cards?.FirstOrDefault(c => c != null && (int)c.plant == plant.thePlantType);
        if (card != null)
            TravelRoguePlant.Apply(plant, card.Snapshot());
    }

    public void OnPlantMixed(Plant result, Plant targetPlant, int seedType, GameObject glovePlant)
    {
        if (result == null || !OwnsBoard(result.board) || run == null) return;
        var mats = new List<TravelRoguePlantData>();
        if (targetPlant != null && targetPlant.TryGetComponent<TravelRoguePlant>(out var ttp) && ttp.data != null)
            mats.Add(ttp.data);
        if (glovePlant != null && glovePlant.TryGetComponent<TravelRoguePlant>(out var gtp) && gtp.data != null)
            mats.Add(gtp.data);
        else
        {
            var card = run.ActiveCards.FirstOrDefault(c => c != null && (int)c.plant == seedType)
                       ?? run.cards?.FirstOrDefault(c => c != null && (int)c.plant == seedType);
            if (card != null) mats.Add(card.Snapshot());
        }
        if (mats.Count > 0)
        {
            var fused = TravelRogueRunData.Fuse(mats, out var ret, out var retSrc);
            if (fused != null)
            {
                fused.RecordType((PlantType)result.thePlantType);
                TravelRoguePlant.Apply(result, fused);
            }
            if (ret != null && ret.Count > 0) run.AddInventoryRange(ret, retSrc);
        }
    }

}

