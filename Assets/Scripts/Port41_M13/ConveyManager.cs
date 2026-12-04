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

public class ConveyManager : MonoBehaviour
{
    private const int Capacity = 10;
    public static ConveyManager Instance;
    public List<RectTransform> belts = new List<RectTransform>();
    public List<CardUI> cardsOnBelt = new List<CardUI>();
    public RectTransform cardParents;
    public GameObject clearButton;
    private float time;
    private readonly float speed;
    private float interval;
    public int cardCount;
    private List<PlantType> plants = new List<PlantType>();
    private Board _board;
    private CardUI packetTemplate;

    private Board Board
    {
        get
        {
            if (_board == null) _board = Board.Instance;
            return _board;
        }
    }

    public ConveyManager()
    {
    }
    private void Awake()
    {
        Instance = this;
    }
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void BeltUpdate()
    {
        if (GameAPP.theGameStatus != 0 || cardParents == null) return;
        float dt = Time.deltaTime;
        float sp = speed > 0f ? speed : 45f;
        for (int i = cardsOnBelt.Count - 1; i >= 0; i--)
        {
            var c = cardsOnBelt[i];
            if (c == null) { cardsOnBelt.RemoveAt(i); continue; }
            var rt = c.transform as RectTransform;
            if (rt != null)
            {
                float minX = (i + 0.5f) * cardParents.rect.width / Capacity;
                if (rt.anchoredPosition.x > minX)
                    rt.anchoredPosition = new Vector2(Mathf.Max(minX, rt.anchoredPosition.x - sp * dt), rt.anchoredPosition.y);
            }
        }
        cardCount = cardsOnBelt.Count;
    }
    private void CardUpdate()
    {
        NewCardUpdate();
    }
    public void ClearCards()
    {
        if (Mouse.Instance != null && Mouse.Instance.theCardOnMouse != null && cardsOnBelt.Contains(Mouse.Instance.theCardOnMouse))
            Mouse.Instance.ClearItemOnMouse(clearItem: true);
        for (int i = cardsOnBelt.Count - 1; i >= 0; i--)
        {
            var packet = cardsOnBelt[i];
            if (packet == null) continue;
            packet.gameObject.SetActive(false);
            Destroy(packet.gameObject);
        }
        cardsOnBelt.Clear();
        cardCount = 0;
    }

    internal void DropCardsForBoss()
    {
        if (Mouse.Instance != null && Mouse.Instance.theCardOnMouse != null &&
            cardsOnBelt.Contains(Mouse.Instance.theCardOnMouse))
        {
            Mouse.Instance.theCardOnMouse.PutDown();
            Mouse.Instance.ClearItemOnMouse(clearItem: true);
        }

        while (cardsOnBelt.Count > 0)
        {
            int index = cardsOnBelt.Count - 1;
            var packet = cardsOnBelt[index];
            cardsOnBelt.RemoveAt(index);
            if (packet == null) continue;
            if (packet is DroppedCard dropped)
            {
                dropped.Fall();
                continue;
            }

            var raycasts = packet.GetComponent<CanvasGroup>() ?? packet.gameObject.AddComponent<CanvasGroup>();
            raycasts.blocksRaycasts = false;
            packet.disabled = true;
            packet.isAvailable = false;
            StartCoroutine(FallFromBelt(packet));
        }
        cardCount = 0;
    }

    private static IEnumerator FallFromBelt(CardUI packet)
    {
        var rect = (RectTransform)packet.transform;
        float elapsed = 0f;
        float speed = 0f;
        while (packet != null && elapsed <= 5f)
        {
            if (GameAPP.theGameStatus == 0)
            {
                float dt = Time.deltaTime;
                speed += 9.8f * dt;
                rect.anchoredPosition += Vector2.down * (speed * dt * 100f);
                elapsed += dt;
            }
            yield return null;
        }
        if (packet != null) Destroy(packet.gameObject);
    }

