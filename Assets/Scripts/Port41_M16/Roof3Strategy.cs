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

public class Roof3Strategy : BaseLevelStrategy
{
    public Roof3Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)51;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)28;
    public override SceneType GetSceneType() => (SceneType)4;
    public override string GetLevelName() => "星辉屋顶：第3关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)4, (ZombieType)9, (ZombieType)77, (ZombieType)31 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "黄油大师：使用黄油定身50次僵尸" : (result == MissionResult.Second ? "弹射研究：提交5个玉米卷投手" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "黄油定身时间延长20%" : (result == MissionResult.Second ? "玉米卷的弹射次数+4" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.target = () => mission.Count >= 50 ? MissionResult.First : MissionResult.Nothing;
        AdvantureConfig.SubmitPlantConfig(mission, (PlantType)1113, 5, MissionResult.Second);
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
