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

public class Random1Strategy : BaseLevelStrategy
{
    public Random1Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)1001;
    public override int GetMaxWave() => 100;
    public override PlantType GetBasePlant() => (PlantType)1;
    public override SceneType GetSceneType() => (SceneType)2;
    public override string GetLevelName() => "星辉番外篇：随机植物VS随机僵尸";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)105, (ZombieType)110 };
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.disableSelectCard = true;
        board.boardTag.disableSelectCard = true;
        board.cardBank = true;
        board.boardTag.isSuperRandom = true;
        board.theSun = 1000;
    }
    public override void InitCard(InitBoard board)
    {
        if (board == null) return;
        board.CreateCard((PlantType)256, true);
        board.CreateCard((PlantType)245, true);
        var p200 = board.CreateCard((PlantType)256, true);
        if (p200 != null) { p200.theSeedCost = 200; p200.plantAction += p => { if (p is Present pr) pr.minCost = 200; }; }
        var p300 = board.CreateCard((PlantType)256, true);
        if (p300 != null) { p300.theSeedCost = 300; p300.plantAction += p => { if (p is Present pr) pr.minCost = 300; }; }
        var p400 = board.CreateCard((PlantType)256, true);
        if (p400 != null) { p400.theSeedCost = 400; p400.plantAction += p => { if (p is Present pr) pr.minCost = 400; }; }
        var pUlti = board.CreateCard((PlantType)256, true);
        if (pUlti != null) { pUlti.theSeedCost = 2000; pUlti.plantAction += p => { if (p is Present pr) pr.ulti = true; }; }
        board.CreateCard((PlantType)250, true);
    }
}
