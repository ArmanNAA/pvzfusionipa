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

public class UltimateGloomStrategy : BaseLevelStrategy
{
    public UltimateGloomStrategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)1012;
    public override int GetMaxWave() => 40;
    public override PlantType GetBasePlant() => (PlantType)7;
    public override SceneType GetSceneType() => (SceneType)7;
    public override string GetLevelName() => "星辉体验：究极忧郁菇";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)204, (ZombieType)251, (ZombieType)201, (ZombieType)233, (ZombieType)241, (ZombieType)255, (ZombieType)254, (ZombieType)220, (ZombieType)212, (ZombieType)243, (ZombieType)229, (ZombieType)222 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "提交5个究极忧郁菇可以获得1个星辉忧郁菇" : "";
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.boardTag.waveLeaders = true;
        if (TravelMgr.Instance != null)
        {
            TravelMgr.Instance.ulockedPlants_temp ??= new List<PlantType>();
            if (!TravelMgr.Instance.ulockedPlants_temp.Contains((PlantType)910))
                TravelMgr.Instance.ulockedPlants_temp.Add((PlantType)910);
            TravelMgr.Instance.GetUltiBuff((UltiBuff)11);
        }
    }
    public override void OnBoardStart(Board board)
    {
        if (board == null || board != Board.Instance) return;

        var spawner = board.createPlant;
        if (spawner != null)
        {
            var go = spawner.SetPlant(0, 2, 910, null, default, isFreeSet: true);
            go?.GetComponent<Plant>()?.StarUp();
        }
    }
    public override AdvantureMission CreateMission(Board board) =>
        UltimatePlantExchange.CreateMission(board, GetLevel(), (PlantType)910, "需要一次提交5个究极忧郁菇");
}
