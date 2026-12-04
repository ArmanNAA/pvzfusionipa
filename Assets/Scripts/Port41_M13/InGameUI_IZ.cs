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

public class InGameUI_IZ : BaseMenu
{
    public static InGameUI_IZ Instance;
    public CardUI[] cardOnBank;
    public GameObject[] seed;
    public List<ZombieType> customCards = new List<ZombieType>();
    public List<IZECard> zombieCards = new List<IZECard>();
    private CardSlotManager _cardSlotManager;
    private readonly Dictionary<CardUI, (Transform Parent, int Sibling, Vector2 Position, int Sort, bool Active)> cardOrigins
        = new Dictionary<CardUI, (Transform, int, Vector2, int, bool)>();
    private Board board;
    private GameObject seedBank;
    private GameObject pauseButton;
    private bool buttonsBound;
    private Vector2 hudSize;
    public TextMeshProUGUI sun;
    public GameObject shovel;
    public GameObject glove;
    public GameObject wheel;
    public Transform sunPos;
    public UIButton zombieCardButton;

    public List<CardUI> Cards => CardSlotManager.cards.Where(card => card != null && card.gameObject.activeSelf).ToList();
    public CardSlotManager CardSlotManager => _cardSlotManager ??= new CardSlotManager();
    private bool OwnsBoard => board != null && board == Board.Instance && board.theInGameUI == gameObject;

    public InGameUI_IZ()
    {
    }
    public bool AddCardToBank(CardUI card, bool quick = false)
    {
        if (!OwnsBoard || card == null || card.isSelected || seed == null || seed.Length == 0)
            return false;

        int index = Array.FindIndex(seed, IsFreeSlot);
        if (index < 0) return false;
        if (cardOnBank == null || cardOnBank.Length != seed.Length)
            Array.Resize(ref cardOnBank, seed.Length);

        var rect = card.transform as RectTransform;
        cardOrigins[card] = (card.transform.parent, card.transform.GetSiblingIndex(),
            rect != null ? rect.anchoredPosition : Vector2.zero, card.theNumberInCardSort, card.gameObject.activeSelf);
        card.transform.SetParent(seed[index].transform, false);
        if (rect != null) rect.anchoredPosition = Vector2.zero;
        card.isSelected = true;
        card.gameObject.SetActive(true);
        card.theNumberInCardSort = index;
        cardOnBank[index] = card;
        CardSlotManager.cards.Add(card);
        return true;
    }

    private static bool IsFreeSlot(GameObject slot)
    {
        return slot != null && slot.GetComponentInChildren<IZECard>(true) == null
            && slot.GetComponentsInChildren<CardUI>(true).All(card => !card.gameObject.activeSelf);
    }
    protected override void Awake()
    {
        Instance = this;
        // The local HUD must not claim a modal while zombie placement is active.
        UISafeAreaAdapter.Attach(gameObject);
    }

    internal void BindBoard()
    {
        board = Board.Instance;
        if (!OwnsBoard) return;
        CardSlotManager.SetMaxCardCount(seed?.Length ?? 0);
        CardSlotManager.SynchronizeCards(cardOnBank);
        if (transform.Find("IZBottomMenu") == null)
        {
            var bottom = CreateBottomMenu();
            if (bottom != null) bottom.SetActive(GameAPP.theBoardLevel == 1);
        }
        seedBank = transform.Find("SeedBank")?.gameObject;
        InGameHudControls.DisableSlotGraphics(seed);
        InGameHudControls.BindTools(shovel, glove);
        foreach (var tool in new[] { shovel, glove })
        {
            if (tool == null) continue;
            foreach (var label in tool.GetComponentsInChildren<TMPro.TMP_Text>(true))
                if (label != null && (EnglishRuntimeTranslator.SourceText(label) ?? "").Contains("快捷键")) label.gameObject.SetActive(false);
        }
        if (wheel != null) wheel.SetActive(false);
        if (!buttonsBound && zombieCardButton != null)
        {
            buttonsBound = true;
            pauseButton = Instantiate(zombieCardButton.gameObject, transform, false);
            pauseButton.name = "Pause";
            var label = pauseButton.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = "暂停";
            InGameHudControls.BindButton(pauseButton, PauseGame);
            InGameHudControls.BindButton(zombieCardButton.gameObject, ShowZombieCard);
            StyleStoneLabel(pauseButton);
            StyleStoneLabel(zombieCardButton.gameObject);
        }

        var catalog = Resources.Load<GameObject>("ui/ingamemenu/ize/InGameUIIZE");
        var template = Resources.Load<GameObject>("items/ZombieCard");
        if (catalog != null && template != null && seed != null)
        {
            var authored = catalog.GetComponentsInChildren<IZECard>(true)
                .GroupBy(card => card.theZombieType).ToDictionary(group => group.Key, group => group.First());
            var ids = authored.Keys.Where(id => GameAPP.theBoardLevel > 12 || id < 14 || id > 20);
            if (GameAPP.theBoardLevel > 18
                && GameLevel.LevelManager.TryGetLevelData(out var level) && level.PreselectCards_zombie?.Count > 0)
                ids = level.PreselectCards_zombie.Select(id => (int)id).Distinct();
            var mountedTypes = new HashSet<int>(seed.Where(slot => slot != null)
                .SelectMany(slot => slot.GetComponentsInChildren<IZECard>(true))
                .Select(card => card.theZombieType));
            foreach (int id in ids)
            {
                if (!mountedTypes.Add(id) || GameAPP.zombiePrefab[id] == null) continue;
                authored.TryGetValue(id, out var source);
                var slot = seed.FirstOrDefault(IsFreeSlot);
                if (slot == null) break;
                var card = Instantiate(template, slot.transform, false).GetComponent<IZECard>();
                card.theZombieType = id;
                if (source != null)
                    card.theZombieCost = source.theZombieCost;
                else if (TypeConfiguration.TryGetZombieAsset(id, out var asset) && asset.HasStats)
                    card.theZombieCost = asset.Data.cost;
                var icon = card.transform.GetChild(0).GetComponent<Image>();
                if (icon != null)
                {
                    var portrait = source != null && source.transform.childCount > 0
                        ? source.transform.GetChild(0).GetComponent<Image>() : null;
                    icon.sprite = portrait != null ? portrait.sprite : EvolutionZombieIndex.GetPortrait(id);
                    icon.preserveAspect = true;
                    icon.rectTransform.localScale = Vector3.one;
                    icon.rectTransform.sizeDelta = new Vector2(88, 88);
                }
                InGameHudControls.Pin(card.gameObject, slot.transform, new Vector2(.5f, .5f), Vector2.zero, .45f);
                InGameHudControls.UseRootGraphic(card.gameObject);
                zombieCards.Add(card);
            }
        }
        FitHud();
    }

