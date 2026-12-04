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

public class Night1Strategy : BaseLevelStrategy
{
    public Night1Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)13;
    public override int GetMaxWave() => 10;
    public override PlantType GetBasePlant() => (PlantType)6;
    public override SceneType GetSceneType() => (SceneType)1;
    public override string GetLevelName() => "星辉黑夜：第1关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)0, (ZombieType)5, (ZombieType)2 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "开源节流：不携带向日葵进入关卡" : (result == MissionResult.Second ? "合理密植：提交3个机枪小喷菇" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "向日葵的阳光消耗降低5" : (result == MissionResult.Second ? "小喷菇的冷却时间降低20%" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };
        mission.endResult = MissionResult.First;

        mission.target = () =>
        {
            if (AdvantureConfig.GetMissionCards(board)?.Any(card => card != null && card.thePlantType == PlantType.SunFlower) == true)
                mission.endResult = MissionResult.Nothing;
            return MissionResult.Nothing;
        };
        mission.finishTarget = () => AdvantureConfig.GetMissionCards(board) != null
            ? mission.endResult : MissionResult.Nothing;
        AdvantureConfig.SubmitPlantConfig(mission, (PlantType)1065, 3, MissionResult.Second);
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
