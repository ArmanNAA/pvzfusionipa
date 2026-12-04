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

[Serializable]
public class TravelRogueCardData
{
    public int id;
    public PlantType plant;
    public int quality;
    public int price;
    public int purchaseCost;
    public bool sold;
    public float cooldown;
    public bool reserve;
    public int slot;
    public List<TravelRogueEquipmentId> equipment = new List<TravelRogueEquipmentId>();
    public List<string> equipmentSources = new List<string>();

    public TravelRogueCardData()
    {
    }
    public void EnsureEquipmentSources()
    {
        if (equipment == null) equipment = new List<TravelRogueEquipmentId>();
        if (equipmentSources == null) equipmentSources = new List<string>();
        while (equipmentSources.Count < equipment.Count)
            equipmentSources.Add(Guid.NewGuid().ToString("N"));
        while (equipmentSources.Count > equipment.Count)
            equipmentSources.RemoveAt(equipmentSources.Count - 1);
    }
    public TravelRoguePlantData Snapshot()
    {
        EnsureEquipmentSources();
        var snap = new TravelRoguePlantData
        {
            quality = quality,
            equipment = new List<TravelRogueEquipmentId>(equipment),
            equipmentSources = new List<string>(equipmentSources)
        };
        snap.RecordType(plant);
        return snap;
    }
}
