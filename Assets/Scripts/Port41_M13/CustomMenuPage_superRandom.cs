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

public class CustomMenuPage_superRandom : CustomMenu_page
{
    public Toggle applyRandomData;
    public TMP_InputField plantModifyMin;
    public TMP_InputField plantModifyMax;
    public TMP_InputField plantSpeedMin;
    public TMP_InputField plantSpeedMax;
    public TMP_InputField plantSpeedAvg;
    public TMP_InputField zombieModifyMin;
    public TMP_InputField zombieModifyMax;
    public TMP_InputField zombieModifyAvg;
    public TMP_InputField zombieSpeedMin;
    public TMP_InputField zombieSpeedMax;
    public TMP_InputField zombieSpeedAvg;
    public TMP_InputField zombieScaleMin;
    public TMP_InputField zombieScaleMax;
    public TMP_InputField zombieScaleAvg;

    public CustomMenuPage_superRandom()
    {
    }
    public override void LoadOriginalSettings()
    {
        var cfg = menu?.LevelData?.boardConfig;
        if (cfg == null) return;
        if (applyRandomData != null) applyRandomData.isOn = cfg.applyRandomData;
        if (plantModifyMin != null) plantModifyMin.text = cfg.plantModifyMin.ToString("0.##");
        if (plantModifyMax != null) plantModifyMax.text = cfg.plantModifyMax.ToString("0.##");
        if (plantSpeedMin != null) plantSpeedMin.text = cfg.plantSpeedMin.ToString("0.##");
        if (plantSpeedMax != null) plantSpeedMax.text = cfg.plantSpeedMax.ToString("0.##");
        if (plantSpeedAvg != null) plantSpeedAvg.text = cfg.plantSpeedAvg.ToString("0.##");
        if (zombieModifyMin != null) zombieModifyMin.text = cfg.zombieModifyMin.ToString("0.##");
        if (zombieModifyMax != null) zombieModifyMax.text = cfg.zombieModifyMax.ToString("0.##");
        if (zombieModifyAvg != null) zombieModifyAvg.text = cfg.zombieModifyAvg.ToString("0.##");
        if (zombieSpeedMin != null) zombieSpeedMin.text = cfg.zombieSpeedMin.ToString("0.##");
        if (zombieSpeedMax != null) zombieSpeedMax.text = cfg.zombieSpeedMax.ToString("0.##");
        if (zombieSpeedAvg != null) zombieSpeedAvg.text = cfg.zombieSpeedAvg.ToString("0.##");
        if (zombieScaleMin != null) zombieScaleMin.text = cfg.zombieScaleMin.ToString("0.##");
        if (zombieScaleMax != null) zombieScaleMax.text = cfg.zombieScaleMax.ToString("0.##");
        if (zombieScaleAvg != null) zombieScaleAvg.text = cfg.zombieScaleAvg.ToString("0.##");
    }
    public override void OnExport()
    {
        var cfg = menu?.LevelData?.boardConfig;
        if (cfg == null) return;
        if (applyRandomData != null) cfg.applyRandomData = applyRandomData.isOn;
        if (plantModifyMin != null && float.TryParse(plantModifyMin.text, out float v1)) cfg.plantModifyMin = v1;
        if (plantModifyMax != null && float.TryParse(plantModifyMax.text, out float v2)) cfg.plantModifyMax = v2;
        if (plantSpeedMin != null && float.TryParse(plantSpeedMin.text, out float v3)) cfg.plantSpeedMin = v3;
        if (plantSpeedMax != null && float.TryParse(plantSpeedMax.text, out float v4)) cfg.plantSpeedMax = v4;
        if (plantSpeedAvg != null && float.TryParse(plantSpeedAvg.text, out float v5)) cfg.plantSpeedAvg = v5;
        if (zombieModifyMin != null && float.TryParse(zombieModifyMin.text, out float v6)) cfg.zombieModifyMin = v6;
        if (zombieModifyMax != null && float.TryParse(zombieModifyMax.text, out float v7)) cfg.zombieModifyMax = v7;
        if (zombieModifyAvg != null && float.TryParse(zombieModifyAvg.text, out float v8)) cfg.zombieModifyAvg = v8;
        if (zombieSpeedMin != null && float.TryParse(zombieSpeedMin.text, out float v9)) cfg.zombieSpeedMin = v9;
        if (zombieSpeedMax != null && float.TryParse(zombieSpeedMax.text, out float v10)) cfg.zombieSpeedMax = v10;
        if (zombieSpeedAvg != null && float.TryParse(zombieSpeedAvg.text, out float v11)) cfg.zombieSpeedAvg = v11;
        if (zombieScaleMin != null && float.TryParse(zombieScaleMin.text, out float v12)) cfg.zombieScaleMin = v12;
        if (zombieScaleMax != null && float.TryParse(zombieScaleMax.text, out float v13)) cfg.zombieScaleMax = v13;
        if (zombieScaleAvg != null && float.TryParse(zombieScaleAvg.text, out float v14)) cfg.zombieScaleAvg = v14;
    }
}
