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

public class NightPool4Strategy : BaseLevelStrategy
{
    public NightPool4Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)40;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)21;
    public override SceneType GetSceneType() => (SceneType)3;
    public override string GetLevelName() => "星辉迷雾：第4关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)2, (ZombieType)4, (ZombieType)16, (ZombieType)26, (ZombieType)25 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "强风吹拂：使用三叶草吹跑10个气球僵尸" : (result == MissionResult.Second ? "飞行植物研究：提交4株浮空仙人球" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "三叶草的风力效果提高20%，并且可动铁气球" : (result == MissionResult.Second ? "飞行植物获得30%伤害加成" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.onLook = () => InGameText.Instance?.ShowText($"还需吹跑{10 - mission.Count}只僵尸", 3f, -400f);
        mission.target = () => mission.Count >= 10 ? MissionResult.First : MissionResult.Nothing;
        AdvantureConfig.SubmitPlantConfig(mission, (PlantType)1082, 4, MissionResult.Second);
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
