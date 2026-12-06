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

public class InGameUI : BaseMenu
{
    public static InGameUI Instance;
    [Header("卡槽系统")]
    public List<GameObject> seed = new List<GameObject>();
    public RectTransform movingCardContainer;
    [Header("阳光显示")]
    public TextMeshProUGUI sun;
    public Transform sunPos;
    [Header("工具栏")]
    public RectTransform toolContainer;
    public GameObject ShovelBank;
    public GameObject GloveBank;
    public GameObject HammerBank;
    public GameObject MoneyBank;
    public GameObject WheelBank;
    [Header("底部面板")]
    public GameObject Bottom;
    public GameObject SeedBank;
    public GameObject ConveyorBelt;
    public GameObject ShowCardBank;
    [Header("关卡进度")]
    public GameObject LevProgress;
    public GameObject ZombieNum;
    public GameObject Stars;
    public GameObject bossHealth;
    [Header("关卡名称")]
    public TextMeshProUGUI LevelName1;
    public TextMeshProUGUI LevelName2;
    public TextMeshProUGUI LevelName3;
    [Header("按钮容器")]
    public RectTransform buttonContainer;
    [Header("菜单按钮")]
    public GameObject BackToMenu;
    public GameObject IngameMenu;
    public GameObject StartBattle;
    [Header("功能按钮")]
    public GameObject SlowTrigger;
    public GameObject Difficulty;
    public GameObject changeTowards;
    public GameObject ChangeGlove;
    public GameObject showBuffButton;
    public TheButton button_checkZombieCount;
    [Header("任务按钮")]
    public GameObject lookMission;
    public GameObject submitMission;
    public GameObject missionProgress;
    [Header("控制")]
    public GameObject CameraCtrl;
    public GameObject Inputs;
    [Header("查看功能")]
    public GameObject DrawCardsHead;
    public GameObject lookBuff;
    [Header("游戏信息")]
    public GameObject ShowPlantHealth;
    public GameObject ShowZombieHealth;
    public GameObject grid;
    public GameObject progress2;
    [Header("其他")]
    public GameObject evacuate;
    [Header("布局")]
    public UIButton buttonPrefab;
    public UIButton graveButtonPrefab;
    public RectTransform showCardLayout;
    public RectTransform selectCardGroupLayout;
    public CanvasGroup canvasUp;
    [Header("关卡名称文本")]
    public List<TextMeshProUGUI> levelNameText = new List<TextMeshProUGUI>();
    [Header("卡牌管理")]
    public HashSet<CardUI> cards;
    public int avaliableCardCount;
    [Header("游戏设置")]
    public Towards towards;
    private Board board;
    private CardSlotManager _cardSlotManager;
    private float timer;
    private UIButton nextWaveButton;
    private UIButton autoNextWaveButton;
    internal UIButton BulletDamageButton { get; private set; }
    internal UIButton TrackingButton { get; private set; }
    private TextMeshProUGUI autoNextWaveButtonText;
    private readonly Dictionary<int, string> levelDescriptions = new Dictionary<int, string>();
    private readonly Dictionary<SkinLevel, string> skinLevelDescription = new Dictionary<SkinLevel, string>();

    private readonly Dictionary<CardUI, (Transform parent, int sibling, Vector2 position)> previousSlots =
        new Dictionary<CardUI, (Transform, int, Vector2)>();

    public List<CardUI> Cards => cards != null ? new List<CardUI>(cards) : new List<CardUI>();
                public CardSlotManager CardSlotManager => _cardSlotManager ?? (_cardSlotManager = new CardSlotManager());

