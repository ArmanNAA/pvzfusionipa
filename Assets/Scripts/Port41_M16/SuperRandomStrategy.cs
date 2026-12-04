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

public class SuperRandomStrategy : BaseLevelStrategy
{
    public SuperRandomStrategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)1009;
    public override int GetMaxWave() => 100;
    public override PlantType GetBasePlant() => (PlantType)1;
    public override SceneType GetSceneType() => (SceneType)6;
    public override string GetLevelName() => "星辉挑战：超级随机";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)105, (ZombieType)110, (ZombieType)215 };
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.boardTag.isSuperRandom = true;
        board.boardTag.enableAllTravelPlant = true;
        board.disableSelectCard = true;
        board.boardTag.disableSelectCard = true;
        board.theSun = 1500;
        TravelMgr.Instance?.GetNormalBuff((AdvBuff)1000);
    }
    public override void InitCard(InitBoard board)
    {
        if (board == null) return;
        CardUI c;
        for (int i = 0; i < 3; i++) { c = board.CreateCard((PlantType)227, true); if (c != null) c.fullCD = 7.5f; }
        for (int i = 0; i < 5; i++) { c = board.CreateCard((PlantType)256, true); if (c != null) c.theSeedCost = 200; }
        for (int i = 0; i < 2; i++) { c = board.CreateCard((PlantType)253, true); if (c != null) c.fullCD = 7.5f; }
        for (int i = 0; i < 2; i++) { c = board.CreateCard((PlantType)250, true); if (c != null) c.fullCD = 30f; }
        board.PreSelect((PlantType)245);
        board.PreSelect((PlantType)229);
    }
}
