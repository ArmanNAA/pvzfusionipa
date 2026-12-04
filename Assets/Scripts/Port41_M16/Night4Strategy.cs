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

public class Night4Strategy : BaseLevelStrategy
{
    public Night4Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)16;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)9;
    public override SceneType GetSceneType() => (SceneType)1;
    public override string GetLevelName() => "星辉黑夜：第4关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)2, (ZombieType)4, (ZombieType)6 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "前线作战：不在第3列及以左放置植物（从左到右开始一共10列）" : (result == MissionResult.Second ? "物美价廉：提交10个胆小菇" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "每一波僵尸的自然刷新间隔增加5秒" : (result == MissionResult.Second ? "蘑菇在黑夜时冷却降低10%，在白天时价格降低10" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };
        mission.endResult = MissionResult.First;

        mission.target = () =>
        {
            if (Lawnf.GetAllPlants(board).FirstOrDefault(p => p != null && p.thePlantColumn < 3) != null)
                mission.endResult = MissionResult.Nothing;
            return MissionResult.Nothing;
        };
        AdvantureConfig.SubmitPlantConfig(mission, (PlantType)9, 10, MissionResult.Second);
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
