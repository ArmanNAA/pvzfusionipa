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
public class SavePlantData
{
    public SavePlantData()
    {
    }
    public string attachedFlyJson;
    public string longDoomSavedBalls;
    [SerializeReference]
    public TravelRoguePlantData travelRoguePlant;
    [SerializeReference]
    public HoverGardenPlantData hoverGardenPlant;
    public int travelRogueShieldHealth;
    public float travelRogueEquipmentAura;
    public int thePlantColumn;
    public int thePlantRow;
    public PlantType thePlantType;
    public int thePlantHealth;
    public PlantType theLilyType;
    public int thePlantStage;
    public int theAttributeCount;
    public int theLevel;
    public bool imitatless;
    public bool diemeanlose;
    public bool uncrashable;
    public bool starUp;
    public Towards towards;
    public TowerUpgradeType upgradeType;
    [SerializeReference]
    public List<object> objects = new List<object>();

    public SavePlantData(Plant plant)
    {
        if (plant == null) return;
        thePlantColumn = plant.thePlantColumn;
        thePlantRow = plant.thePlantRow;
        thePlantType = (PlantType)plant.thePlantType;
        thePlantHealth = plant.thePlantHealth;
        theLevel = plant.GetLevel();
        if (plant is LongDoomCaltrop caltrop)
        {
            caltrop.BeforeSerialized(this);
            // JsonUtility cannot round-trip a string through a managed reference.
            longDoomSavedBalls = objects.OfType<string>().FirstOrDefault();
            if (longDoomSavedBalls != null) objects.Remove(longDoomSavedBalls);
        }
        if (plant is ThreeHypnoShroom)
            theAttributeCount = plant.GetAttributeCount();
        if (plant is ThreeSeaShroom seaShroom)
            thePlantStage = seaShroom.GrowthStage;
        if (plant.TryGetComponent<HoverGardenPlant>(out var hover))
            hoverGardenPlant = hover.Data?.Copy();
        if (plant.TryGetComponent<TravelRoguePlant>(out var travel))
            travelRoguePlant = travel.data?.Copy();
        if (plant is TowerPlant tower)
        {
            towards = tower.towards;
            upgradeType = tower.upgradeType;
        }
    }
    public void LoadData(Plant plant)
    {
        if (plant == null) return;
        plant.thePlantColumn = thePlantColumn;
        plant.thePlantRow = thePlantRow;
        plant.thePlantType = (int)thePlantType;
        if (hoverGardenPlant != null)
            HoverGardenPlant.Apply(plant, hoverGardenPlant);
        if (travelRoguePlant != null)
            TravelRoguePlant.Apply(plant, travelRoguePlant);
        if (theLevel > plant.GetLevel()) plant.Upgrade(theLevel, true);
        if (plant is LongDoomCaltrop caltrop)
        {
            if (!string.IsNullOrEmpty(longDoomSavedBalls))
            {
                objects ??= new List<object>();
                objects.Add(longDoomSavedBalls);
                try { caltrop.AfterDeserialized(this); }
                finally { objects.Remove(longDoomSavedBalls); }
            }
            else caltrop.AfterDeserialized(this);
        }
        if (plant is ThreeHypnoShroom hypno)
        {
            hypno.SetAttributeCount(Mathf.Clamp(theAttributeCount, 0, hypno.heads?.Length ?? 0));
        }
        if (plant is ThreeSeaShroom seaShroom)
            seaShroom.RestoreGrowthStage(thePlantStage);
        if (plant is TowerPlant tower)
        {
            tower.SetTowards(towards);
            if (tower.upgradeType == TowerUpgradeType.Default && upgradeType != TowerUpgradeType.Default)
                tower.Upgrade(TowerUpgradeType.Upgraded);
            if (tower.upgradeType == TowerUpgradeType.Upgraded
                && (upgradeType == TowerUpgradeType.BranchA || upgradeType == TowerUpgradeType.BranchB))
                tower.Upgrade(upgradeType);
        }
        if (thePlantHealth > 0)
            plant.thePlantHealth = hoverGardenPlant != null ? Mathf.Min(thePlantHealth, plant.thePlantMaxHealth) : thePlantHealth;
    }
    public Plant SetPlant()
    {
        if (CreatePlant.Instance == null) return null;
        var go = CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, (int)thePlantType, null, default(Vector2), true);
        if (go != null && go.TryGetComponent<Plant>(out var p))
        {
            LoadData(p);
            return p;
        }
        return null;
    }
}
