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

public class Snow5Strategy : BaseLevelStrategy
{
    public Snow5Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)65;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)38;
    public override SceneType GetSceneType() => (SceneType)18;
    public override string GetLevelName() => "星辉雪原：第5关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)55, (ZombieType)49, (ZombieType)2, (ZombieType)50, (ZombieType)4, (ZombieType)56 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "冰块连射：累计发射30次冰块" : (result == MissionResult.Second ? "水润全场：提交5株芦荟医师" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "水芦荟的价格降低50" : (result == MissionResult.Second ? "芦荟医师的能量消耗降低2点" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.target = () => mission.Count >= 30 ? MissionResult.First : MissionResult.Nothing;
        mission.onSubmit = () =>
        {
            if (board == null || board != Board.Instance || mission.result != MissionResult.Nothing)
                return (MissionResult.Nothing, 0);
            var list = Lawnf.GetPlants((PlantType)1227, board, true);
            if (list.Count < 5)
            {
                GameAPP.PlaySound(26);
                InGameText.Instance?.ShowText("需要一次提交5株芦荟医师", 3f, -400f);
                return (MissionResult.Nothing, 0);
            }
            mission.result = MissionResult.Second;
            for (int i = 0; i < 5; i++)
                list[i].Die((DieReason)7);
            return (MissionResult.Second, 5);
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
