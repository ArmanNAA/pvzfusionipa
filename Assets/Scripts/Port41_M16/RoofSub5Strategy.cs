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

public class RoofSub5Strategy : BaseLevelStrategy
{
    public RoofSub5Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)59;
    public override int GetMaxWave() => 30;
    public override PlantType GetBasePlant() => (PlantType)30;
    public override SceneType GetSceneType() => (SceneType)4;
    public override string GetLevelName() => "星辉支线：巨人之怒";
    public override string GetLevelTip() => "危机预警：资源短缺";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)35, (ZombieType)122, (ZombieType)124, (ZombieType)36, (ZombieType)123, (ZombieType)38, (ZombieType)39, (ZombieType)63 };
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.boardTag.lessSun = true;
        board.boardTag.lessMoney = true;
        board.theSun /= 2;
        board.theMoney /= 2;
    }
}
