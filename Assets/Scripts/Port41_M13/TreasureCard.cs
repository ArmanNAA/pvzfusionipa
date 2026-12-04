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
using System.IO;
using System.Text.RegularExpressions;

public class TreasureCard : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
{
    public enum Status
    {
    WareHouse = 0,
    Store = 1,
    Game = 2,
    Equipment = 3,
    Upgrade = 4,
    }

    [SerializeField]
    private PlantType _plantType;
    [SerializeField]
    private int _durability;
    [SerializeField]
    private int _maxDurability;
    [Header("引用")]
    public TreasureCardData data;
    public List<Sprite> sprites = new List<Sprite>();
    public Action<TreasureCard> Selected { get; set; }
    private Vector2 pressPosition;
    private Image cardIcon;
    private Image back;
    private TextMeshProUGUI durText;
    [Header("属性")]
    public int cost;
    public CardLevel level;
    public Status theStatus;

    public int Durability { get; set; }
    public int MaxDurability { get; set; }
    public PlantType PlantType { get; set; }
    public int RealCost => MaxDurability <= 1 ? 0 : Mathf.FloorToInt(cost * (float)Durability / MaxDurability);

    public TreasureCard()
    {
    }
    private void Awake()
    {
        var icon = transform.Find("Icon");
        cardIcon = icon != null ? icon.GetComponent<Image>() : null;
        if (cardIcon == null)
        {
            cardIcon = GetComponentInChildren<Image>(true);
        }
        back = GetComponent<Image>();
        durText = GetComponentInChildren<TextMeshProUGUI>(true);
    }
    public static TreasureCard Spawn(Transform parent)
    {
        if (parent == null) return null;
        var prefab = Resources.Load<GameObject>("ui/cards/prefab/TreasureCard");
        if (prefab == null || !prefab.TryGetComponent<TreasureCard>(out var authored)) return null;
        var card = Instantiate(authored, parent, false);
        foreach (var graphic in card.GetComponentsInChildren<Graphic>())
            graphic.raycastTarget = graphic.gameObject == card.gameObject;
        if (parent.GetComponent<LayoutGroup>() == null && card.transform is RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        return card;
    }

    public void Init()
    {
        level = TreasureData.GetCardLevel(PlantType);
        cost = TreasureData.GetPlantCost(PlantType);
        if (MaxDurability <= 0) MaxDurability = TreasureData.Durbility;
        if (data == null && Durability <= 0) Durability = MaxDurability;
        if (back != null && sprites != null && (int)level >= 0 && (int)level < sprites.Count && sprites[(int)level] != null)
            back.sprite = sprites[(int)level];
        SetIcon();
    }
    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData != null) pressPosition = eventData.position;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (Selected == null || !UIModalInput.CanReceive(this) || eventData == null
            || eventData.button != PointerEventData.InputButton.Left
            || !RetinaPointerInput.IsTap(eventData, this, pressPosition)) return;
        GameAPP.PlaySound(19);
        Selected(this);
    }
    public void Sell()
    {
        if (data == null || data.equiped || data.inGraden || TreasureData.treasureCards == null) return;
        int index = TreasureData.treasureCards.IndexOf(data);
        if (index < 0) return;
        int price = RealCost;
        TreasureData.treasureCards.RemoveAt(index);
        TreasureData.treasureMoney += price;
        if (!TreasureData.SaveLocalProgress())
        {
            TreasureData.treasureCards.Insert(index, data);
            TreasureData.treasureMoney -= price;
            return;
        }
        GameAPP.PlaySound(3);
        Destroy(gameObject);
    }
    private void SetIcon()
    {
        if (cardIcon == null) return;
        int id = (int)PlantType;
        var preview = GameAPP.prePlantPrefab[id] ?? GameAPP.plantPrefab[id];
        if (preview != null)
        {
            var sr = preview.GetComponentsInChildren<SpriteRenderer>(true)
                .FirstOrDefault(renderer => renderer.sprite != null &&
                    !renderer.name.Contains("Shadow", StringComparison.OrdinalIgnoreCase));
            if (sr != null) cardIcon.sprite = sr.sprite;
        }
        if (durText != null) durText.text = $"{Durability}/{MaxDurability}";
    }
    private void Start()
    {
        Init();
    }
}
