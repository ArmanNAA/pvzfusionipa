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

public class SynergyManager : MonoBehaviour
{
    private static SynergyManager _instance;
    private readonly Dictionary<PlantType, List<SynergyType>> _plantSynergies = new Dictionary<PlantType, List<SynergyType>>();
    private readonly Dictionary<SynergyType, List<PlantType>> _activeSynergies = new Dictionary<SynergyType, List<PlantType>>();
    private readonly Dictionary<SynergyType, List<PlantType>> _allSynergies = new Dictionary<SynergyType, List<PlantType>>();

    public static SynergyManager Instance => _instance;

    public SynergyManager()
    {
    }
    private void AddPlantSynergy(PlantType plantType, SynergyType synergyType)
    {
        if (!_plantSynergies.TryGetValue(plantType, out var list))
            _plantSynergies[plantType] = list = new List<SynergyType>();
        if (!list.Contains(synergyType)) list.Add(synergyType);
        if (!_allSynergies.TryGetValue(synergyType, out var plist))
            _allSynergies[synergyType] = plist = new List<PlantType>();
        if (!plist.Contains(plantType)) plist.Add(plantType);
    }
    private void Awake()
    {
        _instance = this;
        InitializePlantSynergies();
    }

    private void OnDestroy()
    {
        if (ReferenceEquals(_instance, this)) _instance = null;
    }

