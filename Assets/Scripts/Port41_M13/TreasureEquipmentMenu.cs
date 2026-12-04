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

public class TreasureEquipmentMenu : BaseMenu
{
    public static TreasureEquipmentMenu Instance;
    public Transform library;
    public GameObject samplePage;
    public Transform equipedLibrary;
    public TextMeshProUGUI armament;
    private readonly List<TreasureCard> localCards = new List<TreasureCard>();
    private const int PageSize = 14;
    private int page;

    public TreasureEquipmentMenu()
    {
    }
    protected override void Awake()
    {
        base.Awake();
        Instance = this;
    }
    private void InitCards()
    {
        if (samplePage == null || library == null) return;
        samplePage.SetActive(true);
        foreach (var c in localCards)
        {
            if (c == null) continue;
            c.gameObject.SetActive(false);
            Destroy(c.gameObject);
        }
        localCards.Clear();

        var all = TreasureData.treasureCards ?? new List<TreasureCardData>();
        var warehouse = all.Where(card => card != null && !card.inGraden && !card.equiped).ToList();
        page = Mathf.Clamp(page, 0, Mathf.Max(0, (warehouse.Count - 1) / PageSize));
        var equipped = all.Where(card => card != null && !card.inGraden && card.equiped).ToList();
        var equippedSlots = equipedLibrary == null ? new List<Transform>()
            : equipedLibrary.Cast<Transform>()
                .Where(slot => slot.name.StartsWith("TreasureCardBank", StringComparison.Ordinal)).ToList();
        int nextSlot = 0;
        foreach (var cd in warehouse.Skip(page * PageSize).Take(PageSize).Concat(equipped))
        {
            Transform parent = cd.equiped && nextSlot < equippedSlots.Count
                ? equippedSlots[nextSlot++] : samplePage.transform;
            var card = TreasureCard.Spawn(parent);
            if (card != null)
            {
                cd.Load(card);
                localCards.Add(card);
                card.theStatus = TreasureCard.Status.Equipment;
                card.Selected = selected =>
                {
                    if (TreasureData.ToggleEquipment(selected.data)) InitCards();
                    else GameAPP.PlaySound(26);
                };
            }
        }
        if (armament != null)
            armament.text = $"已装备：{all.Count(c => c != null && c.equiped)} / {TreasureData.EquipmentLimit}";
    }
    public void LastPage()
    {
        page--;
        InitCards();
    }

    public void NextPage()
    {
        page++;
        InitCards();
    }

    private void Start() => InitCards();
    public override void OnBackEnter() => InitCards();
    protected override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }

    public void UpdateCards()
    {
        InitCards();
    }
}
