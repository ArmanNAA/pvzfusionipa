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

public class Pool3Strategy : BaseLevelStrategy
{
    public Pool3Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)27;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)14;
    public override SceneType GetSceneType() => (SceneType)2;
    public override string GetLevelName() => "星辉泳池：第3关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)2, (ZombieType)4, (ZombieType)14 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "预算有限：场上不可同时存在超过12株植物（睡莲也计入在内）" : (result == MissionResult.Second ? "全线研究：提交3株特种三线射手" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "当前植物数量小于12时，新种下的植物获得20%伤害加成，该加成在植物数量大于12后也不会消失" : (result == MissionResult.Second ? "三线射手的价格降低75" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };
        mission.endResult = MissionResult.First;

        mission.target = () =>
        {
            if (board != null && board.theCurrentPlantCount > 12)
                mission.endResult = MissionResult.Nothing;
            return MissionResult.Nothing;
        };
        AdvantureConfig.SubmitPlantConfig(mission, (PlantType)1347, 3, MissionResult.Second);
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
