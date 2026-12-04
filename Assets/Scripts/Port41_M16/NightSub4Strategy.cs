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

public class NightSub4Strategy : BaseLevelStrategy
{
    public NightSub4Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)22;
    public override int GetMaxWave() => 30;
    public override PlantType GetBasePlant() => (PlantType)9;
    public override SceneType GetSceneType() => (SceneType)1;
    public override string GetLevelName() => "星辉支线：我是僵尸";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)9 };
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.disableSelectCard = true;
        board.boardTag.disableSelectCard = true;
        board.boardTag.plantingZombie = true;
    }
    public override void InitCard(InitBoard board)
    {
        if (board == null) return;
        IZECard zc;
        zc = board.CreateCard((ZombieType)0, true); if (zc != null) zc.theZombieCost = 25;
        zc = board.CreateCard((ZombieType)2, true); if (zc != null) zc.theZombieCost = 50;
        zc = board.CreateCard((ZombieType)4, true); if (zc != null) zc.theZombieCost = 100;
        zc = board.CreateCard((ZombieType)9, true); if (zc != null) zc.theZombieCost = 125;
        zc = board.CreateCard((ZombieType)15, true); if (zc != null) zc.theZombieCost = 300;
        zc = board.CreateCard((ZombieType)16, true); if (zc != null) zc.theZombieCost = 400;
        zc = board.CreateCard((ZombieType)35, true); if (zc != null) zc.theZombieCost = 500;
        board.CreateCard((PlantType)1, true);
        board.CreateCard((PlantType)10, true);
        board.CreateCard((PlantType)8, true);
        board.CreateCard((PlantType)239, true);
    }
}