    private int FindEmptySlot()
    {
        if (seed == null) return -1;
        int limit = avaliableCardCount > 0 ? Mathf.Min(avaliableCardCount, seed.Count) : seed.Count;
        for (int index = 0; index < limit; index++)
            if (seed[index] != null && seed[index].GetComponentInChildren<CardUI>(true) == null)
                return index;
        return -1;
    }
    protected override void Awake()
    {
        base.Awake();
        Instance = this;
        board = Board.Instance;
        cards = new HashSet<CardUI>(GetComponentsInChildren<CardUI>(true).Where(card => card.isSelected));
    }
    private void ChangeString(List<TextMeshProUGUI> T, string name)
    {
        if (T == null) return;
        foreach (var t in T) if (t != null) t.text = name ?? string.Empty;
    }
    public void ChangeTowards(GameObject head)
    {
        towards = towards == Towards.right ? Towards.left : Towards.right;
    }
    public UIButton CreateLeftButton(string name, Action<UIButton> action)
    {
        Transform parent = buttonContainer != null ? buttonContainer.transform : transform;
        UIButton btn = buttonPrefab != null ? Instantiate(buttonPrefab, parent, false) : new GameObject(name, typeof(RectTransform), typeof(Image), typeof(UIButton)).GetComponent<UIButton>();
        if (btn != null)
        {
            btn.name = name ?? "LeftButton";
            btn.clickEvent ??= new UnityEvent();
            btn.clickEvent.RemoveAllListeners();
            foreach (var col in btn.GetComponentsInChildren<Collider2D>(true))
                col.enabled = false;
            var tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
            {
                tmp.text = name ?? string.Empty;
                tmp.enableWordWrapping = false;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 12f;
                tmp.fontSizeMax = 20f;
                tmp.raycastTarget = false;
            }
            InGameHudControls.UseRootGraphic(btn.gameObject);
            UISafeAreaAdapter.EnsureTouchTarget(btn.HitGraphic);
            if (action != null)
                btn.clickEvent.AddListener(() => action(btn));
        }
        return btn;
    }
    public void Evacuate()
    {
        if (GameAPP.theGameStatus == 0) BackToMainMenu();
    }
    public UIButton GetButtonSelectGroup(string buttonName, string textName)
    {
        if (selectCardGroupLayout == null) return null;
        var btn = CreateLeftButton(textName, null);
        if (btn != null)
        {
            btn.name = buttonName ?? textName;
            btn.transform.SetParent(selectCardGroupLayout, false);
            btn.transform.localScale = Vector3.one;
            if (btn.transform is RectTransform rt)
            {
                rt.anchoredPosition3D = Vector3.zero;
                rt.sizeDelta = new Vector2(111f, 26f);
            }
        }
        return btn;
    }
    public UIButton GetButtonToShowPlant(string buttonName, string textName)
    {
        if (showCardLayout == null) return null;
        var btn = CreateLeftButton(textName, null);
        if (btn != null)
        {
            btn.name = buttonName ?? textName;
            btn.transform.SetParent(showCardLayout, false);
            btn.transform.localScale = Vector3.one;
            if (btn.transform is RectTransform rt)
            {
                rt.anchoredPosition3D = Vector3.zero;
                rt.sizeDelta = new Vector2(111f, 26f);
            }
        }
        return btn;
    }
    protected override void GetCol()
    {
        base.GetCol();
    }
    private string GetSurvivalLevelName()
    {
        if (GameLevel.LevelManager.TryGetLevelData(out var ld) && ld != null && !string.IsNullOrEmpty(ld.Name))
            return ld.Name;
        return board != null ? $"生存第{board.theCurrentSurvivalRound}轮" : "生存模式";
    }
    public void LookProgress()
    {
        if (!UIModalInput.CanReceive(this)) return;
        var mission = GetCurrentMission();
        if (mission != null)
            mission.LookProgress();
        else if (progress2 != null)
            progress2.SetActive(!progress2.activeSelf);
    }
    public void LookTalent()
    {
        PushMenuUp("TalentMenu");
    }
    public void LowerUI()
    {
        UpperUI();
    }
    public void Mission()
    {
        if (UIModalInput.CanReceive(this))
            GetCurrentMission()?.Show(10f);
    }

