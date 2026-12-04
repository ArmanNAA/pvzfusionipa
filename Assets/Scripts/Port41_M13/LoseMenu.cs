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

public class LoseMenu : BaseMenu
{
    public TextMeshProUGUI title;
    private BoardStatistics godCoinStatistics;
    private string failureTitle;
    private int displayedCoins = -1;
    private string displayedDescription;

    protected override void Awake()
    {
        base.Awake();
        foreach (var old in GetComponentsInChildren<LoseMenuBtn>(true))
        {
            old.enabled = false;
            Round17MenuBindings.Bind(old.gameObject, old.Activate);
        }
    }

    private void Start()
    {
        godCoinStatistics = Board.Instance != null ? Board.Instance.boardStatistics : null;
        failureTitle = title != null && !string.IsNullOrEmpty(title.text) ? title.text : "游戏结束";
        RefreshGodCoins();
    }

    private void Update()
    {
        RefreshGodCoins();
    }

    private void RefreshGodCoins()
    {
        if (title == null || godCoinStatistics == null) return;
        int coins = godCoinStatistics.godCoinsEarned;
        string desc = godCoinStatistics.godCoinRewardDescription ?? string.Empty;
        if (coins == displayedCoins && desc == displayedDescription) return;
        displayedCoins = coins;
        displayedDescription = desc;
        if (godCoinStatistics.hasGodCoinReward && coins > 0)
        {
            string extra = string.IsNullOrEmpty(desc) ? string.Empty : $"\n{desc}";
            title.text = $"{failureTitle}\n<size=85%>本局获得：{coins}诸神币</size>{extra}";
        }
        else if (!string.IsNullOrEmpty(failureTitle))
        {
            title.text = failureTitle;
        }
    }
}