    internal bool Consume(CardUI packet)
    {
        if (packet == null || !cardsOnBelt.Remove(packet)) return false;
        packet.gameObject.SetActive(false);
        Destroy(packet.gameObject);
        cardCount = cardsOnBelt.Count;
        return true;
    }
    private void ElementCardEffect()
    {
        if (Board == null || !Board.boardTag.isElementRandom || cardParents == null || cardsOnBelt.Count >= Capacity)
            return;
        var pool = new List<FunctionCardType>
        {
            FunctionCardType.ElementChaosCard,
            FunctionCardType.ElementChaosCard,
            FunctionCardType.ElementUpgradeCard,
            FunctionCardType.ElementUpgradeCard,
            FunctionCardType.ElementDefenceCard,
            FunctionCardType.ElementBuffCard,
        };
        var chosen = pool[UnityEngine.Random.Range(0, pool.Count)];
        var card = SpecialCard.GetCard(chosen);
        if (card == null)
        {
            ElementUpgrade.OnElementUpgrade();
            return;
        }
        card.transform.SetParent(cardParents, false);
        card.thisUI = GetComponentInParent<InGameUIMgr>();
        card.isExtra = true;
        card.isSelected = true;
        card.preSelected = true;
        if (card.transform is RectTransform rect && cardParents.rect.width > 0f && cardParents.rect.height > 0f)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            float slotWidth = cardParents.rect.width / Capacity;
            rect.anchoredPosition3D = new Vector3(cardParents.rect.width - slotWidth * 0.5f, 0f, 0f);
            float w = rect.rect.width > 0f ? rect.rect.width : 100f;
            float h = rect.rect.height > 0f ? rect.rect.height : 140f;
            rect.localScale = Vector3.one * Mathf.Min(slotWidth / w, cardParents.rect.height / h) * 0.94f;
        }
        InGameHudControls.UseRootGraphic(card.gameObject);
        cardsOnBelt.Add(card);
        cardCount = cardsOnBelt.Count;
    }
    private bool FlagConveyPlant(PlantType theSeedType)
    {
        return GetCardCount(theSeedType) < 3;
    }
    private int GetCardCount(PlantType theSeedType)
    {
        int cnt = 0;
        for (int i = 0; i < cardsOnBelt.Count; i++)
            if (cardsOnBelt[i] != null && cardsOnBelt[i].thePlantType == theSeedType) cnt++;
        return cnt;
    }
    private List<PlantType> GetCardPool()
    {
        if (Board != null && Board.boardTag.isElementRandom)
        {
            return GetElementPlants();
        }
        if (Board != null && Board.boardTag.isSuperRandom)
        {
            var pool = Lawnf.GetAllPlantTypes();
            if (pool != null && pool.Count > 0)
            {
                var eligible = pool.Where(pt => IsPlayablePlant(pt) && (!TypeMgr.IsWaterPlant((int)pt) || Board.IsPool)).ToList();
                if (eligible.Count > 0) return eligible;
            }
        }
        if (GameAPP.theBoardType == (int)LevelType.StarAdvanture)
        {
            var authoredPool = AdvantureConfig.GetConveyPlants((AdvantureLevel)GameAPP.theBoardLevel);
            if (authoredPool != null && authoredPool.Count > 0) return new List<PlantType>(authoredPool);
        }
        if (GameLevel.LevelManager.TryGetLevelData(out var ld) && ld != null)
        {
            if (ld.PreselectCards != null && ld.PreselectCards.Count > 0) return new List<PlantType>(ld.PreselectCards);
        }
        if (GameAPP.theBoardType == (int)LevelType.Challenge && GameAPP.theBoardLevel == (int)ChallengeLevel.FlagConvey)
        {
            var all = Lawnf.GetAllPlantTypes();
            if (all != null && all.Count > 0)
            {
                var pool = all.Where(pt => IsPlayablePlant(pt) && !TypeMgr.IsWaterPlant((int)pt)
                    && (!Lawnf.IsUltiPlant(pt) || (GameAPP.unlockMixPlant != null && GameAPP.unlockMixPlant[(int)pt]))).ToList();
                if (pool.Count > 0) return pool;
            }
        }
        if (Board != null && Board.seedPool != null && Board.seedPool.Count > 0)
        {
            return new List<PlantType>(Board.seedPool);
        }
        return new List<PlantType> { PlantType.Peashooter, PlantType.WallNut, PlantType.CherryBomb, PlantType.PotatoMine, PlantType.Chomper };
    }

    private bool IsPlayablePlant(PlantType type)
    {
        int id = (int)type;
        if (id < 0 || type == PlantType.MagnetBox || Board?.createPlant?.SpecialPlant(id) == true) return false;
        var prefab = GameAPP.plantPrefab[id];
        return prefab != null && prefab.TryGetComponent<Plant>(out _);
    }

    private PlantType GetCardType()
    {
        if (plants == null || plants.Count == 0) plants = GetCardPool();
        if (plants == null || plants.Count == 0) return PlantType.Peashooter;
        for (int attempt = 0; attempt < 10; attempt++)
        {
            var pt = plants[UnityEngine.Random.Range(0, plants.Count)];
            if (FlagConveyPlant(pt)) return pt;
        }
        return plants[UnityEngine.Random.Range(0, plants.Count)];
    }
    public List<PlantType> GetElementPlants()
    {
        var all = Lawnf.GetAllPlantTypes();
        var list = all != null
            ? all.Where(p => Lawnf.IsBasicPlant((int)p) && !TypeMgr.IsWaterPlant(p) && IsPlayablePlant(p)).ToList()
            : new List<PlantType>();
        if (UnityEngine.Random.Range(0, 10) != 0)
            list.RemoveAll(p => (int)p > 32);
        if (!list.Contains(PlantType.Present) && IsPlayablePlant(PlantType.Present))
            list.Add(PlantType.Present);
        if (list.Count == 0)
            return new[] { PlantType.CherryBomb, PlantType.IceShroom, PlantType.Jalapeno, PlantType.DoomShroom, PlantType.TorchWood }
                .Where(IsPlayablePlant).ToList();
        return list;
    }
    private void NewCardUpdate()
    {
        if (GameAPP.theGameStatus != 0 || Board == null || !Board.boardTag.isConvey) return;
        time += Time.deltaTime;
        float iv = interval > 0f ? interval : 4.5f;
        if (time < iv) return;
        time = 0f;
        if (cardsOnBelt.Count >= Capacity) return;
        if (Board.boardTag.isElementRandom && UnityEngine.Random.Range(0, 10) == 0)
        {
            ElementCardEffect();
            return;
        }
        AddPacket(GetCardType());
    }

    internal CardUI AddPacket(PlantType type)
    {
        if (cardParents == null || cardsOnBelt.Count >= Capacity || cardParents.rect.width <= 0f || cardParents.rect.height <= 0f) return null;
        if (packetTemplate == null)
        {
            var prefab = Resources.Load<GameObject>("items/NormalCard");
            if (prefab != null) packetTemplate = prefab.GetComponent<CardUI>();
        }
        if (packetTemplate == null || !(packetTemplate.transform is RectTransform templateRect)
            || templateRect.rect.width <= 0f || templateRect.rect.height <= 0f) return null;
        var packet = Instantiate(packetTemplate, cardParents, false);
        int seedType = (int)type;
        var icon = packet.transform.Find("Icon")?.GetComponent<Image>() ?? packet.GetComponent<Image>();
        var portrait = Round17MenuBindings.GetPlantPortrait(seedType) ?? icon?.sprite;
        packet.ConfigureEvolution(seedType, GetComponentInParent<InGameUIMgr>(), portrait);
        packet.theSeedCost = 0;
        packet.isExtra = true;
        if (packet.transform.childCount > 1 && packet.transform.GetChild(1).TryGetComponent<TextMeshProUGUI>(out var costLabel))
            costLabel.text = "";
        var rect = (RectTransform)packet.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        float slotWidth = cardParents.rect.width / Capacity;
        rect.anchoredPosition3D = new Vector3(cardParents.rect.width - slotWidth * 0.5f, 0f, 0f);
        rect.localScale = Vector3.one * Mathf.Min(slotWidth / rect.rect.width, cardParents.rect.height / rect.rect.height) * 0.94f;
        InGameHudControls.UseRootGraphic(packet.gameObject);
        cardsOnBelt.Add(packet);
        cardCount = cardsOnBelt.Count;
        return packet;
    }
    private void Start()
    {
        if (_board == null) _board = Board.Instance;
        if (_board != null && _board.config != null && _board.config.conveyInterval > 0f)
            interval = _board.config.conveyInterval;
        else if (interval <= 0f)
            interval = 4.5f;
        if (clearButton != null && _board != null)
            clearButton.SetActive(_board.boardTag.isElementRandom);
        plants = GetCardPool() ?? new List<PlantType>();
        if (GameAPP.theBoardType == (int)LevelType.Challenge && GameAPP.theBoardLevel == (int)ChallengeLevel.LoonGame)
            time = 10f;
    }
    private void Update()
    {
        BeltUpdate();
        CardUpdate();
    }
}
