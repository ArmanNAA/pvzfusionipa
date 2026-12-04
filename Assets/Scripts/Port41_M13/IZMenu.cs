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

public class IZMenu : BaseMenu
{
    public TheButton firstWindow;
    public GridLayoutGroup gridLayout;

    protected override void Awake()
    {
        base.Awake();
        var exit = Round17MenuBindings.Find(transform, "Goback");
        var legacy = exit != null ? exit.GetComponent<Advanture_Btn>() : null;
        if (legacy != null) legacy.enabled = false;
        if (exit != null) Round17MenuBindings.Bind(exit.gameObject, PopMenu);
    }

    private void Start()
    {
        if (firstWindow == null) return;
        CustomIZManager.TryRegisterLocalLevel(out var custom);
        var registry = GameLevel.LevelManager.registry;
        var levels = registry.DynamicLevels.Values.Concat(registry.PredefinedLevels.Values)
            .Where(level => level.LevelType == LevelType.IZ)
            .GroupBy(level => level.LevelNumber).Select(group => group.First())
            .OrderByDescending(level => level == custom).ThenBy(level => level.LevelNumber)
            .Select(level => (Number: level.LevelNumber, Name: level.Name)).ToList();
        if (levels.All(entry => entry.Number != 1))
            levels.Insert(custom == null ? 0 : 1, (1, "伊芙挑战"));
        for (int i = 0; i < levels.Count; i++)
        {
            var entry = levels[i];
            var control = i == 0 ? firstWindow : Instantiate(firstWindow, firstWindow.transform.parent, false);
            control.name = "IZ " + entry.Number;
            var label = control.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)
                .FirstOrDefault(text => text.name == "Name");
            if (label != null) label.text = entry.Name;
            var trophy = Round17MenuBindings.Find(control.transform, "Trophy");
            if (trophy != null) trophy.gameObject.SetActive(UIMgr.IsLevelComplete((int)LevelType.IZ, entry.Number));
            control.theEvent = new UnityEvent();
            control.theEvent.AddListener(() => UIMgr.EnterGame((int)LevelType.IZ, entry.Number));
            UISafeAreaAdapter.EnsureTouchTarget(control.HitGraphic);
        }
    }
}
