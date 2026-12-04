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
public class TravelRoguePlantMaterial
{
    public List<PlantType> path = new List<PlantType>();
    public int quality;
    public List<TravelRogueEquipmentId> equipment = new List<TravelRogueEquipmentId>();
    public List<string> equipmentSources = new List<string>();
    public List<string> ultimateSources = new List<string>();

    public TravelRoguePlantMaterial()
    {
    }
    public TravelRoguePlantMaterial Copy()
    {
        return new TravelRoguePlantMaterial
        {
            quality = quality,
            path = path != null ? new List<PlantType>(path) : new List<PlantType>(),
            equipment = equipment != null ? new List<TravelRogueEquipmentId>(equipment) : new List<TravelRogueEquipmentId>(),
            equipmentSources = equipmentSources != null ? new List<string>(equipmentSources) : new List<string>(),
            ultimateSources = ultimateSources != null ? new List<string>(ultimateSources) : new List<string>()
        };
    }
    public int EquipmentDifferences(TravelRoguePlantData snapshot)
    {
        if (snapshot == null) return 0;
        var a = equipment ?? new List<TravelRogueEquipmentId>();
        var b = snapshot.equipment ?? new List<TravelRogueEquipmentId>();
        int diffs = Mathf.Abs(a.Count - b.Count);
        int n = Mathf.Min(a.Count, b.Count);
        for (int i = 0; i < n; i++)
            if (a[i] != b[i]) diffs++;
        return diffs;
    }
    public bool SameSnapshot(TravelRoguePlantData snapshot)
    {
        if (snapshot == null) return false;
        return quality == snapshot.quality && EquipmentDifferences(snapshot) == 0;
    }
    public int SynchronizationUnits(TravelRoguePlantData snapshot, int plantQuality)
    {
        if (snapshot == null || SameSnapshot(snapshot)) return 0;
        int qDiff = Mathf.Max(0, snapshot.quality - Mathf.Max(quality, plantQuality));
        return Mathf.Max(1, qDiff + EquipmentDifferences(snapshot));
    }
    public void UpdateSnapshot(TravelRoguePlantData snapshot)
    {
        if (snapshot == null) return;
        quality = snapshot.quality;
        equipment = snapshot.equipment != null ? new List<TravelRogueEquipmentId>(snapshot.equipment) : new List<TravelRogueEquipmentId>();
        equipmentSources = snapshot.equipmentSources != null ? new List<string>(snapshot.equipmentSources) : new List<string>();
        ultimateSources = snapshot.ultimateSources != null ? new List<string>(snapshot.ultimateSources) : new List<string>();
    }
}
