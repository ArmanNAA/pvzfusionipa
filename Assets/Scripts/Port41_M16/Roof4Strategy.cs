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

public class Roof4Strategy : BaseLevelStrategy
{
    public Roof4Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)52;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)29;
    public override SceneType GetSceneType() => (SceneType)4;
    public override string GetLevelName() => "星辉屋顶：第4关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)4, (ZombieType)9, (ZombieType)10, (ZombieType)28 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "蒜毒骤发：使用蒜卷心菜造成40000点伤害" : (result == MissionResult.Second ? "路线管理：不在2、4路放置植物" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "蒜毒的持续伤害增加+20%" : (result == MissionResult.Second ? "大蒜植物被啃咬时扣除的生命值减少5" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };
        mission.endResult = MissionResult.Second;

        mission.target = () =>
        {
            if (board == null) return MissionResult.Nothing;
            if (board.EnsureDamageReporter().GetDamage((PlantType)1118) >= 40000L)
                return MissionResult.First;
            if (Lawnf.GetAllPlants(board).Any(p => p != null && !p.isPot
                && (p.thePlantRow == 1 || p.thePlantRow == 3)))
                mission.endResult = MissionResult.Nothing;
            return MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
