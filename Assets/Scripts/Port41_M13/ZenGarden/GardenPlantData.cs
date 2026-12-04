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

namespace ZenGarden
{
    [Serializable]
    public class GardenPlantData
    {
        public int thePlantRow;
        public int thePlantColumn;
        public PlantType thePlantType;
        public int growStage;
        public int waterLevel;
        public int love;
        public int growthProgress;
        public long nextTime;
        public GardenToolType needTool;
        public int page;

        public GardenPlantData(int thePlantColumn, int thePlantRow, PlantType thePlantType, int page)
        {
            this.thePlantColumn = thePlantColumn;
            this.thePlantRow = thePlantRow;
            this.thePlantType = thePlantType;
            this.page = page;
            needTool = GardenToolType.WateringCan;
        }
        public GardenPlant CreatePlant(GardenUI manager)
        {
            var go = new GameObject($"GardenPlant_{thePlantType}_{thePlantColumn}_{thePlantRow}", typeof(GardenPlant));
            if (manager != null)
                go.transform.SetParent(manager.transform, false);
            var gp = go.GetComponent<GardenPlant>();
            gp.data = this;
            if (manager != null && manager.gardenPlants != null && !manager.gardenPlants.Contains(gp))
                manager.gardenPlants.Add(gp);
            return gp;
        }
    }
}
