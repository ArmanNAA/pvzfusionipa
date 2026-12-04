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

public class NightPool3Strategy : BaseLevelStrategy
{
    public NightPool3Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)39;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)21;
    public override SceneType GetSceneType() => (SceneType)3;
    public override string GetLevelName() => "星辉迷雾：第3关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)14, (ZombieType)2, (ZombieType)4, (ZombieType)25 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "别踩红线：不让僵尸越过红线" : (result == MissionResult.Second ? "流光射线：使用流光仙人掌造成40000点伤害" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "高阶僵尸的血量降低20%" : (result == MissionResult.Second ? "激光对僵尸额外造成2%当前生命值的伤害" : "");
    public override void SetupBoard(Board board)
    {
        board?.SetRedLine(5);
    }
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };
        mission.endResult = MissionResult.First;

        mission.target = () =>
        {
            if (board == null || board != Board.Instance) return MissionResult.Nothing;
            int redCol = board.config != null ? board.config.redLineColumn : 5;
            if (mission.endResult != MissionResult.Nothing
                && Lawnf.GetAllZombies(board).Any(z => z != null && z.Column < redCol))
                mission.endResult = MissionResult.Nothing;
            if (board.EnsureDamageReporter().GetDamage((PlantType)1079) > 40000L)
                return MissionResult.Second;
            return MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
