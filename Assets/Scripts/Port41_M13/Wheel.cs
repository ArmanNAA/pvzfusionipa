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

public class Wheel : InGameTool
{
    public RectTransform plantAxis;
    public PlantType thePlantType = PlantType.Nothing;
    private GameObject plant;
    private SavePlantData savedData;
    private float normalCooldown;

    public Wheel()
    {
        fullCD = 10f;
    }

    protected override void Start()
    {
        normalCooldown = fullCD;
        if (avaliable && CD >= fullCD) CD = 0f;
        base.Start();
    }

    protected override void OnUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        base.OnUpdate();
        if (isPickUp || (int)thePlantType >= 0)
            transform.Rotate(0f, 0f, -90f * Time.deltaTime);
    }
    private static bool CanPickUp(Plant plant) =>
        plant != null && plant.thePlantHealth > 0 && !plant.dieMeansLose
        && plant.thePlantType != 1151 && !(plant is Plantwalker);

    public override void Use(Mouse mouse)
    {
        if (mouse != null && mouse.theItemOnMouse == gameObject) mouse.ClearItemOnMouse();
        PutDown();
        var lawn = Board.Instance;
        if (mouse == null || lawn == null) return;
        int col = mouse.theMouseColumn;
        int row = mouse.theMouseRow;
        if ((int)thePlantType < 0)
        {
            var existing = mouse.GetPlantsOnMouse()?.FirstOrDefault(CanPickUp);
            if (existing == null && col >= 0 && row >= 0)
                existing = Lawnf.Get1x1Plants(col, row).FirstOrDefault(CanPickUp);
            if (existing == null) return;
            thePlantType = (PlantType)existing.thePlantType;
            savedData = new SavePlantData(existing);
            existing.Die((int)DieReason.Wheel);
            if (plant != null) Destroy(plant);
            if (CreatePlant.Instance != null)
            {
                Transform axis = plantAxis != null ? plantAxis : transform;
                plant = CreatePlant.Instance.CreatePlantPreview((int)thePlantType);
                if (plant != null)
                {
                    plant.transform.SetParent(axis, false);
                    plant.transform.localPosition = Vector3.zero;
                    plant.transform.localScale = Vector3.one * 0.65f;
                }
            }
            GameAPP.PlaySound(23);
            return;
        }
        var creator = lawn.createPlant;
        int seedType = (int)thePlantType;
        // Relocation must honor terrain, occupancy and blockers just like normal placement.
        if (creator != null && col >= 0 && row >= 0 && creator.CheckBox(col, row, seedType, allowSpecialSeed: true))
        {
            var created = creator.SetPlant(col, row, seedType, allowSpecialSeed: true);
            if (created != null)
            {
                if (created.TryGetComponent<Plant>(out var p) && p.thePlantType == seedType && savedData != null)
                {
                    savedData.thePlantColumn = col;
                    savedData.thePlantRow = row;
                    savedData.LoadData(p);
                }
                if (plant != null)
                {
                    Destroy(plant);
                    plant = null;
                }
                savedData = null;
                thePlantType = PlantType.Nothing;
                GameAPP.PlaySound(23);
                fullCD = Lawnf.TravelAdvanced(AdvBuff.Tool_手拖车) ? 3f : normalCooldown;
                CD = ResolveCooldown(fullCD);
                avaliable = CD <= 0f;
                UpdateCDMask();
            }
        }
    }
}

public partial class Plant
{
    public bool dieMeansLose;
}
