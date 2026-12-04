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

public class SnowSub5Strategy : BaseLevelStrategy
{
    public SnowSub5Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)71;
    public override int GetMaxWave() => 30;
    public override PlantType GetBasePlant() => (PlantType)35;
    public override SceneType GetSceneType() => (SceneType)20;
    public override string GetLevelName() => "星辉支线：雪皇之怒";
    public override string GetLevelTip() => "危机预警：资源短缺";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)49, (ZombieType)50, (ZombieType)51, (ZombieType)84, (ZombieType)55, (ZombieType)85 };
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.boardTag.snowBoss = true;
        board.boardTag.lessSun = true;
        board.boardTag.lessMoney = true;
        board.theSun /= 2;
        board.theMoney /= 2;
    }
}
