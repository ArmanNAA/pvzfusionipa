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

public class RedLine1Strategy : BaseLevelStrategy
{
    public RedLine1Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)1005;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)1;
    public override SceneType GetSceneType() => (SceneType)0;
    public override string GetLevelName() => "星辉挑战：别踩红线";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)3, (ZombieType)77, (ZombieType)32 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "不让僵尸越过红线" : "";
    public override string GetMissionAwardDescription(MissionResult result) => "";
    public override void SetupBoard(Board board)
    {
        board?.SetRedLine(4);
    }
    public override void OnBoardStart(Board board)
    {
        if (board == null || board != Board.Instance || board.createPlant == null) return;
        int col = board.config != null ? board.config.redLineColumn : 4;
        board.createPlant.SetPlant(col, 2, 1027, null, default, isFreeSet: true);
    }
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };
        mission.single = true;

        bool lossTriggered = false;
        mission.target = () =>
        {
            if (lossTriggered || board == null || board != Board.Instance || board.over || board.droppedAwardOrOver)
                return MissionResult.Nothing;

            int redCol = board.config?.redLineColumn ?? 4;
            if (Lawnf.GetAllZombies(board).Any(z => z != null && z.Column < redCol))
            {
                lossTriggered = true;
                UIMgr.EnterLoseMenu("有僵尸越过了红线");
            }
            return MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
