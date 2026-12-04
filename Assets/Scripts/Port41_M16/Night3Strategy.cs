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

public class Night3Strategy : BaseLevelStrategy
{
    public Night3Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)15;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)8;
    public override SceneType GetSceneType() => (SceneType)1;
    public override string GetLevelName() => "星辉黑夜：第3关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)2, (ZombieType)4, (ZombieType)9 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "小局逆转：魅惑10个僵尸" : (result == MissionResult.Second ? "熟能生巧：提交5个魅惑坚果" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "每局开始在每行生成一只魅惑僵尸" : (result == MissionResult.Second ? "魅惑坚果生成僵尸的间隔减少5秒" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.target = () => mission.Count >= 10 ? MissionResult.First : MissionResult.Nothing;
        AdvantureConfig.SubmitPlantConfig(mission, (PlantType)1147, 5, MissionResult.Second);
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
