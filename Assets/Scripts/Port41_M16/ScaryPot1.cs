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

public class ScaryPot1 : ScaryPotLevel
{
    public override int EmptyColumns => 4;
    public override int GreenCount => 2;
    protected override ChallengeLevel Level => (ChallengeLevel)102;
    public override string Name => "砸罐子";
    public override int NumberOfColumns => 5;
    public override int NumberOfRows => 5;
    public override List<PlantType> Plants => new List<PlantType> { (PlantType)0, (PlantType)0, (PlantType)0, (PlantType)0, (PlantType)0, (PlantType)1034, (PlantType)1034, (PlantType)1034, (PlantType)1034, (PlantType)1034, (PlantType)13, (PlantType)13, (PlantType)13, (PlantType)13, (PlantType)13 };
    public override List<ZombieType> Zombies => new List<ZombieType> { (ZombieType)0, (ZombieType)0, (ZombieType)0, (ZombieType)0, (ZombieType)0, (ZombieType)0, (ZombieType)4, (ZombieType)4, (ZombieType)4, (ZombieType)24 };

    public ScaryPot1() { }
}
