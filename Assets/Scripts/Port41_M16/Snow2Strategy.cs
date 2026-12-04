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

public class Snow2Strategy : BaseLevelStrategy
{
    public Snow2Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)62;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)36;
    public override SceneType GetSceneType() => (SceneType)18;
    public override string GetLevelName() => "星辉雪原：第2关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)0, (ZombieType)55, (ZombieType)50 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "云杉林立：种植10株云杉弓手" : (result == MissionResult.Second ? "火力全开：使用云杉弓手对僵尸造成30000点伤害" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "云杉弓手的价格降低50" : (result == MissionResult.Second ? "云杉弓手获得30%独立伤害增幅" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.target = () =>
        {
            if (Lawnf.GetPlantCount(36, board) >= 10) return MissionResult.First;
            if (board != null && board.EnsureDamageReporter().GetDamage((PlantType)36) >= 30000L)
                return MissionResult.Second;
            return MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
