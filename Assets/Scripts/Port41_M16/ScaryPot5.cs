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

public class ScaryPot5 : ScaryPotLevel
{
    public override int EmptyColumns => 2;
    public override int GreenCount => 3;
    public override int HypnoCount => 1;
    protected override ChallengeLevel Level => (ChallengeLevel)176;
    public override string Name => "绝对火力";
    public override int NumberOfColumns => 8;
    public override int NumberOfRows => 5;
    public override List<PlantType> Plants => new List<PlantType> { (PlantType)1054, (PlantType)1054, (PlantType)1149, (PlantType)1149, (PlantType)1149, (PlantType)20, (PlantType)20, (PlantType)1075, (PlantType)1075, (PlantType)1075, (PlantType)1075, (PlantType)1075, (PlantType)1161, (PlantType)1161, (PlantType)1161, (PlantType)1179, (PlantType)1179, (PlantType)1229, (PlantType)1231, (PlantType)1150 };
    public override List<ZombieType> Zombies => new List<ZombieType> { (ZombieType)35, (ZombieType)123, (ZombieType)122, (ZombieType)124, (ZombieType)36, (ZombieType)0, (ZombieType)0, (ZombieType)2, (ZombieType)2, (ZombieType)2, (ZombieType)21, (ZombieType)21, (ZombieType)4, (ZombieType)4, (ZombieType)4, (ZombieType)8, (ZombieType)8, (ZombieType)8, (ZombieType)33, (ZombieType)33 };

    public ScaryPot5() { }
    public override void OnBoardStart(Board board)
    {
        base.OnBoardStart(board);
        InGameText.Instance?.ShowText("魅惑罐子一定开出魅惑僵尸", 8f, -400f);
    }
}
