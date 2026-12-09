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
public class GameConfig : ISerializationCallbackReceiver
{
    public int difficulty;
    public float gameSpeed;
    public float cameraSize;
    public float hudScale;
    public float canvasMatch;
    public float snapassqutch;
    public float gameMusicVolume;
    public float gameSoundVolume;
    public bool strongUltiZombieInRandom;
    public bool leaderInRandom;
    public bool levelZombieInRandom;
    public bool enableBossHealthSlider;
    public bool autoEnterGame;
    public bool easyTravel;
    public bool shootingWithoutGlove;
    public bool disablelevelTutor;
    public bool wheatColor;
    public bool disablePreSelectInAdv;
    public bool distablexplodeFlash;
    public bool disableSolarStarEffect;
    public bool debug;
    public bool disableMenuAnim;
    public bool ra2Sound;
    public bool realEndless;
    public bool disableBoardStatistics;
    public bool disableHealthToData;
    public bool showBulletDamage;
    public bool disableScreenShake;
    public bool damagePop;
    public RogueShootingData shootingData;
    public PlayerSettings rhythmSettings;
    public LevelComplete levelComplete;
    public List<SavedCardGroup> savedCardGroups = new List<SavedCardGroup>();
    public UIConfig UIConfig;
    public AbyssData abyssData;
    public BLiveConfig liveConfig;
    [SerializeField]
    private List<PlantType> meetPlants = new List<PlantType>();
    public HashSet<PlantType> meetPlant_runTime;
    [SerializeField]
    private List<TravelAdvanture> travelLevelCompleted = new List<TravelAdvanture>();
    public HashSet<TravelAdvanture> travelLevelCompleted_runTime;

    public GameConfig()
    {
        EnsureDefaults();
    }
    public void EnsureDefaults()
    {
        if (shootingData == null) shootingData = new RogueShootingData();
        if (rhythmSettings == null) rhythmSettings = new PlayerSettings();
        if (levelComplete == null) levelComplete = new LevelComplete();
        if (savedCardGroups == null) savedCardGroups = new List<SavedCardGroup>();
        if (UIConfig == null) UIConfig = new UIConfig();
        if (abyssData == null) abyssData = new AbyssData();
        if (liveConfig == null) liveConfig = new BLiveConfig();
        if (meetPlants == null) meetPlants = new List<PlantType>();
        if (meetPlant_runTime == null) meetPlant_runTime = new HashSet<PlantType>(meetPlants);
        if (travelLevelCompleted == null) travelLevelCompleted = new List<TravelAdvanture>();
        if (travelLevelCompleted_runTime == null) travelLevelCompleted_runTime = new HashSet<TravelAdvanture>(travelLevelCompleted);
    }
    public virtual void OnAfterDeserialize()
    {
        EnsureDefaults();
        meetPlant_runTime = new HashSet<PlantType>(meetPlants);
        travelLevelCompleted_runTime = new HashSet<TravelAdvanture>(travelLevelCompleted);
    }
    public virtual void OnBeforeSerialize()
    {
        if (meetPlant_runTime != null) meetPlants = new List<PlantType>(meetPlant_runTime);
        if (travelLevelCompleted_runTime != null) travelLevelCompleted = new List<TravelAdvanture>(travelLevelCompleted_runTime);
    }
}
