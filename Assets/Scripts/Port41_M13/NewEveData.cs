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

public class NewEveData
{
    public int round;
    public int selectedRow;
    public List<int> points = new List<int>();
    public List<int> recoverTimes = new List<int>();
    public List<float> longDamageAdder = new List<float>();
    public List<List<EveBuff>> eveBuffs = new List<List<EveBuff>>();
    public List<EveZombieBuff> zombieBuffs = new List<EveZombieBuff>();
    [SerializeField]
    private List<EveBuff> buff1 = new List<EveBuff>();
    [SerializeField]
    private List<EveBuff> buff2 = new List<EveBuff>();
    [SerializeField]
    private List<EveBuff> buff3 = new List<EveBuff>();
    [SerializeField]
    private List<EveBuff> buff4 = new List<EveBuff>();
    [SerializeField]
    private List<EveBuff> buff5 = new List<EveBuff>();

    public NewEveData()
    {
    }
    public bool CheckBuff(EveBuff eveBuff, int row)
    {
        var list = row >= 0 && row < eveBuffs.Count ? eveBuffs[row] : null;
        if (list != null && list.Contains(eveBuff)) return true;
        if (row == 0) return buff1.Contains(eveBuff);
        if (row == 1) return buff2.Contains(eveBuff);
        if (row == 2) return buff3.Contains(eveBuff);
        if (row == 3) return buff4.Contains(eveBuff);
        if (row == 4) return buff5.Contains(eveBuff);
        return false;
    }
    public void GetBuff(EveBuff eveBuff, int row)
    {
        while (eveBuffs.Count <= row && row >= 0) eveBuffs.Add(new List<EveBuff>());
        if (row >= 0 && row < eveBuffs.Count && !eveBuffs[row].Contains(eveBuff))
            eveBuffs[row].Add(eveBuff);
        if (row == 0 && !buff1.Contains(eveBuff)) buff1.Add(eveBuff);
        else if (row == 1 && !buff2.Contains(eveBuff)) buff2.Add(eveBuff);
        else if (row == 2 && !buff3.Contains(eveBuff)) buff3.Add(eveBuff);
        else if (row == 3 && !buff4.Contains(eveBuff)) buff4.Add(eveBuff);
        else if (row == 4 && !buff5.Contains(eveBuff)) buff5.Add(eveBuff);
    }
    public void GetPoint(int row, int point)
    {
        if (row < 0) return;
        while (points.Count <= row) points.Add(0);
        points[row] += point;
    }
}
