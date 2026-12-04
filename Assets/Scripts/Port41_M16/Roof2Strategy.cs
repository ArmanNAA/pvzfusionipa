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

public class Roof2Strategy : BaseLevelStrategy
{
    public Roof2Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)50;
    public override PlantType GetBasePlant() => (PlantType)26;
    public override SceneType GetSceneType() => (SceneType)4;
    public override string GetLevelName() => "星辉屋顶：第2关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)4, (ZombieType)9, (ZombieType)28, (ZombieType)33 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "极速备战：在第一波僵尸到达前种植10株植物（花盆除外）" : (result == MissionResult.Second ? "无限花盆：在场上种植40个花盆" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "在第一波僵尸到达前，卡牌冷却速度提高20%" : (result == MissionResult.Second ? "种植花盆不再消耗阳光" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.target = () =>
        {
            if (board != null && board.theWave == 0
                && Lawnf.GetAllPlants(board).Where(p => p != null && !p.isPot).ToList().Count >= 10)
                return MissionResult.First;
            return Lawnf.GetAllPlants(board).Where(p => p != null && p.isPot).ToList().Count >= 40
                ? MissionResult.Second : MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
