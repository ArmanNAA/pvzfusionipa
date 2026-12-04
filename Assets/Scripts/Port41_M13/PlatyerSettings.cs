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

public class PlatyerSettings
{
    public int advLevel;
    public int advZhouMu;
    public int newAdvArrivedLevel;
    public int advanture2Level;
    public int playerShootingArrivedLevel;
    public int towerLevel;
    public long theMoneyCount;
    public bool[] advLevelCompleted;
    public bool[] clgLevelCompleted;
    public bool[] IZLevelCompleted;
    public bool[] survivalLevelCompleted;
    public List<int> tutorLevelCompleted = new List<int>();
    public List<int> skinLevelCompleted = new List<int>();
    public List<int> customCompleted = new List<int>();
    public List<string> nameLevelCompleted = new List<string>();
    public List<PlantType> randomPlantInZhouMu = new List<PlantType>();
    public List<PlantType> bannedInPVPScaryPot = new List<PlantType>();
    public List<ZombieType> bannedInPVPScaryPot_zombie = new List<ZombieType>();
    public List<PlantSkinData> plantSkinData = new List<PlantSkinData>();
    public GodData godData;
    public TreasureSaveData treasureSaveData;
    public AdvantureData advantureData;
    public GameConfig config;

    public PlatyerSettings()
    {
    }
}
