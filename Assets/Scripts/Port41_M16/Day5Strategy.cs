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

public class Day5Strategy : BaseLevelStrategy
{
    public Day5Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)5;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)4;
    public override SceneType GetSceneType() => (SceneType)0;
    public override string GetLevelName() => "星辉白天：第5关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)104 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "绝对低矮：第10波（第一大波僵尸）时，场上全部都是低矮植物" : (result == MissionResult.Second ? "炸土豆：提交16个土豆雷" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "种植低矮植物时返还5点阳光" : (result == MissionResult.Second ? "土豆雷出土时间大幅降低" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.target = () =>
        {
            if (board != null && board.theWave == 10)
            {
                var plants = Lawnf.GetAllPlants(board);
                if (plants.Count > 0 && plants.All(p => p != null && p.isShort))
                    return MissionResult.First;
            }
            return MissionResult.Nothing;
        };
        AdvantureConfig.SubmitPlantConfig(mission, (PlantType)4, 16, MissionResult.Second);
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
