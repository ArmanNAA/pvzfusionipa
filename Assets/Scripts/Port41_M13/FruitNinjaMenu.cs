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

public class FruitNinjaMenu : BaseMenu
{
    public List<FruitNinjaSelectWindow> options = new List<FruitNinjaSelectWindow>();
    private FruitNinjaManager owner;
    private Board board;
    private bool pausedForChoice;
    private bool selected;
    private bool optionsReady;

    public FruitNinjaMenu()
    {
    }
    protected override void Awake()
    {
        base.Awake();
    }
    private void InitOptions()
    {
        if (owner == null || options == null) return;
        var all = owner.BuffDescriptions.Keys.Where(owner.CanOffer).ToList();
        foreach (var option in options)
        {
            if (option == null) continue;
            option.gameObject.SetActive(all.Count > 0);
            if (all.Count == 0) continue;
            int index = UnityEngine.Random.Range(0, all.Count);
            option.SetType(all[index]);
            all.RemoveAt(index);
            option.clickEvent.RemoveAllListeners();
            option.clickEvent.AddListener(() => SetOption(option));
        }
        optionsReady = true;
    }
    public void SetOption(FruitNinjaSelectWindow window)
    {
        if (!pausedForChoice || !optionsReady || selected || owner == null || board != Board.Instance || window == null
            || !window.isActiveAndEnabled || !options.Contains(window) || !owner.CanOffer(window.buffType)) return;
        selected = true;
        owner.GetNewBuff(window.buffType);
        PopMenu();
    }
    private IEnumerator Start()
    {
        if (!pausedForChoice || optionsReady) yield break;
        yield return new WaitForSecondsRealtime(1f);
        if (owner != null && board == Board.Instance) InitOptions();
        else PopMenu();
    }

    internal void OpenFor(FruitNinjaManager manager, Board ownerBoard)
    {
        owner = manager;
        board = ownerBoard;
        if (options == null || !options.Any(option => option != null))
            options = new List<FruitNinjaSelectWindow>(GetComponentsInChildren<FruitNinjaSelectWindow>(true));
        if (options.Count == 0)
        {
            PopMenu();
            return;
        }
        foreach (var animator in GetComponentsInChildren<Animator>(true))
        {
            if (animator != null) animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }
        pausedForChoice = true;
        Time.timeScale = 0f;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.Pause;
        InitOptions();
    }

    public override void OnExit()
    {
        if (!pausedForChoice) return;
        pausedForChoice = false;
        if (board == null || board != Board.Instance || board.over || board.droppedAwardOrOver
            || GameAPP.theGameStatus != (int)GameAPP.GameStatus.Pause) return;
        Time.timeScale = GameAPP.gameSpeed;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
        CursorChange.SetDefaultCursor();
    }

    protected override void OnDestroy()
    {
        OnExit();
        base.OnDestroy();
    }
}
