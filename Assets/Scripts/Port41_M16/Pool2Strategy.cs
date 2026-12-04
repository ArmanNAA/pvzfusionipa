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

public class Pool2Strategy : BaseLevelStrategy
{
    public Pool2Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)26;
    public override PlantType GetBasePlant() => (PlantType)13;
    public override SceneType GetSceneType() => (SceneType)2;
    public override string GetLevelName() => "星辉泳池：第2关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)2, (ZombieType)4, (ZombieType)17 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "泰山压顶：使用窝瓜一次性压中5只僵尸" : (result == MissionResult.Second ? "重力打击：使用窝瓜坚果对僵尸造成10000点伤害" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "窝瓜每压到一只僵尸，伤害额外增加10%" : (result == MissionResult.Second ? "僵尸受到压扁类型的伤害增加20%" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.target = () =>
        {
            if (mission.Count >= 1) return MissionResult.First;
            if (board != null && board.EnsureDamageReporter().GetDamage((PlantType)1250) >= 10000L)
                return MissionResult.Second;
            return MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
