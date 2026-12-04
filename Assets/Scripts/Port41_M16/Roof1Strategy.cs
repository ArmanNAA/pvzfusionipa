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

public class Roof1Strategy : BaseLevelStrategy
{
    public Roof1Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)49;
    public override PlantType GetBasePlant() => (PlantType)26;
    public override SceneType GetSceneType() => (SceneType)4;
    public override string GetLevelName() => "星辉屋顶：第1关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)4, (ZombieType)9, (ZombieType)24, (ZombieType)45 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "资源紧张：进入关卡时最多携带6张卡牌" : (result == MissionResult.Second ? "无伤通关：不丢失花盆通关" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "关卡开始时，位于卡槽前6位的卡牌价格降低5" : (result == MissionResult.Second ? "关卡开局额外赠送一列阳光花盆" : "");
    public override void OnBoardStart(Board board)
    {
        if (board == null || CreatePlant.Instance == null) return;
        for (int c = 0; c <= 4; c++)
            for (int r = 0; r < board.rowNum; r++)
                CreatePlant.Instance.SetPlant(c, r, 27, null, default, isFreeSet: true);
    }
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };
        mission.endResult = MissionResult.Second;

        mission.target = () =>
        {
            if (Lawnf.GetAllPlants(board).Where(p => p != null && p.isPot).ToList().Count < 25)
                mission.endResult = MissionResult.Nothing;
            var cards = AdvantureConfig.GetMissionCards(board);
            if (cards != null && cards.Count(card => card != null) <= 6)
                return MissionResult.First;
            return MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
