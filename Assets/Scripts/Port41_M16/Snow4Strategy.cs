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

public class Snow4Strategy : BaseLevelStrategy
{
    public Snow4Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)64;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)37;
    public override SceneType GetSceneType() => (SceneType)18;
    public override string GetLevelName() => "星辉雪原：第4关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)0, (ZombieType)55, (ZombieType)49, (ZombieType)2, (ZombieType)50, (ZombieType)51 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "能量爆发：累计触发20次冰莲花治疗" : (result == MissionResult.Second ? "全面恢复：关卡结束时场上至少有10株冰莲花" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "冰莲花的能量获取速度提升50%" : (result == MissionResult.Second ? "冰莲花的恢复范围扩大到5x5" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };
        mission.target = () =>
        {
            if (mission.Count >= 20) return MissionResult.First;
            if (mission.endResult != MissionResult.Second && board != null && board.theWave == board.theMaxWave
                && Lawnf.GetPlants(GetBasePlant(), board)
                    .Count(plant => plant != null && plant.board == board && plant.thePlantHealth > 0) >= 10)
                mission.endResult = MissionResult.Second;
            return MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
