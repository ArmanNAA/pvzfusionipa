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

public class UltimateChomperStrategy : BaseLevelStrategy
{
    public UltimateChomperStrategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)1008;
    public override int GetMaxWave() => 40;
    public override PlantType GetBasePlant() => (PlantType)3;
    public override SceneType GetSceneType() => (SceneType)0;
    public override string GetLevelName() => "星辉体验：究极樱桃战神";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)204, (ZombieType)233, (ZombieType)223, (ZombieType)203, (ZombieType)241, (ZombieType)201, (ZombieType)212, (ZombieType)223, (ZombieType)224, (ZombieType)216 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "提交5个究极樱桃战神可以获得1个星辉樱桃战神" : "";
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.config ??= new BoardConfig();
        board.config.zombieCountMultiplier = 2f;
        board.disableSelectCard = true;
        board.boardTag.disableSelectCard = true;
    }
    public override void InitCard(InitBoard board)
    {
        if (board == null) return;
        for (int i = 0; i < 11; i++) board.CreateCard((PlantType)254, true);
        for (int i = 0; i < 3; i++)
        {
            var c = board.PreSelect((PlantType)903);
            if (c != null) c.fullCD = 50f;
        }
    }
    public override void OnBoardStart(Board board)
    {
        if (board == null || board != Board.Instance) return;

        var spawner = board.createPlant;
        if (spawner != null)
        {
            var go = spawner.SetPlant(9, 2, 903, null, default, isFreeSet: true);
            go?.GetComponent<Plant>()?.StarUp();
        }
        TravelMgr.Instance?.GetNormalBuff((AdvBuff)1000);
    }
    public override AdvantureMission CreateMission(Board board) =>
        UltimatePlantExchange.CreateMission(board, GetLevel(), (PlantType)903, "需要一次提交5个究极樱桃战神");
}

internal static class UltimatePlantExchange
{
    private const int PlantCount = 5;

    internal static AdvantureMission CreateMission(Board board, AdvantureLevel level, PlantType plantType, string requiredText)
    {
        var mission = new AdvantureMission
        {
            board = board,
            level = level,
            single = true,
            target = () => MissionResult.Nothing
        };

        bool exchanged = false;
        mission.onSubmit = () =>
        {
            if (board == null || board != Board.Instance || board.over || board.droppedAwardOrOver)
                return (MissionResult.Nothing, 0);
            if (exchanged) return (MissionResult.First, 0);

            var plants = Lawnf.GetPlants(plantType, board, true);
            plants.RemoveAll(plant => plant == null || plant.board != board || plant.thePlantHealth <= 0 || plant.starUp);
            if (plants.Count < PlantCount)
            {
                GameAPP.PlaySound(26);
                InGameText.Instance?.ShowText(requiredText, 3f, -400f);
                return (MissionResult.Nothing, 0);
            }

            var reward = Lawnf.SetDroppedCard(new Vector2(0f, 1f), plantType, 0, plant =>
            {
                if (plant != null && plant.board == board && board == Board.Instance)
                    plant.StarUp();
            });
            if (reward == null) return (MissionResult.Nothing, 0);

            exchanged = true;
            for (int i = 0; i < PlantCount; i++)
                plants[i].Die((DieReason)7);
            return (MissionResult.First, PlantCount);
        };

        AdvantureConfig.SetMissionDescription(mission, level);
        return mission;
    }
}
