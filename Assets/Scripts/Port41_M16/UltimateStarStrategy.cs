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

public class UltimateStarStrategy : BaseLevelStrategy
{
    public UltimateStarStrategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)1011;
    public override int GetMaxWave() => 40;
    public override PlantType GetBasePlant() => (PlantType)23;
    public override SceneType GetSceneType() => (SceneType)3;
    public override string GetLevelName() => "星辉体验：究极杨桃大帝";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)25, (ZombieType)29, (ZombieType)119, (ZombieType)26, (ZombieType)205, (ZombieType)221, (ZombieType)53, (ZombieType)236, (ZombieType)245 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "提交5个究极杨桃大帝可以获得1个星辉杨桃大帝" : "";
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.config ??= new BoardConfig();
        board.config.zombieHealthMultiplier = 2f;
    }
    public override void InitCard(InitBoard board)
    {
        if (board == null) return;
        CardUI c;
        c = board.CreateCard((PlantType)909, true); if (c != null) c.fullCD = 7.5f;
        c = board.CreateCard((PlantType)920, true); if (c != null) c.fullCD = 7.5f;
        c = board.CreateCard((PlantType)977, true); if (c != null) c.fullCD = 50f;
        c = board.CreateCard((PlantType)935, true); if (c != null) c.fullCD = 30f;
    }
    public override void OnBoardStart(Board board)
    {
        if (board == null || board != Board.Instance) return;

        var spawner = board.createPlant;
        if (spawner != null)
        {
            var go = spawner.SetPlant(1, 0, 909, null, default, isFreeSet: true);
            go?.GetComponent<Plant>()?.StarUp();
        }
        if (TravelMgr.Instance != null)
        {
            TravelMgr.Instance.ulockedPlants_temp ??= new List<PlantType>();
            if (!TravelMgr.Instance.ulockedPlants_temp.Contains((PlantType)909))
                TravelMgr.Instance.ulockedPlants_temp.Add((PlantType)909);
            TravelMgr.Instance.GetUltiBuff((UltiBuff)46);
            TravelMgr.Instance.GetUltiBuff((UltiBuff)47);
            TravelMgr.Instance.GetNormalBuff((AdvBuff)1017);
            TravelMgr.Instance.GetDebuff((TravelDebuff)6);
            TravelMgr.Instance.GetDebuff((TravelDebuff)7);
        }
    }
    public override AdvantureMission CreateMission(Board board) =>
        UltimatePlantExchange.CreateMission(board, GetLevel(), (PlantType)909, "需要一次提交5个究极杨桃大帝");
}
