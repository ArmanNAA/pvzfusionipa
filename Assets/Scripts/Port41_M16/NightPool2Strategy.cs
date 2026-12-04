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

public class NightPool2Strategy : BaseLevelStrategy
{
    public NightPool2Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)38;
    public override PlantType GetBasePlant() => (PlantType)20;
    public override SceneType GetSceneType() => (SceneType)3;
    public override string GetLevelName() => "星辉迷雾：第2关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)19, (ZombieType)2, (ZombieType)4, (ZombieType)28 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "节能模式：不携带路灯花进入关卡" : (result == MissionResult.Second ? "灯火通明：使全场的光照等级之和大于100" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "路灯花的阳光消耗降低10，冷却降低30%" : (result == MissionResult.Second ? "关卡开始时为全场提供1点光照等级" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        int CalcLightSum()
        {
            int sum = 0;
            if (board?.gridSystem != null)
            {
                for (int c = 0; c < board.gridSystem.ColumnCount; c++)
                    for (int r = 0; r < board.gridSystem.RowCount; r++)
                    {
                        var g = board.gridSystem.GetGrid(c, r);
                        if (g != null) sum += g.lightLevel;
                    }
            }
            return sum;
        }
        mission.onLook = () => InGameText.Instance?.ShowText($"光照等级总和：{CalcLightSum()}", 3f, -400f);
        mission.target = () =>
        {
            var cards = AdvantureConfig.GetMissionCards(board);
            if (cards != null && !cards.Any(card => card != null && card.thePlantType == GetBasePlant()))
                return MissionResult.First;
            return CalcLightSum() >= 100 ? MissionResult.Second : MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
