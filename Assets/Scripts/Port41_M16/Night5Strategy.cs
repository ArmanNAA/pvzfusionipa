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

public class Night5Strategy : BaseLevelStrategy
{
    public Night5Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)17;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)3;
    public override SceneType GetSceneType() => (SceneType)1;
    public override string GetLevelName() => "星辉黑夜：第5关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)2, (ZombieType)4, (ZombieType)10 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "冰天雪地：同时冻结50个僵尸" : (result == MissionResult.Second ? "及时雨：提交3个寒冰机枪射手" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "冻结僵尸的时长+10%" : (result == MissionResult.Second ? "寒冰豌豆命中僵尸时有概率直接令僵尸冻结" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.target = () =>
            Lawnf.GetAllZombies(board).Where(z => z != null && z.freezeSpeed == 0f).ToList().Count >= 50
                ? MissionResult.First : MissionResult.Nothing;
        AdvantureConfig.SubmitPlantConfig(mission, (PlantType)1106, 3, MissionResult.Second);
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
