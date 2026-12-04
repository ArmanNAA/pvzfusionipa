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

public class ScaryPot4 : ScaryPotLevel
{
    public override int EmptyColumns => 2;
    public override int GreenCount => 3;
    public override int ObsidianCount => 1;
    protected override ChallengeLevel Level => (ChallengeLevel)175;
    public override string Name => "不走寻常路";
    public override int NumberOfColumns => 8;
    public override int NumberOfRows => 5;
    public override List<PlantType> Plants => new List<PlantType> { (PlantType)1256, (PlantType)1256, (PlantType)1256, (PlantType)1085, (PlantType)1085, (PlantType)20, (PlantType)20, (PlantType)1074, (PlantType)1074, (PlantType)1074, (PlantType)1017, (PlantType)1017, (PlantType)1017, (PlantType)1017, (PlantType)1017, (PlantType)1107, (PlantType)1107, (PlantType)1107, (PlantType)1107, (PlantType)1107 };
    public override List<ZombieType> Zombies => new List<ZombieType> { (ZombieType)28, (ZombieType)28, (ZombieType)28, (ZombieType)75, (ZombieType)75, (ZombieType)25, (ZombieType)25, (ZombieType)25, (ZombieType)29, (ZombieType)29, (ZombieType)5, (ZombieType)5, (ZombieType)5, (ZombieType)59, (ZombieType)59, (ZombieType)61, (ZombieType)61, (ZombieType)61, (ZombieType)61, (ZombieType)61 };

    public ScaryPot4() { }
    public override void OnBoardStart(Board board)
    {
        base.OnBoardStart(board);
        InGameText.Instance?.ShowText("黑曜石罐子一定开出植物\n开出的植物获得无敌时间以及更多血量", 8f, -400f);
    }
}
