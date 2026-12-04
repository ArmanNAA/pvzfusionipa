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

public class Day1Strategy : BaseLevelStrategy
{
    public Day1Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)1;
    public override int GetMaxWave() => 8;
    public override PlantType GetBasePlant() => (PlantType)0;
    public override SceneType GetSceneType() => (SceneType)0;
    public override string GetLevelName() => "星辉白天：第1关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)0 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "梦境之始：种植10株豌豆射手" : (result == MissionResult.Second ? "融合专精：融合5个双发射手（需要一直存在在场地上，直到任务完成）" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "每局开始赠送一个基础植物" : (result == MissionResult.Second ? "每局开始的第一次融合，都会奖励50阳光" : "");
    public override void SetupBoard(Board board)
    {
        if (board != null) board.theSun = 1500;
    }
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.target = () =>
        {
            if (Lawnf.GetPlantCount((PlantType)0, board) >= 10) return MissionResult.First;
            if (Lawnf.GetPlantCount((PlantType)1030, board) >= 5) return MissionResult.Second;
            return MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
