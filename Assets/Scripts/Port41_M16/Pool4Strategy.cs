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

public class Pool4Strategy : BaseLevelStrategy
{
    public Pool4Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)28;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)15;
    public override SceneType GetSceneType() => (SceneType)21;
    public override string GetLevelName() => "星辉泳池：第4关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)2, (ZombieType)4, (ZombieType)19 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "水上霸主：不在陆地上放置植物" : (result == MissionResult.Second ? "深渊猎手：使用水草拖拽15只僵尸下水" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "水生植物获得20%的伤害加成" : (result == MissionResult.Second ? "水草的冷却时间减少20%" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };
        mission.endResult = MissionResult.First;

        mission.target = () =>
        {
            if (board?.gridSystem != null)
            {
                foreach (var p in Lawnf.GetAllPlants(board))
                {
                    if (p == null) continue;
                    var g = board.gridSystem.GetGrid(p.thePlantColumn, p.thePlantRow);
                    if (g != null && g.boxType == BoxType.Grass)
                    {
                        mission.endResult = MissionResult.Nothing;
                        break;
                    }
                }
            }
            return mission.Count >= 15 ? MissionResult.Second : MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