    internal void FitHud()
    {
        var rect = (RectTransform)transform;
        if (rect.rect.size == hudSize) return;
        hudSize = rect.rect.size;
        if (seedBank == null) seedBank = transform.Find("SeedBank")?.gameObject;
        float bankScale = Mathf.Clamp((hudSize.x - 284f) / 810f, .5f, 1.6f);
        InGameHudControls.Pin(seedBank, transform, new Vector2(0, 1), new Vector2(8, -10), bankScale);
        InGameHudControls.Pin(shovel, transform, Vector2.one, new Vector2(-106, -76));
        InGameHudControls.Pin(glove, transform, Vector2.one, new Vector2(-12, -76));
        InGameHudControls.Pin(pauseButton, transform, Vector2.one, new Vector2(-12, -10));
        InGameHudControls.Pin(zombieCardButton != null ? zombieCardButton.gameObject : null,
            transform, Vector2.one, new Vector2(-150, -10));
    }

    private static void StyleStoneLabel(GameObject control)
    {
        if (control == null) return;
        foreach (var label in control.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            label.color = new Color32(252, 238, 178, 255);
            label.fontStyle = FontStyles.Bold;
            label.enableWordWrapping = false;
            label.enableAutoSizing = true;
            label.fontSizeMax = Mathf.Max(18f, label.fontSize);
            label.fontSizeMin = 12f;
        }
    }

    private void PauseGame()
    {
        if (OwnsBoard && GameAPP.theGameStatus == 0) UIMgr.EnterPauseMenu(0);
    }
    public static IZData GetCustomIZData()
    {
        string path = System.IO.Path.Combine(SaveInfo.GetDataPath(), "CustomIZ.json");
        if (System.IO.File.Exists(path))
        {
            try { return JsonUtility.FromJson<IZData>(System.IO.File.ReadAllText(path)); }
            catch { }
        }
        return new IZData();
    }
    public static IZData GetCustomIZData(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return GetCustomIZData();
        string path = System.IO.Path.Combine(SaveInfo.GetDataPath(), "IZLevels", name + ".json");
        if (System.IO.File.Exists(path))
        {
            try { return JsonUtility.FromJson<IZData>(System.IO.File.ReadAllText(path)); }
            catch { }
        }
        return GetCustomIZData();
    }
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
    public void RemoveCardFromBank(CardUI card, bool quick = false)
    {
        if (card == null || cardOnBank == null) return;
        int index = Array.IndexOf(cardOnBank, card);
        if (index < 0) return;

        cardOnBank[index] = null;
        CardSlotManager.DeleteCard(card);
        card.isSelected = false;
        if (cardOrigins.TryGetValue(card, out var origin))
        {
            cardOrigins.Remove(card);
            card.transform.SetParent(origin.Parent != null ? origin.Parent : null, false);
            card.transform.SetSiblingIndex(origin.Sibling);
            if (card.transform is RectTransform rect) rect.anchoredPosition = origin.Position;
            card.theNumberInCardSort = origin.Sort;
            card.gameObject.SetActive(origin.Active);
        }
        else
        {
            card.gameObject.SetActive(false);
            card.transform.SetParent(transform, false);
        }
    }
    public void ShowZombieCard()
    {
        if (!OwnsBoard || GameAPP.theGameStatus != 0) return;
        var bottom = transform.Find("IZBottomMenu")?.gameObject;
        bool nextActive = bottom == null || !bottom.activeSelf;
        if (bottom == null) bottom = CreateBottomMenu();
        if (bottom == null) return;
        bottom.SetActive(nextActive);
        if (nextActive && bottom.TryGetComponent<IZBottomMenu>(out var menu))
            menu.EditMode();
    }

    private GameObject CreateBottomMenu()
    {
        var prefab = Resources.Load<GameObject>("ui/prefabs/IZBottomMenu");
        if (prefab == null) return null;
        var bottom = Instantiate(prefab, transform, false);
        bottom.name = "IZBottomMenu";
        if (bottom.transform is RectTransform rect) InGameHudControls.Stretch(rect);
        return bottom;
    }

    private void Update()
    {
        if (!OwnsBoard) return;
        FitHud();
        if (sun != null) sun.text = board.theSun.ToString();
        if (!Input.GetKeyDown(KeyCode.Escape) && !Input.GetKeyDown(KeyCode.Space)) return;
        if (EvolutionCardPanel.BlocksLegacyPointer) return;
        if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Pause)
        {
            var pause = PauseMenu.Instance;
            if (pause != null && pause.isActiveAndEnabled && UIModalInput.CanReceive(pause))
                UIMgr.BackToGame(null);
        }
        else if (UIModalInput.CanReceive(this))
            PauseGame();
    }
}
