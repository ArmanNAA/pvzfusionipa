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

public class Pool1Strategy : BaseLevelStrategy
{
    public Pool1Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)25;
    public override PlantType GetBasePlant() => (PlantType)1;
    public override SceneType GetSceneType() => (SceneType)2;
    public override string GetLevelName() => "星辉泳池：第1关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "整装待发：在第一波僵尸到达前，在水路种植8株植物" : (result == MissionResult.Second ? "睡莲爱好者：用睡莲铺满整个水池" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "特殊睡莲的生产速度增加20%" : (result == MissionResult.Second ? "种植睡莲不再消耗阳光" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.target = () =>
        {
            if (board == null || board.gridSystem == null) return MissionResult.Nothing;
            var plants = Lawnf.GetAllPlants(board);
            if (board.theWave == 0)
            {
                int waterPlants = 0;
                foreach (var p in plants)
                {
                    if (p == null) continue;
                    var g = board.gridSystem.GetGrid(p.thePlantColumn, p.thePlantRow);
                    if (g != null && g.boxType == BoxType.Water) waterPlants++;
                }
                if (waterPlants >= 8) return MissionResult.First;
            }
            bool hasWater = false;
            for (int c = 0; c < board.columnNum; c++)
            {
                for (int r = 0; r < board.rowNum; r++)
                {
                    var g = board.gridSystem.GetGrid(c, r);
                    if (g != null && g.boxType == BoxType.Water)
                    {
                        hasWater = true;
                        if (!plants.Any(p => p != null && p.thePlantColumn == c && p.thePlantRow == r
                            && TypeMgr.IsLily((PlantType)p.thePlantType)))
                            return MissionResult.Nothing;
                    }
                }
            }
            return hasWater ? MissionResult.Second : MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
