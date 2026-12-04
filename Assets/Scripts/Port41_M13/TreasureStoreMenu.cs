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

public class TreasureStoreMenu : BaseMenu
{
    public Transform library;
    public GameObject samplePage;
    private readonly List<TreasureCard> offers = new List<TreasureCard>();
    private int purchasedCount;
    private const int PageSize = 12;
    private int page;

    public TreasureStoreMenu()
    {
    }
    private void InitCards()
    {
        if (samplePage == null || library == null) return;
        samplePage.SetActive(true);
        var pool = TreasureData.GetLastPool(TreasureData.difficulty);
        var registered = new HashSet<int>(GameAPP.plantPrefab.GetRegisteredIds());
        pool = pool?.Where(type => registered.Contains((int)type)).Distinct().ToList();
        if (pool == null || pool.Count == 0)
            pool = new List<PlantType> { PlantType.Peashooter, PlantType.SunFlower, PlantType.WallNut };
        for (int i = 0; i < Mathf.Min(24, pool.Count); i++)
        {
            int pick = UnityEngine.Random.Range(i, pool.Count);
            (pool[i], pool[pick]) = (pool[pick], pool[i]);
            var pt = pool[i];
            var card = TreasureCard.Spawn(samplePage.transform);
            if (card != null)
            {
                card.data = null;
                card.PlantType = pt;
                card.Durability = TreasureData.Durbility;
                card.MaxDurability = TreasureData.Durbility;
                card.theStatus = TreasureCard.Status.Store;
                card.Init();
                offers.Add(card);
                card.Selected = ConfirmPurchase;
            }
        }
        ShowPage(0);
    }
    private TreasureCard pendingPurchase;

    private void ConfirmPurchase(TreasureCard offer)
    {
        if (offer == null || !offers.Contains(offer)) return;
        if (PushPrefab(Resources.Load<GameObject>("ui/prefabs/TreasureConfirmMenu")) is TreasureConfirmMenu menu)
        {
            purchasedCount = TreasureData.treasureCards.Count;
            pendingPurchase = offer;
            menu.card = offer;
            menu.confirmType = ConfirmType.Buy;
        }
    }

    public override void OnBackEnter()
    {
        if (pendingPurchase != null && TreasureData.treasureCards.Count > purchasedCount)
        {
            offers.Remove(pendingPurchase);
            pendingPurchase.gameObject.SetActive(false);
            Destroy(pendingPurchase.gameObject);
            ShowPage(page);
        }
        pendingPurchase = null;
    }

    public void LastPage() => ShowPage(page - 1);
    public void NextPage() => ShowPage(page + 1);

    private void ShowPage(int index)
    {
        page = Mathf.Clamp(index, 0, Mathf.Max(0, (offers.Count - 1) / PageSize));
        for (int i = 0; i < offers.Count; i++)
            offers[i].gameObject.SetActive(i / PageSize == page);
    }

    private void Start()
    {
        InitCards();
    }
}
