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

public class ScaryPot2 : ScaryPotLevel
{
    public override int EmptyColumns => 2;
    public override int GreenCount => 2;
    protected override ChallengeLevel Level => (ChallengeLevel)103;
    public override string Name => "砸罐子2";
    public override int NumberOfColumns => 8;
    public override int NumberOfRows => 5;
    public override List<PlantType> Plants => new List<PlantType> { (PlantType)1108, (PlantType)1053, (PlantType)1063, (PlantType)1152, (PlantType)1038, (PlantType)1115, (PlantType)1113, (PlantType)1037, (PlantType)25, (PlantType)1041, (PlantType)1164, (PlantType)1167, (PlantType)1107, (PlantType)1107, (PlantType)1108, (PlantType)1039, (PlantType)1073, (PlantType)1039, (PlantType)1074, (PlantType)1168 };
    public override List<ZombieType> Zombies => new List<ZombieType> { (ZombieType)109, (ZombieType)35, (ZombieType)4, (ZombieType)4, (ZombieType)10, (ZombieType)15, (ZombieType)15, (ZombieType)104, (ZombieType)0, (ZombieType)0, (ZombieType)34, (ZombieType)32, (ZombieType)28, (ZombieType)28, (ZombieType)24, (ZombieType)30, (ZombieType)21, (ZombieType)8, (ZombieType)114, (ZombieType)111 };

    public ScaryPot2() { }
}
