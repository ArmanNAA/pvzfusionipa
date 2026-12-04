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

public class UltimateFumeStrategy : BaseLevelStrategy
{
    public UltimateFumeStrategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)1010;
    public override int GetMaxWave() => 40;
    public override PlantType GetBasePlant() => (PlantType)7;
    public override SceneType GetSceneType() => (SceneType)7;
    public override string GetLevelName() => "星辉体验：究极大喷菇";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)204, (ZombieType)207, (ZombieType)209, (ZombieType)208, (ZombieType)226, (ZombieType)40, (ZombieType)241, (ZombieType)201, (ZombieType)212, (ZombieType)224, (ZombieType)220, (ZombieType)218 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "提交5个究极大喷菇可以获得1个星辉大喷菇" : "";
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.config ??= new BoardConfig();
        board.config.zombieCountMultiplier = 2f;
        board.config.zombieSpeedMultiplier = 2f;
    }
    public override void InitCard(InitBoard board)
    {
        if (board == null) return;
        CardUI c;
        c = board.CreateCard((PlantType)908, true); if (c != null) c.fullCD = 3f;
        c = board.CreateCard((PlantType)904, true); if (c != null) c.fullCD = 7.5f;
        c = board.CreateCard((PlantType)916, true); if (c != null) c.fullCD = 7.5f;
        c = board.CreateCard((PlantType)913, true); if (c != null) c.fullCD = 30f;
        c = board.CreateCard((PlantType)913, true); if (c != null) c.fullCD = 30f;
        c = board.CreateCard((PlantType)935, true); if (c != null) c.fullCD = 30f;
        c = board.CreateCard((PlantType)935, true); if (c != null) c.fullCD = 30f;
    }
    public override void OnBoardStart(Board board)
    {
        if (board == null || board != Board.Instance) return;

        var spawner = board.createPlant;
        if (spawner != null)
        {
            var go = spawner.SetPlant(0, 2, 904, null, default, isFreeSet: true);
            go?.GetComponent<Plant>()?.StarUp();
        }
        if (TravelMgr.Instance != null)
        {
            TravelMgr.Instance.GetNormalBuff((AdvBuff)11);
            TravelMgr.Instance.GetNormalBuff((AdvBuff)10);
            TravelMgr.Instance.ulockedPlants_temp ??= new List<PlantType>();
            foreach (int pid in new[] { 904, 908, 929 })
                if (!TravelMgr.Instance.ulockedPlants_temp.Contains((PlantType)pid))
                    TravelMgr.Instance.ulockedPlants_temp.Add((PlantType)pid);
        }
    }
    public override AdvantureMission CreateMission(Board board) =>
        UltimatePlantExchange.CreateMission(board, GetLevel(), (PlantType)904, "需要一次提交5个究极大喷菇");
}
