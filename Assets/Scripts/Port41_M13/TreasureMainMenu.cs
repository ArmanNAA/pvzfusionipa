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

public class TreasureMainMenu : BaseMenu
{
    public static TreasureMainMenu Instance;
    public TextMeshProUGUI mapText;
    public TextMeshProUGUI autoCollectText;

    public TreasureMainMenu()
    {
    }
    public void AutoCollect()
    {
        TreasureData.autoCollect = !TreasureData.autoCollect;
        TreasureData.SaveLocalProgress();
    }
    protected override void Awake()
    {
        base.Awake();
        Instance = this;
        TreasureData.LoadLocalProgress();
    }
    public void Back() => PopMenu();
    public void EnterEquipment() => PushMenuUp("TreasureEquipmentMenu");
    public void EnterFateLevel()
    {
        TreasureData.difficulty = TreasureDifficulty.Fate;
        CursorChange.SetDefaultCursor();
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.Treasure_fate);
    }
    public void EnterGarden()
    {
        CursorChange.SetDefaultCursor();
        PushMenuUp("BigGardenUI");
    }
    public void EnterHardLevel()
    {
        TreasureData.difficulty = TreasureDifficulty.Hard;
        CursorChange.SetDefaultCursor();
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.TreasureLevel2);
    }
    public void EnterHellLevel()
    {
        TreasureData.difficulty = TreasureDifficulty.Hell;
        CursorChange.SetDefaultCursor();
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.TreasureLevel3);
    }
    public void EnterNormalLevel()
    {
        TreasureData.difficulty = TreasureDifficulty.Normal;
        CursorChange.SetDefaultCursor();
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.TreasureLevel1);
    }
    public void EnterStore() => PushMenuUp("TreasureStoreMenu");
    public void EnterUpgrade()
    {
        PushMenuUp("TreasureUpgradeMenu");
    }
    public void EnterUpgradeLevel()
    {
        TreasureData.difficulty = TreasureDifficulty.Upgrade;
        CursorChange.SetDefaultCursor();
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.TreasureLevel4);
    }
    public void EnterWareHouse() => PushMenuUp("TreasureWarehouseMenu");
    public void SetSceneType(string name)
    {
        if (!string.IsNullOrEmpty(name) && Enum.TryParse<SceneType>(name, true, out var sc))
            TreasureData.levelSceneType = sc;
    }
    public void TryReset()
    {
        if (PushPrefab(Resources.Load<GameObject>("ui/prefabs/TreasureConfirmMenu")) is TreasureConfirmMenu menu)
        {
            menu.confirmType = ConfirmType.Reset;
            menu.customText = "确认重置秘境进度？";
        }
    }
    protected override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }

    private void Update()
    {
        if (mapText != null) mapText.text = MapData_cs.GetSceneName(TreasureData.levelSceneType);
        if (autoCollectText != null) autoCollectText.text = TreasureData.autoCollect ? "自动收集：开" : "自动收集：关";
    }
}
