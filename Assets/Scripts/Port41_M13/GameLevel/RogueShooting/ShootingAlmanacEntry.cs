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

namespace GameLevel.RogueShooting
{
    public sealed class ShootingAlmanacEntry
    {
        public ShootingAlmanacCategory Category { get; }
        public string Condition { get; }
        public string Description { get; }
        public string Group { get; }
        public string Id { get; }
        public Quality Quality { get; }
        public PlantType RelatedPlantType { get; }
        public bool ShowPlantBuffs { get; }
        public int Tier { get; }
        public string Title { get; }

        internal ShootingAlmanacEntry(string id, ShootingAlmanacCategory category, string title, string description, string condition, Quality quality, PlantType relatedPlantType, bool showPlantBuffs, string group, int tier)
        {
            Id = id ?? string.Empty;
            Category = category;
            Title = title ?? string.Empty;
            Description = description ?? string.Empty;
            Condition = condition ?? string.Empty;
            Quality = quality;
            RelatedPlantType = relatedPlantType;
            ShowPlantBuffs = showPlantBuffs;
            Group = group ?? string.Empty;
            Tier = tier;
        }
    }
}
