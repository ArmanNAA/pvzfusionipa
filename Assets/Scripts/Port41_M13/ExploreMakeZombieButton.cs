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

public class ExploreMakeZombieButton : TheButton
{
    public ZombieType theZombieType;
    public TextMeshProUGUI sceneText;
    public bool selected;
    private ExploreMakeMenu menu;

    public ExploreMakeZombieButton()
    {
    }
    public override void OnPointerDown(PointerEventData eventData)
    {
        if (!TryBeginPointerPress(eventData)) return;
        if (menu == null) ResolveMenu();
        if (menu?.levelData == null) return;
        menu.levelData.zombiesToAppear ??= new List<ZombieType>();
        var zombies = menu.levelData.zombiesToAppear;
        selected = !zombies.Contains(theZombieType);
        if (selected) zombies.Add(theZombieType);
        else zombies.RemoveAll(zombie => zombie == theZombieType);
        UpdateColor();
        menu.UpdateContentSize();
        CursorChange.SetDefaultCursor();
    }
    private void Start()
    {
        ResolveMenu();
        if (sceneText == null) sceneText = GetComponentInChildren<TextMeshProUGUI>(true);
        if (sceneText != null) sceneText.text = $"{Lawnf.GetName(theZombieType)} ({(int)theZombieType})";
        selected = menu?.levelData?.zombiesToAppear?.Contains(theZombieType) == true;
        UpdateColor();
    }

    private void UpdateColor()
    {
        if (sceneText != null) sceneText.color = selected ? new Color(0.25f, 1f, 0.35f, 1f) : Color.white;
    }

    private void ResolveMenu()
    {
        var parentMenu = GetComponentInParent<ExploreMakeMenu>();
        menu = parentMenu != null ? parentMenu : ExploreMakeMenu.Instance;
    }
}
