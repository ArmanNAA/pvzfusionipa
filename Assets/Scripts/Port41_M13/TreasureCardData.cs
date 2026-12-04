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
using System.IO;
using System.Text.RegularExpressions;

[Serializable]
public class TreasureCardData
{
    public PlantType thePlantType;
    public int durability;
    public int maxDurability;
    public long id;
    public bool equiped;
    public bool inGraden;
    public int theColumn;
    public int theRow;
    public ToolType needTool;
    public long nextTime;
    public int stage;
    public int waterLevel;
    public int cultivateLevel;

    public TreasureCardData(PlantType thePlantType, int durability, int maxDurability)
    {
        this.thePlantType = thePlantType;
        this.durability = durability;
        this.maxDurability = maxDurability;
    }
    public void Load(TreasureCard card)
    {
        if (card == null) return;
        card.PlantType = thePlantType;
        card.Durability = durability;
        card.MaxDurability = maxDurability;
        card.data = this;
        card.Init();
    }
    public void LoadGarden(BigGardenPlant plant)
    {
        if (plant == null) return;
        if (stage == 0) stage = 1;
        plant.needTool = needTool;
        plant.nextTime = nextTime;
        plant.stage = stage;
        plant.waterLevel = waterLevel;
        plant.cultivateLevel = cultivateLevel;
    }
    public void SaveFromGarden(BigGardenPlant plant)
    {
        if (plant == null) return;
        needTool = plant.needTool;
        nextTime = plant.nextTime;
        stage = plant.stage;
        waterLevel = plant.waterLevel;
        cultivateLevel = plant.cultivateLevel;
    }
}
