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

public class TreasureEvacuateMenu : BaseMenu
{
    public TreasureManager manager;
    public List<TextMeshProUGUI> eva1Text = new List<TextMeshProUGUI>();
    public TaskType taskType1;
    public List<TextMeshProUGUI> eva2Text = new List<TextMeshProUGUI>();
    public TaskType taskType2;

    public TreasureEvacuateMenu()
    {
    }
    private float previousTimeScale;
    private int previousStatus;
    private bool paused;
    public void Evacuate1() => Confirm(taskType1);
    public void Evacuate2() => Confirm(taskType2);

    private void Confirm(TaskType selected)
    {
        if (paused && UIModalInput.CanReceive(this) && manager != null
            && manager.board == Board.Instance && manager.TryBeginEvacuation(selected))
            PopMenu();
    }

    private void Start()
    {
        if (manager == null) manager = TreasureManager.Instance;
        if (taskType1 == taskType2) taskType2 = TaskType.LoseBagEvacuate;
        foreach (var label in eva1Text) if (label != null) label.text = "普通撤离";
        foreach (var label in eva2Text) if (label != null) label.text = "丢弃背包后撤离";
        if (manager == null || manager.board == null || manager.board != Board.Instance || manager.Settled) return;
        previousTimeScale = Time.timeScale;
        previousStatus = GameAPP.theGameStatus;
        paused = true;
        Time.timeScale = 0f;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.OpenOptions;
    }

    public override void OnExit()
    {
        if (!paused || manager == null || manager.Settled || Board.Instance != manager.board) return;
        paused = false;
        Time.timeScale = previousTimeScale;
        GameAPP.theGameStatus = previousStatus;
    }
}
