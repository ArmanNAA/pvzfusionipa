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

public class Pool6Strategy : BaseLevelStrategy
{
    public Pool6Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)30;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)17;
    public override SceneType GetSceneType() => (SceneType)2;
    public override string GetLevelName() => "星辉泳池：第6关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)2, (ZombieType)4, (ZombieType)16, (ZombieType)18 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "禁止通行：使用窝刺对僵尸造成10000点伤害" : (result == MissionResult.Second ? "载具杀手：提交3株三线地刺" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "窝刺的击退效果+20%" : (result == MissionResult.Second ? "三线地刺对车的伤害增加100%" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.target = () =>
        {
            if (board != null && board.EnsureDamageReporter().GetDamage((PlantType)1063) >= 10000L)
                return MissionResult.First;
            return MissionResult.Nothing;
        };
        AdvantureConfig.SubmitPlantConfig(mission, (PlantType)1064, 3, MissionResult.Second);
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
