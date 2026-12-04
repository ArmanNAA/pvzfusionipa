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

public class Day6Strategy : BaseLevelStrategy
{
    public Day6Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)6;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)5;
    public override SceneType GetSceneType() => (SceneType)0;
    public override string GetLevelName() => "星辉白天：第6关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "大嘴狂欢：在场上集齐豌豆、向日葵、樱桃炸弹、坚果墙、土豆雷的大嘴花融合体" : (result == MissionResult.Second ? "盛宴：使用任意大嘴花吞咽25只僵尸" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "所有的大嘴花咀嚼速度+50%" : (result == MissionResult.Second ? "大嘴花的攻击范围+100%" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        var foundTypes = new HashSet<PlantType>();
        mission.target = () =>
        {
            if (board == null) return MissionResult.Nothing;
            foundTypes.Clear();
            var source = (board.boardEntity?.plantHead != null && board.boardEntity.plantHead.Count > 0)
                ? board.boardEntity.plantHead
                : Lawnf.GetAllPlants(board);
            foreach (var p in source)
            {
                if (p == null) continue;
                var type = (PlantType)p.thePlantType;
                if (type == PlantType.PeaChomper || type == PlantType.NutChomper
                    || type == PlantType.SunChomper || type == PlantType.PotatoChomper || type == PlantType.CherryChomper)
                    foundTypes.Add(type);
            }
            if (foundTypes.Count == 5) return MissionResult.First;
            if (mission.Count >= 25) return MissionResult.Second;
            return MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
