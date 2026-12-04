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

public class DaySub4Strategy : BaseLevelStrategy
{
    public DaySub4Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)10;
    public override int GetMaxWave() => 30;
    public override PlantType GetBasePlant() => (PlantType)3;
    public override SceneType GetSceneType() => (SceneType)0;
    public override string GetLevelName() => "星辉支线：随机植物VS随机僵尸";
    public override string GetLevelTip() => "只会随机出白天的植物和僵尸";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)105, (ZombieType)110 };
    public override List<PlantType> GetRandomPlantTypes() => new List<PlantType> { (PlantType)0, (PlantType)1, (PlantType)2, (PlantType)4, (PlantType)3, (PlantType)5 };
    public override List<ZombieType> GetRandomZombieTypes() => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)3, (ZombieType)4, (ZombieType)104 };
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.disableSelectCard = true;
        board.boardTag.disableSelectCard = true;
    }
}
