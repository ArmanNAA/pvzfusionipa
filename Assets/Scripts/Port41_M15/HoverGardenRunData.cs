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
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using UI;

[Serializable]
public class HoverGardenRunData
{
    public string runId;
    public int randomSeed;
    public int productionRolls;
    public HoverGardenPhase phase;
    public float elapsed;
    public int wave;
    public int sunQuality;
    public int nurseryQuality;
    public int health;
    public int emergencies;
    public float totalSun;
    public float spentSun;
    public float manualWork;
    public float automaticWork;
    public float emergencyDelay;
    public int researchPoints;
    public int[] researchLevels;
    public float[] toolCooldowns;
    public List<int> paidWaves = new List<int>();
    public List<int> usedMowers = new List<int>();
    public List<HoverGardenCardData> seeds = new List<HoverGardenCardData>();
    public List<HoverGardenCardData> inventory = new List<HoverGardenCardData>();
    public List<PlantType> plantBlacklist = new List<PlantType>();
    public List<HoverGardenPotData> pots = new List<HoverGardenPotData>();
    public List<HoverGardenToolData> tools = new List<HoverGardenToolData>();
    public List<HoverGardenSunData> sunDrops = new List<HoverGardenSunData>();
    public List<HoverGardenSpawnData> pendingSpawns = new List<HoverGardenSpawnData>();
    public List<SavePlantData> plants = new List<SavePlantData>();

    public HoverGardenRunData()
    {
    }

    internal void Normalize()
    {
        researchLevels ??= Array.Empty<int>();
        toolCooldowns ??= Array.Empty<float>();
        paidWaves ??= new List<int>();
        usedMowers ??= new List<int>();
        seeds ??= new List<HoverGardenCardData>();
        inventory ??= new List<HoverGardenCardData>();
        plantBlacklist ??= new List<PlantType>();
        pots ??= new List<HoverGardenPotData>();
        tools ??= new List<HoverGardenToolData>();
        sunDrops ??= new List<HoverGardenSunData>();
        pendingSpawns ??= new List<HoverGardenSpawnData>();
        plants ??= new List<SavePlantData>();
    }
}
