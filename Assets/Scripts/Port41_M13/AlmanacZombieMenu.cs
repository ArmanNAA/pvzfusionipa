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

public class AlmanacZombieMenu : AlmanacSecondMenu
{
    [Header("图鉴展示项")]
    public AlmanacZombieWindow window;
    [Header("资源")]
    public GameObject cardPrefab;
    public bool custom;
    public SerializedLevelData levelData;
    public UnityEvent<ZombieType> onClickZombieCard;

    public List<ZombieType> Shows { get; set; }
    private Func<ZombieType, bool> activeFilter = _ => true;
    private TMP_InputField search;
    private string query = string.Empty;

    protected override void Awake()
    {
        base.Awake();
        if (!Application.isPlaying) return;
        UseCardScroll();
        search = GetComponentInChildren<TMP_InputField>(true);
        if (search != null && search.onValueChanged.GetPersistentEventCount() == 0)
            search.onValueChanged.AddListener(_ => SearchChanged(search));
        ShowAll();
        if (window != null) window.InitWindow((ZombieType)0);
    }

    public void InitCards(List<ZombieType> zombieTypes)
    {
        Shows = zombieTypes;
        ShowAll();
    }

    public void SelectCard(AlmanacCardUI card)
    {
        if (card == null) return;
        window?.InitWindow(card.ZombieType);
        onClickZombieCard?.Invoke(card.ZombieType);
    }

    public void ShowAll() => ShowZombieCards(_ => true);
    public void ShowBoss() => ShowZombieCards(type => TypeMgr.IsBossZombie(type));
    public void ShowLevel() => ShowZombieCards(TypeMgr.UltiZombie_level);
    public void ShowUlti() => ShowZombieCards(TypeMgr.UltimateZombie);

    private void ShowZombieCards(Func<ZombieType, bool> condition)
    {
        activeFilter = condition;
        query = string.Empty;
        if (search != null) search.SetTextWithoutNotify(query);
        RefreshCards();
    }

    public void SearchChanged(TMP_InputField input)
    {
        string nextQuery = input != null ? input.text.Trim() : string.Empty;
        if (query == nextQuery) return;
        query = nextQuery;
        RefreshCards();
    }

    private void RefreshCards()
    {
        var entries = EvolutionZombieIndex.GetRegisteredIds().Select(id => (ZombieType)id)
            .Where(type => (Shows == null || Shows.Contains(type)) && activeFilter(type));
        if (query.Length > 0)
        {
            if (int.TryParse(query, out int id))
                entries = entries.Where(type => (int)type == id);
            else
                entries = entries.Where(type => type.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    || (EvolutionZombieIndex.TryGetZombie((int)type, out var info)
                        && !string.IsNullOrEmpty(info.name)
                        && info.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0));
        }
        ReplaceCards(cardPrefab, basicCardHead != null ? basicCardHead : basicCardContent,
            entries.ToArray(), (card, type) => card.ZombieType = type, SelectCard);
    }
}
