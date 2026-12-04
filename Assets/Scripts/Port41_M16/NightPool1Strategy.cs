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

public class NightPool1Strategy : BaseLevelStrategy
{
    public NightPool1Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)37;
    public override PlantType GetBasePlant() => (PlantType)1;
    public override SceneType GetSceneType() => (SceneType)3;
    public override string GetLevelName() => "星辉迷雾：第1关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)2, (ZombieType)4, (ZombieType)9, (ZombieType)24 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "开源节流II：不能消耗超过500的阳光" : (result == MissionResult.Second ? "魔法猫咪：提交4个香蒲" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "每次消耗阳光时，消耗的阳光减少10%" : (result == MissionResult.Second ? "冰火香蒲的子弹有概率直接触发寒冰和红温的效果" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };
        mission.endResult = MissionResult.First;

        mission.onLook = () =>
        {
            int used = board?.boardStatistics != null ? board.boardStatistics.sunConsumed : 0;
            InGameText.Instance?.ShowText($"已使用{used}阳光，不可超过500", 3f, -400f);
        };
        mission.target = () =>
        {
            if (board?.boardStatistics != null && board.boardStatistics.sunConsumed > 500)
                mission.endResult = MissionResult.Nothing;
            return MissionResult.Nothing;
        };
        AdvantureConfig.SubmitPlantConfig(mission, (PlantType)1067, 4, MissionResult.Second);
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