    public void ClearAllSynergies()
    {
        if (_activeSynergies == null) return;
        foreach (var k in new List<SynergyType>(_activeSynergies.Keys))
        {
            if (_activeSynergies[k] != null) _activeSynergies[k].Clear();
        }
        _activeSynergies.Clear();
    }
    public List<SynergyType> GetActiveSynergies(bool all = false)
    {
        var result = new List<SynergyType>();
        foreach (var type in _activeSynergies.Keys)
        {
            if (TravelMgr.SynergysData.TryGetValue(type, out var data) && (all || data.GetData() != null))
                result.Add(type);
        }
        return result;
    }
    public List<PlantType> GetAllPlantsBySynergy(SynergyType synergyType)
    {
        return _allSynergies.TryGetValue(synergyType, out var list) ? new List<PlantType>(list) : new List<PlantType>();
    }
                    public List<SynergyType> GetAllSynergyTypes()
    {
        var result = new List<SynergyType>();
        foreach (SynergyType val in Enum.GetValues(typeof(SynergyType)))
        {
            if (!result.Contains(val)) result.Add(val);
        }
        if (result.Count == 0 && _allSynergies != null)
            result.AddRange(_allSynergies.Keys);
        return result;
    }
    public List<PlantType> GetPlantsBySynergy(SynergyType synergyType)
    {
        return _activeSynergies.TryGetValue(synergyType, out var list) ? new List<PlantType>(list) : new List<PlantType>();
    }
    public List<SynergyType> GetPlantSynergies(PlantType plantType)
    {
        return _plantSynergies.TryGetValue(plantType, out var list) ? new List<SynergyType>(list) : new List<SynergyType>();
    }
    public int GetSynergyLevel(SynergyType synergyType, int[] thresholds)
    {
        int cnt = GetSynergyPlantCount(synergyType);
        int lvl = 0;
        if (thresholds != null)
            for (int i = 0; i < thresholds.Length; i++)
                if (cnt >= thresholds[i]) lvl = i + 1;
        return lvl;
    }
    public int GetSynergyPlantCount(SynergyType synergyType)
    {
        return _activeSynergies.TryGetValue(synergyType, out var list) ? list.Count : 0;
    }
    private void InitializePlantSynergies()
    {
        _plantSynergies.Clear();
        AddPlantSynergy((PlantType)900, (SynergyType)2);
        AddPlantSynergy((PlantType)900, (SynergyType)18);
        AddPlantSynergy((PlantType)901, (SynergyType)1);
        AddPlantSynergy((PlantType)901, (SynergyType)9);
        AddPlantSynergy((PlantType)901, (SynergyType)8);
        AddPlantSynergy((PlantType)902, (SynergyType)3);
        AddPlantSynergy((PlantType)902, (SynergyType)9);
        AddPlantSynergy((PlantType)902, (SynergyType)17);
        AddPlantSynergy((PlantType)903, (SynergyType)1);
        AddPlantSynergy((PlantType)903, (SynergyType)12);
        AddPlantSynergy((PlantType)904, (SynergyType)2);
        AddPlantSynergy((PlantType)904, (SynergyType)15);
        AddPlantSynergy((PlantType)904, (SynergyType)13);
        AddPlantSynergy((PlantType)905, (SynergyType)1);
        AddPlantSynergy((PlantType)905, (SynergyType)11);
        AddPlantSynergy((PlantType)906, (SynergyType)3);
        AddPlantSynergy((PlantType)906, (SynergyType)14);
        AddPlantSynergy((PlantType)907, (SynergyType)1);
        AddPlantSynergy((PlantType)907, (SynergyType)9);
        AddPlantSynergy((PlantType)908, (SynergyType)2);
        AddPlantSynergy((PlantType)908, (SynergyType)15);
        AddPlantSynergy((PlantType)901, (SynergyType)8);
        AddPlantSynergy((PlantType)909, (SynergyType)7);
        AddPlantSynergy((PlantType)909, (SynergyType)10);
        AddPlantSynergy((PlantType)901, (SynergyType)8);
        AddPlantSynergy((PlantType)910, (SynergyType)2);
        AddPlantSynergy((PlantType)910, (SynergyType)15);
        AddPlantSynergy((PlantType)910, (SynergyType)9);
        AddPlantSynergy((PlantType)911, (SynergyType)4);
        AddPlantSynergy((PlantType)911, (SynergyType)10);
        AddPlantSynergy((PlantType)913, (SynergyType)3);
        AddPlantSynergy((PlantType)913, (SynergyType)12);
        AddPlantSynergy((PlantType)914, (SynergyType)5);
        AddPlantSynergy((PlantType)914, (SynergyType)16);
        AddPlantSynergy((PlantType)915, (SynergyType)5);
        AddPlantSynergy((PlantType)915, (SynergyType)15);
        AddPlantSynergy((PlantType)915, (SynergyType)9);
        AddPlantSynergy((PlantType)916, (SynergyType)5);
        AddPlantSynergy((PlantType)916, (SynergyType)11);
        AddPlantSynergy((PlantType)917, (SynergyType)2);
        AddPlantSynergy((PlantType)917, (SynergyType)18);
        AddPlantSynergy((PlantType)917, (SynergyType)9);
        AddPlantSynergy((PlantType)919, (SynergyType)3);
        AddPlantSynergy((PlantType)919, (SynergyType)17);
        AddPlantSynergy((PlantType)919, (SynergyType)13);
        AddPlantSynergy((PlantType)920, (SynergyType)7);
        AddPlantSynergy((PlantType)920, (SynergyType)10);
        AddPlantSynergy((PlantType)921, (SynergyType)1);
        AddPlantSynergy((PlantType)921, (SynergyType)16);
        AddPlantSynergy((PlantType)921, (SynergyType)12);
        AddPlantSynergy((PlantType)922, (SynergyType)4);
        AddPlantSynergy((PlantType)922, (SynergyType)10);
        AddPlantSynergy((PlantType)922, (SynergyType)9);
        AddPlantSynergy((PlantType)923, (SynergyType)5);
        AddPlantSynergy((PlantType)923, (SynergyType)11);
        AddPlantSynergy((PlantType)924, (SynergyType)2);
        AddPlantSynergy((PlantType)924, (SynergyType)10);
        AddPlantSynergy((PlantType)925, (SynergyType)1);
        AddPlantSynergy((PlantType)925, (SynergyType)12);
        AddPlantSynergy((PlantType)926, (SynergyType)3);
        AddPlantSynergy((PlantType)926, (SynergyType)8);
        AddPlantSynergy((PlantType)927, (SynergyType)1);
        AddPlantSynergy((PlantType)927, (SynergyType)8);
        AddPlantSynergy((PlantType)928, (SynergyType)2);
        AddPlantSynergy((PlantType)928, (SynergyType)18);
        AddPlantSynergy((PlantType)928, (SynergyType)9);
        AddPlantSynergy((PlantType)929, (SynergyType)2);
        AddPlantSynergy((PlantType)929, (SynergyType)11);
        AddPlantSynergy((PlantType)929, (SynergyType)8);
        AddPlantSynergy((PlantType)930, (SynergyType)2);
        AddPlantSynergy((PlantType)930, (SynergyType)9);
        AddPlantSynergy((PlantType)930, (SynergyType)8);
        AddPlantSynergy((PlantType)931, (SynergyType)3);
        AddPlantSynergy((PlantType)931, (SynergyType)14);
        AddPlantSynergy((PlantType)932, (SynergyType)3);
        AddPlantSynergy((PlantType)932, (SynergyType)11);
        AddPlantSynergy((PlantType)933, (SynergyType)4);
        AddPlantSynergy((PlantType)933, (SynergyType)15);
        AddPlantSynergy((PlantType)933, (SynergyType)13);
        AddPlantSynergy((PlantType)934, (SynergyType)7);
        AddPlantSynergy((PlantType)934, (SynergyType)11);
        AddPlantSynergy((PlantType)934, (SynergyType)8);
        AddPlantSynergy((PlantType)935, (SynergyType)3);
        AddPlantSynergy((PlantType)935, (SynergyType)10);
        AddPlantSynergy((PlantType)936, (SynergyType)5);
        AddPlantSynergy((PlantType)936, (SynergyType)11);
        AddPlantSynergy((PlantType)937, (SynergyType)5);
        AddPlantSynergy((PlantType)937, (SynergyType)4);
        AddPlantSynergy((PlantType)938, (SynergyType)2);
        AddPlantSynergy((PlantType)938, (SynergyType)18);
        AddPlantSynergy((PlantType)938, (SynergyType)11);
        AddPlantSynergy((PlantType)939, (SynergyType)1);
        AddPlantSynergy((PlantType)939, (SynergyType)9);
        AddPlantSynergy((PlantType)939, (SynergyType)8);
        AddPlantSynergy((PlantType)940, (SynergyType)5);
        AddPlantSynergy((PlantType)940, (SynergyType)17);
        AddPlantSynergy((PlantType)940, (SynergyType)16);
        AddPlantSynergy((PlantType)942, (SynergyType)4);
        AddPlantSynergy((PlantType)942, (SynergyType)10);
        AddPlantSynergy((PlantType)943, (SynergyType)7);
        AddPlantSynergy((PlantType)943, (SynergyType)9);
        AddPlantSynergy((PlantType)944, (SynergyType)4);
        AddPlantSynergy((PlantType)944, (SynergyType)10);
        AddPlantSynergy((PlantType)944, (SynergyType)9);
        AddPlantSynergy((PlantType)945, (SynergyType)7);
        AddPlantSynergy((PlantType)945, (SynergyType)12);
        AddPlantSynergy((PlantType)946, (SynergyType)1);
        AddPlantSynergy((PlantType)946, (SynergyType)13);
        AddPlantSynergy((PlantType)947, (SynergyType)6);
        AddPlantSynergy((PlantType)947, (SynergyType)15);
        AddPlantSynergy((PlantType)948, (SynergyType)4);
        AddPlantSynergy((PlantType)948, (SynergyType)17);
        AddPlantSynergy((PlantType)949, (SynergyType)4);
        AddPlantSynergy((PlantType)949, (SynergyType)15);
        AddPlantSynergy((PlantType)950, (SynergyType)11);
        AddPlantSynergy((PlantType)951, (SynergyType)1);
        AddPlantSynergy((PlantType)951, (SynergyType)12);
        AddPlantSynergy((PlantType)952, (SynergyType)5);
        AddPlantSynergy((PlantType)952, (SynergyType)16);
        AddPlantSynergy((PlantType)953, (SynergyType)5);
        AddPlantSynergy((PlantType)953, (SynergyType)9);
        AddPlantSynergy((PlantType)953, (SynergyType)17);
        AddPlantSynergy((PlantType)954, (SynergyType)1);
        AddPlantSynergy((PlantType)954, (SynergyType)11);
        AddPlantSynergy((PlantType)955, (SynergyType)7);
        AddPlantSynergy((PlantType)955, (SynergyType)8);
        AddPlantSynergy((PlantType)957, (SynergyType)7);
        AddPlantSynergy((PlantType)957, (SynergyType)15);
        AddPlantSynergy((PlantType)957, (SynergyType)8);
        AddPlantSynergy((PlantType)958, (SynergyType)17);
        AddPlantSynergy((PlantType)959, (SynergyType)1);
        AddPlantSynergy((PlantType)959, (SynergyType)9);
        AddPlantSynergy((PlantType)960, (SynergyType)4);
        AddPlantSynergy((PlantType)961, (SynergyType)4);
        AddPlantSynergy((PlantType)961, (SynergyType)10);
        AddPlantSynergy((PlantType)962, (SynergyType)3);
        AddPlantSynergy((PlantType)962, (SynergyType)17);
        AddPlantSynergy((PlantType)963, (SynergyType)1);
        AddPlantSynergy((PlantType)963, (SynergyType)11);
        AddPlantSynergy((PlantType)964, (SynergyType)5);
        AddPlantSynergy((PlantType)964, (SynergyType)15);
        AddPlantSynergy((PlantType)964, (SynergyType)9);
        AddPlantSynergy((PlantType)965, (SynergyType)3);
        AddPlantSynergy((PlantType)965, (SynergyType)9);
        AddPlantSynergy((PlantType)966, (SynergyType)5);
        AddPlantSynergy((PlantType)966, (SynergyType)9);
        AddPlantSynergy((PlantType)966, (SynergyType)8);
        AddPlantSynergy((PlantType)967, (SynergyType)4);
        AddPlantSynergy((PlantType)967, (SynergyType)10);
        AddPlantSynergy((PlantType)968, (SynergyType)3);
        AddPlantSynergy((PlantType)968, (SynergyType)17);
        AddPlantSynergy((PlantType)969, (SynergyType)3);
        AddPlantSynergy((PlantType)969, (SynergyType)17);
        AddPlantSynergy((PlantType)970, (SynergyType)3);
        AddPlantSynergy((PlantType)970, (SynergyType)14);
        AddPlantSynergy((PlantType)971, (SynergyType)1);
        AddPlantSynergy((PlantType)971, (SynergyType)9);
        AddPlantSynergy((PlantType)972, (SynergyType)2);
        AddPlantSynergy((PlantType)972, (SynergyType)9);
        AddPlantSynergy((PlantType)972, (SynergyType)8);
        AddPlantSynergy((PlantType)973, (SynergyType)4);
        AddPlantSynergy((PlantType)973, (SynergyType)16);
        AddPlantSynergy((PlantType)974, (SynergyType)4);
        AddPlantSynergy((PlantType)974, (SynergyType)10);
        AddPlantSynergy((PlantType)974, (SynergyType)11);
        AddPlantSynergy((PlantType)975, (SynergyType)4);
        AddPlantSynergy((PlantType)975, (SynergyType)15);
        AddPlantSynergy((PlantType)976, (SynergyType)4);
        AddPlantSynergy((PlantType)976, (SynergyType)10);
        AddPlantSynergy((PlantType)977, (SynergyType)3);
        AddPlantSynergy((PlantType)977, (SynergyType)12);
    }
    public bool IsSynergyActive(SynergyType synergyType, out List<PlantType> plants)
    {
        if (_activeSynergies.TryGetValue(synergyType, out var list) && list != null && list.Count > 0)
        {
            plants = new List<PlantType>(list);
            return true;
        }
        plants = new List<PlantType>();
        return false;
    }
    public void UpdateActiveSynergies(List<PlantType> currentPlants)
    {
        _activeSynergies.Clear();
        if (currentPlants == null) return;
        foreach (var p in currentPlants)
        {
            if (!_plantSynergies.TryGetValue(p, out var synList)) continue;
            foreach (var syn in synList)
            {
                if (!_activeSynergies.TryGetValue(syn, out var plist))
                    _activeSynergies[syn] = plist = new List<PlantType>();
                if (!plist.Contains(p)) plist.Add(p);
            }
        }
    }
}
