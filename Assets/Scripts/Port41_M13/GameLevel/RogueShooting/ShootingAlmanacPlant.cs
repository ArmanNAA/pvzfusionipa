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
    public sealed class ShootingAlmanacPlant
    {
        public IReadOnlyList<ShootingAlmanacBuff> Buffs { get; }
        public bool IsTerminal { get; }
        public string Name { get; }
        public PlantType PlantType { get; }
        public string PortraitResourcePath { get; }
        public string Role { get; }

        internal ShootingAlmanacPlant(PlantType plantType, string name, string role, bool isTerminal, List<ShootingAlmanacBuff> buffs)
            : this(plantType, name, role, isTerminal, buffs, string.Empty)
        {
        }
        internal ShootingAlmanacPlant(PlantType plantType, string name, string role, bool isTerminal, List<ShootingAlmanacBuff> buffs, string portraitResourcePath)
        {
            PlantType = plantType;
            Name = name ?? string.Empty;
            Role = role ?? string.Empty;
            IsTerminal = isTerminal;
            Buffs = buffs != null ? (IReadOnlyList<ShootingAlmanacBuff>)buffs : Array.Empty<ShootingAlmanacBuff>();
            PortraitResourcePath = portraitResourcePath ?? string.Empty;
        }
    }
}
