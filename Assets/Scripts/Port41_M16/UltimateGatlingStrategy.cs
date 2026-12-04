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

public class UltimateGatlingStrategy : BaseLevelStrategy
{
    public UltimateGatlingStrategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)1007;
    public override int GetMaxWave() => 40;
    public override PlantType GetBasePlant() => (PlantType)3;
    public override SceneType GetSceneType() => (SceneType)0;
    public override string GetLevelName() => "星辉体验：究极樱桃射手";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)204, (ZombieType)233, (ZombieType)223, (ZombieType)242, (ZombieType)241, (ZombieType)201, (ZombieType)212, (ZombieType)220, (ZombieType)223, (ZombieType)224 };
    public override List<PlantType> GetConveyPlants() => new List<PlantType> { (PlantType)901, (PlantType)901, (PlantType)901, (PlantType)922, (PlantType)923, (PlantType)925, (PlantType)1331, (PlantType)902 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "提交5个究极樱桃射手可以获得1个星辉樱桃射手" : "";
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.cardBank = false;
        board.disableSelectCard = true;
        board.boardTag.disableSelectCard = true;
        board.boardTag.isConvey = true;
        board.config ??= new BoardConfig();
        board.config.zombieCountMultiplier = 2f;
    }
    public override void OnBoardStart(Board board)
    {
        if (board == null || board != Board.Instance) return;

        var spawner = board.createPlant;
        if (spawner != null)
        {
            var go = spawner.SetPlant(0, 2, 901, null, default, isFreeSet: true);
            go?.GetComponent<Plant>()?.StarUp();
        }
    }
    public override AdvantureMission CreateMission(Board board) =>
        UltimatePlantExchange.CreateMission(board, GetLevel(), (PlantType)901, "需要一次提交5个究极加特林");
}
