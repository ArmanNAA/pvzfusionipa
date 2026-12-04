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

public class PoolEndlessStrategy : BaseLevelStrategy
{
    private const int LevelId = 1500;

    public static bool IsActive => GameAPP.theBoardType == (int)LevelType.StarAdvanture
        && GameAPP.theBoardLevel == LevelId;

    public static void PrepareNextRound(Board board)
    {
        if (board == null || board != Board.Instance) return;
        ApplySpawnScaling(board, board.theCurrentSurvivalRound);
        if (GameLevel.LevelManager.TryGetLevelData(out var level))
            level.SpawnZombies = EndlessData.GetSandZombieTypes(board.theCurrentSurvivalRound);
    }

    private static void ApplySpawnScaling(Board board, int round)
    {
        board.config ??= new BoardConfig();
        board.config.zombieCountMultiplier = round * 5f;
    }

    public static void SaveCheckpoint(Board board)
    {
        if (board == null || SaveInfo.Instance == null) return;
        LevelManager.TryGetLevelData(out var level);
        SaveInfo.Instance.SaveSurvivalData(new SurvivalData
        {
            name = "星辉无尽：危机泳池",
            savedTime = DateTime.UtcNow.Ticks,
            boardData = SaveBoardData.Capture(board),
            starPoolRoster = level?.SpawnZombies != null ? new List<ZombieType>(level.SpawnZombies) : new List<ZombieType>()
        }, LevelId);
    }

    public override AdvantureLevel GetLevel() => (AdvantureLevel)LevelId;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)1;
    public override SceneType GetSceneType() => (SceneType)2;
    public override string GetLevelName() => $"星辉无尽：危机泳池-第{(Board.Instance != null ? Board.Instance.theCurrentSurvivalRound : 1)}轮";
    public override List<ZombieType> GetZombieTypes()
    {
        if (TryGetData(out var s) && s.boardData != null && s.boardData.isBoardSaved
            && s.boardData.theCurrentSurvivalRound > 1)
            return s.starPoolRoster?.Count > 0 ? new List<ZombieType>(s.starPoolRoster)
                : EndlessData.GetSandZombieTypes(s.boardData.theCurrentSurvivalRound);
        return new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4 };
    }
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.theCurrentSurvivalRound = 1;
        board.boardTag.isEndless = true;
        board.theSurvivalMaxRound = int.MaxValue;
        if (TryGetData(out var survival) && survival.boardData != null && survival.boardData.isBoardSaved)
            ApplySpawnScaling(board, survival.boardData.theCurrentSurvivalRound);
    }
    public override void OnBoardStart(Board board)
    {
        if (TryGetData(out var survival) && survival.boardData != null && survival.boardData.isBoardSaved)
            SaveMgr.LoadBoard(GetLevel());
    }
    private bool TryGetData(out SurvivalData data)
    {
        data = SaveInfo.Instance != null ? SaveInfo.Instance.GetSurvivalData(GetLevel()) : null;
        return data != null;
    }
}
