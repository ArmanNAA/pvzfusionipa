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

public class ExploreGrid : MonoBehaviour, IPointerDownHandler, IEventSystemHandler
{
    public List<PrePlantData> plantData = new List<PrePlantData>();
    public List<Image> images = new List<Image>();
    public Vector2Int box;
    public ExploreMakeMenu menu;

    public ExploreGrid()
    {
    }
    public virtual void OnPointerDown(PointerEventData eventData)
    {
        if (!isActiveAndEnabled || eventData == null || !UIModalInput.CanReceive(this)) return;
        SetBox();
        if (menu == null) return;
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            plantData?.Clear();
            UpdateImages();
        }
        else if (eventData.button == PointerEventData.InputButton.Left)
        {
            var selected = menu.selectedPlantType;
            int placed = plantData?.FindIndex(plant => plant != null && plant.thePlantType == selected) ?? -1;
            if (placed >= 0)
            {
                plantData.RemoveAt(placed);
                UpdateImages();
            }
            else SetPlant(selected);
        }
    }
    public void SetBox()
    {
        if (menu == null) menu = GetComponentInParent<ExploreMakeMenu>();
    }
    public void SetPlant(PlantType thePlantType)
    {
        plantData ??= new List<PrePlantData>();
        if (thePlantType == PlantType.Nothing)
        {
            plantData.Clear();
        }
        else
        {
            var entry = new PrePlantData { thePlantType = thePlantType, theColumn = box.x, theRow = box.y };
            if (plantData.Count >= 4) return;
            plantData.Add(entry);
        }
        UpdateImages();
        GameAPP.PlaySound(26);
    }
    private void Start()
    {
        SetBox();
        UpdateImages();
    }
    private void UpdateImages() => ExploreMakeMenu.RefreshGridPortraits(this);
}
