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

public class NightPool5Strategy : BaseLevelStrategy
{
    public NightPool5Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)41;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)21;
    public override SceneType GetSceneType() => (SceneType)3;
    public override string GetLevelName() => "星辉迷雾：第5关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)2, (ZombieType)4, (ZombieType)29, (ZombieType)27 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "幸运五叶草：使用杨桃五叶草强化300发子弹" : (result == MissionResult.Second ? "精准数字：使用任意植物造成1437点伤害" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "杨桃五叶草额外为子弹提高20%伤害" : (result == MissionResult.Second ? "杨桃家族植物伤害增加20%" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.onLook = () => InGameText.Instance?.ShowText($"还需强化{300 - mission.Count}发子弹", 3f, -400f);
        mission.target = () =>
        {
            if (mission.Count >= 300) return MissionResult.First;
            var rep = board?.EnsureDamageReporter()?.ReportDic;
            if (rep != null && rep.ContainsValue(1437L))
                return MissionResult.Second;
            return MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