    private AdvantureMission GetCurrentMission()
    {
        if (board == null || board != Board.Instance || board.theInGameUI != gameObject)
            return null;
        return board.GetComponent<AdvantureManager>()?.mission;
    }
    public void MoveCardToTarget(CardUI card, bool quick = false)
    {
        AddCardToBank(card, quick);
    }
    private void OnAutoNextWaveButtonClick(UIButton button)
    {
        if (board != null && board.IsMaLiangBoard && board.theWave <= board.theMaxWave * .5f)
            board.AutoMaLiangWave = !board.AutoMaLiangWave;
        UpdateNextWaveButtons();
    }
    public void OnCameraScaleButtonClick()
    {
        var view = Camera.main;
        if (GameAPP.theGameStatus != 0 || board != Board.Instance
            || !BoardViewportController.UsesStandardBattleFrame(board) || view == null) return;
        float defaultSize = IOSDisplayAdapter.EffectiveBattleOrthoSize;
        view.orthographicSize = Mathf.Approximately(view.orthographicSize, defaultSize)
            ? 6f : defaultSize;
    }
    public void OnChangeGloveButtonClick()
    {
        if (GameAPP.theGameStatus != 0 || board == null || board.isIZ || board.boardTag.isBejeweled || board.boardTag.isGarden
            || board.theInGameUI != gameObject || GloveBank == null || !GloveBank.activeInHierarchy) return;
        var mgr = GloveBank.GetComponentInChildren<GloveMgr>(true);
        var held = Mouse.Instance?.theItemOnMouse;
        if (mgr == null && held != null && held.TryGetComponent<GloveMgr>(out var heldGlove)
            && heldGlove.defaultParent == GloveBank)
            mgr = heldGlove;
        if (mgr == null) return;
        mgr.isZombie = !mgr.isZombie;
        mgr.SwitchStatus();
        GameAPP.PlaySound(27);
    }

    internal void SetBulletDamageButtonVisible(bool visible)
    {
        if (visible && BulletDamageButton == null)
            BulletDamageButton = CreateLeftButton("子弹伤害", _ => board?.ToggleBulletDamage());
        if (BulletDamageButton != null) BulletDamageButton.gameObject.SetActive(visible);
    }

    internal UIButton CreateTrackingButton()
    {
        TrackingButton = CreateLeftButton("追踪僵尸", null);
        GetComponent<InGameUIMgr>()?.RefreshLayoutImmediate();
        return TrackingButton;
    }

