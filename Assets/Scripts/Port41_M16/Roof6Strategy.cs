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

public class Roof6Strategy : BaseLevelStrategy
{
    public Roof6Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)54;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)31;
    public override SceneType GetSceneType() => (SceneType)4;
    public override string GetLevelName() => "星辉屋顶：第6关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)4, (ZombieType)9, (ZombieType)34, (ZombieType)112, (ZombieType)35 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "大富翁：攒到30000金币" : (result == MissionResult.Second ? "阳光紧张：不携带向日葵通关关卡" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "关卡开始时额外获得3000金币" : (result == MissionResult.Second ? "关卡开始时扣除阳光至100，每扣除1点阳光，获得50金币" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.target = () =>
        {
            var cards = AdvantureConfig.GetMissionCards(board);
            if (cards != null && !cards.Any(card => card != null && card.thePlantType == PlantType.SunFlower))
                return MissionResult.Second;
            return board != null && board.theMoney >= 30000 ? MissionResult.First : MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
