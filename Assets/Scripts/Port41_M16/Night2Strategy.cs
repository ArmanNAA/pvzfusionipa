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

public class Night2Strategy : BaseLevelStrategy
{
    public Night2Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)14;
    public override int GetMaxWave() => 10;
    public override PlantType GetBasePlant() => (PlantType)7;
    public override SceneType GetSceneType() => (SceneType)1;
    public override string GetLevelName() => "星辉黑夜：第2关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)8 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "后勤补给：不在第5列及以右放置植物（从左到右开始一共10列）" : (result == MissionResult.Second ? "墓碑克星：使用墓碑吞噬者消灭15个墓碑（通过支线1获取植物）（需要开启难度3及以上）" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "第一波僵尸到达的时间延后5秒" : (result == MissionResult.Second ? "额外的墓碑数量减半" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };
        mission.endResult = MissionResult.First;

        mission.target = () =>
        {
            if (Lawnf.GetAllPlants(board).FirstOrDefault(p => p != null && p.thePlantColumn > 3) != null)
                mission.endResult = MissionResult.Nothing;
            return mission.Count >= 15 ? MissionResult.Second : MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
