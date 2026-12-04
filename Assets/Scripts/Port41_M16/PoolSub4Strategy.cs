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

public class PoolSub4Strategy : BaseLevelStrategy
{
    public PoolSub4Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)34;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)14;
    public override SceneType GetSceneType() => (SceneType)2;
    public override string GetLevelName() => "星辉支线：泳池传送带";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)2, (ZombieType)4, (ZombieType)17, (ZombieType)19, (ZombieType)16, (ZombieType)18, (ZombieType)14 };
    public override List<PlantType> GetConveyPlants() => new List<PlantType> { (PlantType)14, (PlantType)14, (PlantType)14, (PlantType)14, (PlantType)0, (PlantType)0, (PlantType)12, (PlantType)12, (PlantType)12, (PlantType)18, (PlantType)1073 };
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.cardBank = false;
        board.disableSelectCard = true;
        board.boardTag.disableSelectCard = true;
        board.boardTag.isConvey = true;
        board.newZombieWaveCountDown = 3f;
    }
}
