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

public class Pool5Strategy : BaseLevelStrategy
{
    public Pool5Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)29;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)1;
    public override SceneType GetSceneType() => (SceneType)2;
    public override string GetLevelName() => "星辉泳池：第5关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)2, (ZombieType)4, (ZombieType)16 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "燃烧生命：使15株植物的血量低于100" : (result == MissionResult.Second ? "怒火攻心：使僵尸一共产生100次红温爆炸" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "血量低于30%的植物获得50%伤害减免" : (result == MissionResult.Second ? "红温爆炸的影响范围增加50%" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.target = () =>
        {
            if (Lawnf.GetAllPlants(board).Where(p => p != null && p.thePlantHealth < 100).ToList().Count >= 15)
                return MissionResult.First;
            return mission.Count >= 100 ? MissionResult.Second : MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
