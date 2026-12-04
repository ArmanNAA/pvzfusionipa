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

public abstract class BaseLevelStrategy : ILevelStrategy
{
    protected BaseLevelStrategy()
    {
    }
    public virtual AdvantureMission CreateMission(Board board)
    {
        return new AdvantureMission
        {
            board = board,
            level = GetLevel(),
            description = GetLevelTip()
        };
    }
    public virtual PlantType GetBasePlant()
    {
        return (PlantType)1;
    }
    public virtual List<PlantType> GetConveyPlants()
    {
        return new List<PlantType> { PlantType.Peashooter };
    }
    public virtual AdvantureLevel GetLevel()
    {
        return default(AdvantureLevel);
    }
    public virtual string GetLevelName()
    {
        return "BaseLevelStrategy";
    }
    public virtual string GetLevelTip()
    {
        return "";
    }
    public virtual int GetMaxWave()
    {
        return 20;
    }
    public virtual string GetMissionAwardDescription(MissionResult result)
    {
        return "";
    }
    public virtual string GetMissionDescription(MissionResult result)
    {
        return "";
    }
    public virtual List<PlantType> GetRandomPlantTypes()
    {
        var list = Lawnf.GetAllPlantTypes().Where(p => AdvantureConfig.CheckPlantUnlock(p)).ToList();
        if (list.Count == 0) list.Add(PlantType.Peashooter);
        return list;
    }
    public virtual List<ZombieType> GetRandomZombieTypes()
    {
        return new List<ZombieType>();
    }
    public virtual SceneType GetSceneType()
    {
        return SceneType.Day;
    }
    public virtual List<ZombieType> GetZombieTypes()
    {
        return new List<ZombieType> { ZombieType.NormalZombie };
    }
    public virtual void InitCard(InitBoard board)
    {
    }
    public virtual void OnBoardStart(Board board)
    {
    }
    public virtual void SetupBoard(Board board)
    {
    }
}
