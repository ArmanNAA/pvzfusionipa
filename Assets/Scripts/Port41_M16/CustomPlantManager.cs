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
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine.U2D;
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
using AutoChess;
using RhythmGame;
using RhythmGameEditor;
using VarietyFX;
using PVPScaryPot;
using HuaLun;
using UI;

public class CustomPlantManager : MonoBehaviour
{
    private static bool _initialized;
    public static List<CustomPlant> plants;
    public static CustomPlantManager Instance;
    public PlantType thePlantType;
    public readonly int maxAbility;
    public TextMeshProUGUI abilityText;
    public TMP_InputField attackDamage;
    public TMP_InputField attackInterval;
    public TMP_InputField theHealthText;
    public TMP_InputField theCD;
    public TMP_InputField theSun;

    public CustomPlantManager()
    {
    }
    private void Awake()
    {
        Instance = this;
        InitPlants();
    }
    private int CalculateAbility()
    {
        int dmg = 20, hp = 300, cost = 100;
        float iv = 1.5f, cd = 7.5f;
        if (attackDamage != null && int.TryParse(attackDamage.text, out var d)) dmg = Mathf.Clamp(d, 0, 10000);
        if (attackInterval != null && float.TryParse(attackInterval.text, out var a)) iv = Mathf.Clamp(a, 0.3f, 30f);
        if (theHealthText != null && int.TryParse(theHealthText.text, out var h)) hp = Mathf.Clamp(h, 10, 50000);
        if (theCD != null && float.TryParse(theCD.text, out var c)) cd = Mathf.Clamp(c, 0.5f, 60f);
        if (theSun != null && int.TryParse(theSun.text, out var s)) cost = Mathf.Clamp(s, 0, 2000);
        float score = (dmg / Mathf.Max(0.3f, iv)) * 0.4f + (hp / 300f) * 15f - cost * 0.05f - cd * 0.5f;
        return Mathf.Clamp(Mathf.RoundToInt(score), 0, 100);
    }
    public bool CheckSave()
    {
        return System.IO.File.Exists(GetPath());
    }
    public static SavedCustomPlantData GetData()
    {
        string path = GetPath();
        if (!System.IO.File.Exists(path)) return new SavedCustomPlantData();
        try
        {
            string json = System.IO.File.ReadAllText(path);
            return JsonUtility.FromJson<SavedCustomPlantData>(json) ?? new SavedCustomPlantData();
        }
        catch (Exception)
        {
            return new SavedCustomPlantData();
        }
    }
    private static string GetPath()
    {
        return System.IO.Path.Combine(SaveInfo.GetDataPath(), "CustomPlantData.json");
    }
    public static CustomPlant GetPlantData(PlantType thePlantType)
    {
        InitPlants();
        if (plants == null) return null;
        foreach (var p in plants)
            if (p != null && p.thePlantType == thePlantType) return p;
        return null;
    }
    public static void InitPlants()
    {
        if (_initialized && plants != null) return;
        _initialized = true;
        var saved = GetData();
        plants = saved?.customPlants ?? new List<CustomPlant>();
    }
    public static void SaveData(CustomPlant plant)
    {
        if (plant == null) return;
        InitPlants();
        var data = GetData();
        data.customPlants.RemoveAll(p => p == null || p.thePlantType == plant.thePlantType);
        data.customPlants.Add(plant);
        plants = data.customPlants;
        string path = GetPath();
        string dir = System.IO.Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
        System.IO.File.WriteAllText(path, JsonUtility.ToJson(data, true));
    }
    public static bool SetCustomCard(CardUI card)
    {
        if (card == null) return false;
        var cp = GetPlantData((PlantType)card.theSeedType);
        if (cp == null) return false;
        if (cp.theSun >= 0) card.theSeedCost = cp.theSun;
        if (cp.theCD > 0f) card.fullCD = cp.theCD;
        return true;
    }
    public static bool SetCustomPlant(Plant plant)
    {
        if (plant == null) return false;
        var cp = GetPlantData((PlantType)plant.thePlantType);
        if (cp == null) return false;
        if (cp.theHealth > 0)
        {
            plant.thePlantMaxHealth = cp.theHealth;
            plant.thePlantHealth = cp.theHealth;
        }
        if (cp.theAttackInterval > 0f)
            plant.thePlantAttackInterval = cp.theAttackInterval;
        if (cp.theAttackDamage > 0)
            plant.GetExtraState().baseAttackDamageOverride = cp.theAttackDamage;
        return true;
    }
    private void Update()
    {
        if (abilityText != null)
            abilityText.text = string.Format("当前能力值：{0}/100", CalculateAbility());
    }
}
