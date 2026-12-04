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

public class ScaryPot3 : ScaryPotLevel
{
    public override int EmptyColumns => 2;
    public override int GreenCount => 2;
    protected override ChallengeLevel Level => (ChallengeLevel)115;
    public override string Name => "连锁反应";
    public override int NumberOfColumns => 8;
    public override int NumberOfRows => 5;
    public override List<PlantType> Plants => new List<PlantType> { (PlantType)1098, (PlantType)1098, (PlantType)1094, (PlantType)1094, (PlantType)1096, (PlantType)1173, (PlantType)13, (PlantType)13, (PlantType)1116, (PlantType)1149, (PlantType)1108, (PlantType)1108, (PlantType)1127, (PlantType)1107, (PlantType)1177, (PlantType)1177, (PlantType)243, (PlantType)21, (PlantType)32, (PlantType)1116 };
    public override List<ZombieType> Zombies => new List<ZombieType> { (ZombieType)24, (ZombieType)24, (ZombieType)24, (ZombieType)24, (ZombieType)24, (ZombieType)30, (ZombieType)30, (ZombieType)30, (ZombieType)30, (ZombieType)30, (ZombieType)109, (ZombieType)109, (ZombieType)111, (ZombieType)111, (ZombieType)28, (ZombieType)28, (ZombieType)10, (ZombieType)16, (ZombieType)112, (ZombieType)31 };

    public ScaryPot3() { }
}
