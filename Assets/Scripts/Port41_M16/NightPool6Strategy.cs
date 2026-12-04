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

public class NightPool6Strategy : BaseLevelStrategy
{
    public NightPool6Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)42;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)21;
    public override SceneType GetSceneType() => (SceneType)3;
    public override string GetLevelName() => "星辉迷雾：第6关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)2, (ZombieType)4, (ZombieType)15, (ZombieType)30 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "爆炸保护：小丑王爆炸次数不能超过1次" : (result == MissionResult.Second ? "保护IV：提交6个原版南瓜头" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "小丑爆炸伤害降低至5000，且不再伤害南瓜里的植物" : (result == MissionResult.Second ? "南瓜植物获得30%伤害减免" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };
        mission.endResult = MissionResult.First;

        mission.target = () =>
        {
            if (mission.Count > 1) mission.endResult = MissionResult.Nothing;
            return MissionResult.Nothing;
        };
        AdvantureConfig.SubmitPlantConfig(mission, (PlantType)24, 6, MissionResult.Second);
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
