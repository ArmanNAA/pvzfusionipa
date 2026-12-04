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

public class EveOptionWindow : BaseWindow
{
    public List<TextMeshProUGUI> buttonText = new List<TextMeshProUGUI>();
    public bool selected;
    public EveBuff buffType;

    public EveOptionWindow()
    {
    }
    protected override void Awake()
    {
        base.Awake();
        selected = false;
        SetDescription(string.Empty);
    }
    public override void OnAnimOver()
    {
        base.OnAnimOver();
        if (axis != null) SetPlant(EveManager.GetPlantType(0));
    }
    public void SelectedByRow(int row)
    {
        selected = true;
        Interactable = false;
        foreach (var label in buttonText)
            if (label != null) label.text = $"第 {row + 1} 行";
    }

    internal void ShowEmptyRow(int row)
    {
        SetChoiceTitle($"第 {row + 1} 行");
        SetDescription("这一行还没有获得词条。");
        foreach (var label in buttonText)
            if (label != null) label.text = string.Empty;
    }

    public void SetType(EveBuff eveBuff)
    {
        buffType = eveBuff;
        selected = false;
        SetChoiceTitle(eveBuff.ToString());
        SetDescription(EveBuffData.GetDescription(eveBuff));
        PlantType icon;
        switch (eveBuff)
        {
            case EveBuff.大蒜: icon = PlantType.Garlic; break;
            case EveBuff.火焰支援:
            case EveBuff.火焰支援II: icon = PlantType.Jalapeno; break;
            case EveBuff.寒冰支援:
            case EveBuff.寒冰支援II: icon = PlantType.IceShroom; break;
            case EveBuff.魅惑支援:
            case EveBuff.魅惑支援II: icon = PlantType.HypnoShroom; break;
            case EveBuff.坚如磐石:
            case EveBuff.捍卫之力: icon = PlantType.TallNut; break;
            case EveBuff.南瓜护卫: icon = PlantType.Pumpkin; break;
            default: icon = PlantType.Peashooter; break;
        }
        SetPreviewSprite(Round17MenuBindings.GetPlantPortrait((int)icon));
        foreach (var label in buttonText)
            if (label != null) label.text = "选择";
    }
}
