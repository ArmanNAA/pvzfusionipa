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
public class GodData
{
    public PlantType selectedPlant = PlantType.Peashooter;
    public List<RouteChoice> plantRouteChoices = new List<RouteChoice>();
    public List<PlantType> unlockedPlants = new List<PlantType>();

    public GodData()
    {
    }
    public int GetRouteChoice(PlantType plant)
    {
        if (plantRouteChoices == null) return 0;
        PlantType basePt = GodEvolution.GetBasePlant(plant);
        foreach (var rc in plantRouteChoices)
        {
            if (rc != null && rc.basePlant == basePt)
                return rc.routeIndex;
        }
        return 0;
    }
    public void SetRouteChoice(PlantType plant, int routeIndex)
    {
        if (plantRouteChoices == null) plantRouteChoices = new List<RouteChoice>();
        PlantType basePt = GodEvolution.GetBasePlant(plant);
        for (int i = 0; i < plantRouteChoices.Count; i++)
        {
            if (plantRouteChoices[i] != null && plantRouteChoices[i].basePlant == basePt)
            {
                plantRouteChoices[i].routeIndex = routeIndex;
                return;
            }
        }
        plantRouteChoices.Add(new RouteChoice(basePt, routeIndex));
    }
}