    internal void CloseOpenBag()
    {
        if (ShowCardBank != null && ShowCardBank.TryGetComponent<InGame_openBag>(out var bag))
            bag.CloseCards(true);
    }
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
    public override void OnExit()
    {
        base.OnExit();
        if (Instance == this) Instance = null;
    }
    public void OnLookZombieButtonClicked()
    {
        if (GameAPP.theGameStatus != 3) return;
        PushMenuUp("AlmanacZombieMenu");
    }
    public void OnMainMenuButtonClick()
    {
        PauseGame();
    }
    public void OnMouseFlipButtonClick()
    {
        ChangeTowards(changeTowards);
    }
    private void OnNextWaveButtonClick(UIButton button)
    {
        if (board != null && GameAPP.theGameStatus == 0 && (!board.IsMaLiangBoard || board.CanStartMaLiangWave))
            board.newZombieWaveCountDown = 0.01f;
    }
    public void OnShowPlantHealthButtonClick()
    {
        if (board != null && Board.Instance == board && Lawnf.TravelDebuff(TravelDebuff.信息封锁I)) return;
        if (ShowPlantHealth != null) ShowPlantHealth.SetActive(!ShowPlantHealth.activeSelf);
        if (board != null) board.showPlantHealth = (ShowPlantHealth != null && ShowPlantHealth.activeSelf) ? 1 : 0;
    }
    public void OnShowZombieHealthButtonClick()
    {
        if (board != null && Board.Instance == board && Lawnf.TravelDebuff(TravelDebuff.信息封锁II)) return;
        if (ShowZombieHealth != null) ShowZombieHealth.SetActive(!ShowZombieHealth.activeSelf);
    }
    public void OnStartBattleButtonClick()
    {
        if (GameAPP.theGameStatus != 3 || InitBoard.Instance == null) return;
        if (TryGetComponent<InGameUIMgr>(out var hud))
            hud.RememberSelectedDeck();
        else
            GameAPP.lastCards.Clear();
        InitBoard.Instance.RemoveUI();
    }
    public void PauseGame()
    {
        if (TryGetComponent<InGameUIMgr>(out var hud)) hud.PauseGame();
    }
    public bool RemoveCardFromBank(CardUI card, bool quick = false)
    {
        if (TryGetComponent<InGameUIMgr>(out var hud))
        {
            if (card == null || !Interactable || Array.IndexOf(hud.cardOnBank, card.gameObject) < 0) return false;
            hud.RemoveCardFromBank(card.gameObject);
            return true;
        }
        if (card == null || cards == null || !cards.Contains(card) || !Interactable
            || !previousSlots.TryGetValue(card, out var former)) return false;
        card.isSelected = false;
        card.transform.SetParent(former.parent, false);
        card.transform.SetSiblingIndex(former.sibling);
        if (card.transform is RectTransform rect) rect.anchoredPosition = former.position;
        previousSlots.Remove(card);
        cards.Remove(card);
        SeedLibrary.SyncSlotVisuals(former.parent);
        SeedLibrary.Instance?.RefreshCount();
        return true;
    }
    public void SetLevelName(string name)
    {
        ChangeString(levelNameText, name);
        if (LevelName1 != null) LevelName1.text = name ?? string.Empty;
        if (LevelName2 != null) LevelName2.text = name ?? string.Empty;
        if (LevelName3 != null) LevelName3.text = name ?? string.Empty;
    }
    public void SetUniqueText(List<TextMeshProUGUI> T)
    {
        SetLevelName(GetSurvivalLevelName());
    }
    private void Start()
    {
        if (board == null) board = Board.Instance;
    }
    public void SubmitMission()
    {
        if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame && UIModalInput.CanReceive(this))
            GetCurrentMission()?.Submit();
    }
    public bool UnlockCard(PlantType theSeedType)
    {
        var match = SeedLibrary.Instance != null ? SeedLibrary.Instance.GetComponentsInChildren<CardUI>(true).FirstOrDefault(c => c != null && c.theSeedType == (int)theSeedType) : null;
        return AddCardToBank(match);
    }
                    private void Update()
    {
        if (!isActiveAndEnabled) return;
        UpdateSunDisplay();
        UpdateNextWaveButtons();
        UpdateTowerDefenseTimer();
    }
    private void UpdateSunDisplay()
    {
        if (board == null) board = Board.Instance;
        UpdateSunLabel(sun, board);
    }

    internal static void UpdateSunLabel(TextMeshProUGUI label, Board currentBoard)
    {
        if (label == null || currentBoard == null) return;

        int charge = 0;
        var plantHeads = currentBoard.boardEntity?.plantHead;
        if (plantHeads != null)
        {
            foreach (var plant in plantHeads)
            {
                if (plant != null && plant.thePlantType == (int)PlantType.GoldSunflower && plant is GoldSunflower sunflower)
                    charge += sunflower.StoredSolarCharge;
            }
        }

        label.text = charge > 0 ? $"{currentBoard.theSun}+{charge * 50}" : currentBoard.theSun.ToString();
    }
    private void UpdateTowerDefenseTimer()
    {
        if (GameAPP.theGameStatus != 0) return;
        timer += Time.deltaTime;
    }
                    public void UpdateZombieCount()
    {
        if (board == null) board = Board.Instance;
        int alive = 0;
        if (board != null && board.zombieArray != null)
            alive = board.zombieArray.Count(go => go != null && go.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && !z.isMindControlled);
        InGameText.Instance?.ShowText($"场上剩余僵尸：{alive}", 2f, -400f);
        GameAPP.PlaySound(26);
    }
    public void UpperUI()
    {
        if (canvasUp != null) canvasUp.alpha = 1f;
    }

    public bool AddCardToBank(CardUI card, bool quick = false)
    {
        if (card == null || card is SpecialCard || card.isSelected || !Interactable) return false;
        if (TryGetComponent<InGameUIMgr>(out var hud))
        {
            hud.AddCardToBank(card.gameObject);
            return card.isSelected;
        }
        int index = FindEmptySlot();
        if (index < 0) return false;
        if (cards == null) cards = new HashSet<CardUI>();
        Transform originSlot = card.transform.parent;
        var rect = card.transform as RectTransform;
        previousSlots[card] = (originSlot, card.transform.GetSiblingIndex(),
            rect != null ? rect.anchoredPosition : Vector2.zero);
        card.gameObject.SetActive(true);
        card.transform.SetParent(seed[index].transform, false);
        if (rect != null) rect.anchoredPosition = Vector2.zero;
        card.theNumberInCardSort = index;
        card.isSelected = true;
        cards.Add(card);
        SeedLibrary.SyncSlotVisuals(originSlot);
        SeedLibrary.Instance?.RefreshCount();
        return true;
    }

            private void UpdateNextWaveButtons()
    {
        if (nextWaveButton != null)
            nextWaveButton.gameObject.SetActive(GameAPP.theGameStatus == 0 && board != null && board.theWave < board.theMaxWave
                && (!board.IsMaLiangBoard || board.CanStartMaLiangWave));
    }
}

