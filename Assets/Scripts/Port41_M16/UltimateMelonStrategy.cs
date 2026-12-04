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

public class UltimateMelonStrategy : BaseLevelStrategy
{
    public UltimateMelonStrategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)1013;
    public override int GetMaxWave() => 40;
    public override PlantType GetBasePlant() => (PlantType)32;
    public override SceneType GetSceneType() => (SceneType)12;
    public override string GetLevelName() => "星辉体验：究极投手";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)201, (ZombieType)109, (ZombieType)127, (ZombieType)212, (ZombieType)209, (ZombieType)207, (ZombieType)216, (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)9, (ZombieType)21 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "提交5个究极投手可以获得1个星辉投手" : "";
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.config ??= new BoardConfig();
        board.config.zombieCountMultiplier = 3f;
        board.config.zombieHealthMultiplier = 3f;
        board.newZombieWaveCountDown = board.config.firstWaveArrivedTimer = 30f;
    }
    public override void InitCard(InitBoard board)
    {
        if (board == null) return;
        CardUI c;
        c = board.CreateCard((PlantType)914, true); if (c != null) c.fullCD = 7.5f;
        c = board.CreateCard((PlantType)913, true); if (c != null) c.fullCD = 30f;
        c = board.CreateCard((PlantType)936, true); if (c != null) c.fullCD = 7.5f;
    }
    public override void OnBoardStart(Board board)
    {
        if (board == null || board != Board.Instance) return;

        var spawner = board.createPlant;
        if (spawner != null)
        {
            spawner.SetPlant(1, 0, 27, null, default, isFreeSet: true);
            var go = spawner.SetPlant(1, 0, 914, null, default, isFreeSet: true);
            go?.GetComponent<Plant>()?.StarUp();
        }
        board.theSun = 1000;
        if (TravelMgr.Instance != null)
        {
            TravelMgr.Instance.ulockedPlants_temp ??= new List<PlantType>();
            if (!TravelMgr.Instance.ulockedPlants_temp.Contains((PlantType)914))
                TravelMgr.Instance.ulockedPlants_temp.Add((PlantType)914);
            TravelMgr.Instance.GetUltiBuff((UltiBuff)13);
        }
    }
    public override AdvantureMission CreateMission(Board board) =>
        UltimatePlantExchange.CreateMission(board, GetLevel(), (PlantType)914, "需要一次提交5个究极投手");
}
