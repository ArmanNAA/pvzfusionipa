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

public class UIConfigMenu : BaseMenu
{
    [Header("左侧按钮设置")]
    public TMP_InputField leftButtonOffsetX;
    public TMP_InputField leftButtonOffsetY;
    public TMP_InputField leftButtonScale;
    [Header("卡槽偏移")]
    public TMP_InputField seedBankOffsetX;
    public TMP_InputField seedBankOffsetY;
    [Header("传送带偏移")]
    public TMP_InputField conveyOffsetX;
    public TMP_InputField conveyOffsetY;
    [Header("底部偏移")]
    public TMP_InputField bottomOffsetX;
    public TMP_InputField bottomOffsetY;
    [Header("游戏内底部偏移")]
    public TMP_InputField bottomOffsetInGameX;
    public TMP_InputField bottomOffsetInGameY;
    [Header("工具栏偏移")]
    public TMP_InputField toolOffsetX;
    public TMP_InputField toolOffsetY;

    public UIConfigMenu()
    {
    }
    public override void OnExit()
    {
        SaveInfo.Instance?.SavePlayerData();
        InGameText.Instance?.ShowText("界面设置已保存", 2f, -400f);
        base.OnExit();
    }
    private void Start()
    {
        if (GameAPP.config == null) return;
        GameAPP.config.EnsureDefaults();
        var cfg = GameAPP.config.UIConfig;
        if (leftButtonOffsetX != null) leftButtonOffsetX.text = cfg.leftButtonOffset.x.ToString();
        if (leftButtonOffsetY != null) leftButtonOffsetY.text = cfg.leftButtonOffset.y.ToString();
        if (leftButtonScale != null) leftButtonScale.text = cfg.leftButtonScale.ToString();
        if (seedBankOffsetX != null) seedBankOffsetX.text = cfg.seedBankOffset.x.ToString();
        if (seedBankOffsetY != null) seedBankOffsetY.text = cfg.seedBankOffset.y.ToString();
        if (conveyOffsetX != null) conveyOffsetX.text = cfg.conveyOffset.x.ToString();
        if (conveyOffsetY != null) conveyOffsetY.text = cfg.conveyOffset.y.ToString();
        if (bottomOffsetX != null) bottomOffsetX.text = cfg.bottomOffset.x.ToString();
        if (bottomOffsetY != null) bottomOffsetY.text = cfg.bottomOffset.y.ToString();
        if (bottomOffsetInGameX != null) bottomOffsetInGameX.text = cfg.bottomOffsetInGame.x.ToString();
        if (bottomOffsetInGameY != null) bottomOffsetInGameY.text = cfg.bottomOffsetInGame.y.ToString();
        if (toolOffsetX != null) toolOffsetX.text = cfg.toolOffset.x.ToString();
        if (toolOffsetY != null) toolOffsetY.text = cfg.toolOffset.y.ToString();
    }
    private void Update()
    {
        if (GameAPP.config == null || GameAPP.config.UIConfig == null) return;
        var cfg = GameAPP.config.UIConfig;
        UpdateVector2(ref cfg.leftButtonOffset, leftButtonOffsetX, leftButtonOffsetY);
        if (leftButtonScale != null && float.TryParse(leftButtonScale.text, out float sc))
            cfg.leftButtonScale = Mathf.Clamp(sc, 0.25f, 3f);
        UpdateVector2(ref cfg.seedBankOffset, seedBankOffsetX, seedBankOffsetY);
        UpdateVector2(ref cfg.conveyOffset, conveyOffsetX, conveyOffsetY);
        UpdateVector2(ref cfg.bottomOffset, bottomOffsetX, bottomOffsetY);
        UpdateVector2(ref cfg.bottomOffsetInGame, bottomOffsetInGameX, bottomOffsetInGameY);
        UpdateVector2(ref cfg.toolOffset, toolOffsetX, toolOffsetY);
    }
    private void UpdateVector2(ref Vector2 config, TMP_InputField inputX, TMP_InputField inputY)
    {
        if (inputX != null && float.TryParse(inputX.text, out float vx)) config.x = vx;
        if (inputY != null && float.TryParse(inputY.text, out float vy)) config.y = vy;
    }
}
