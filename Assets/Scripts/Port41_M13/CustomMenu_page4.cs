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

public class CustomMenu_page4 : CustomMenu_page
{
    public ToggleGroup toggleGroup;
    public Toggle DefaultVictory;
    public Toggle IZVictory;

    public CustomMenu_page4()
    {
    }
    public override void LoadOriginalSettings()
    {
        var vt = menu?.LevelData != null ? menu.LevelData.victoryType : VictoryType.DefaultVictory;
        if (DefaultVictory != null) DefaultVictory.isOn = vt == VictoryType.DefaultVictory;
        if (IZVictory != null) IZVictory.isOn = vt == VictoryType.IZVictory;
    }
    public override void OnExport()
    {
        if (menu?.LevelData == null) return;
        if (IZVictory != null && IZVictory.isOn)
            menu.LevelData.victoryType = VictoryType.IZVictory;
        else
            menu.LevelData.victoryType = VictoryType.DefaultVictory;
    }
}
