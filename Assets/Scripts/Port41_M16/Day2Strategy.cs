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

public class Day2Strategy : BaseLevelStrategy
{
    public Day2Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)2;
    public override int GetMaxWave() => 10;
    public override PlantType GetBasePlant() => (PlantType)1;
    public override SceneType GetSceneType() => (SceneType)0;
    public override string GetLevelName() => "星辉白天：第2关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)0 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "阳光储备：提交1500阳光（存到1500后自动扣除）" : (result == MissionResult.Second ? "向日葵爱好者：提交5个双子向日葵" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "每局开始给予75点初始阳光" : (result == MissionResult.Second ? "每局开始额外赠送一个向日葵" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.target = () =>
        {
            if (board != null && board.theSun >= 1500)
            {
                board.UseSun(1500);
                return MissionResult.First;
            }
            return MissionResult.Nothing;
        };
        AdvantureConfig.SubmitPlantConfig(mission, (PlantType)1033, 5, MissionResult.Second);
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
