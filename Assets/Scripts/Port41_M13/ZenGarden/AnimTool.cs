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
    public class AnimTool : MonoBehaviour
    {
        public GardenPlant plant;
        public Action action;
        internal Action<GardenPlant, GardenToolType> applyCare;

        public AnimTool()
        {
        }
        private void BugSpray() => FinishCare(GardenToolType.BugSpray);
        private void Fertilze() => FinishCare(GardenToolType.Fertilizer);
        private void Phonograph() => FinishCare(GardenToolType.Phonograph);
        private void Water() => FinishCare(GardenToolType.WateringCan);

        private void PlayWaterSound()
        {
            GameAPP.PlaySound(3);
        }

        private void FinishCare(GardenToolType type)
        {
            action?.Invoke();
            if (plant != null)
            {
                if (applyCare != null) applyCare(plant, type);
                else ApplyCare(plant, type);
            }
            Destroy(gameObject);
        }

        internal static void ApplyCare(GardenPlant plant, GardenToolType type, Action onApplied = null)
        {
            if (type == GardenToolType.WateringCan) plant.Watered(type, onApplied);
            else if (type == GardenToolType.Fertilizer) plant.Fertized(type, onApplied);
            else plant.Develop(type, onApplied);
        }
    }
}
