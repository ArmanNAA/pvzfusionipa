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

public class Roof5Strategy : BaseLevelStrategy
{
    public Roof5Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)53;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)30;
    public override SceneType GetSceneType() => (SceneType)4;
    public override string GetLevelName() => "星辉屋顶：第5关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)4, (ZombieType)9, (ZombieType)31, (ZombieType)40 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "绝对防御：使用保护伞阻挡50发篮球" : (result == MissionResult.Second ? "别踩红线：不让僵尸越过红线" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "保护伞可以将抛射物反弹回去" : (result == MissionResult.Second ? "保护伞的血量增加10%" : "");
    public override void SetupBoard(Board board)
    {
        board?.SetRedLine(7);
    }
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };
        mission.endResult = MissionResult.Second;

        mission.onLook = () => InGameText.Instance?.ShowText($"还需反弹{50 - mission.Count}个篮球", 3f, -400f);
        mission.target = () =>
        {
            if (mission.Count >= 50) return MissionResult.First;
            int redCol = board?.config != null ? board.config.redLineColumn : 7;
            if (Lawnf.GetAllZombies(board).FirstOrDefault(z => z != null && z.Column < redCol) != null)
                mission.endResult = MissionResult.Nothing;
            return MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
