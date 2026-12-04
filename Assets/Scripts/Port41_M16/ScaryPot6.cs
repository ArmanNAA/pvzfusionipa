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

public class ScaryPot6 : ScaryPotLevel
{
    public override int EmptyColumns => 2;
    public override int GreenCount => 2;
    public override int HypnoCount => 1;
    public override int ObsidianCount => 1;
    protected override ChallengeLevel Level => (ChallengeLevel)177;
    public override string Name => "有内鬼";
    public override int NumberOfColumns => 8;
    public override int NumberOfRows => 5;
    public override List<PlantType> Plants => new List<PlantType> { (PlantType)6, (PlantType)6, (PlantType)1035, (PlantType)1035, (PlantType)1065, (PlantType)1153, (PlantType)1153, (PlantType)1153, (PlantType)1153, (PlantType)1153, (PlantType)1065, (PlantType)1065, (PlantType)1308, (PlantType)1308, (PlantType)1308, (PlantType)1021, (PlantType)1021, (PlantType)1044, (PlantType)1021, (PlantType)1022 };
    public override List<ZombieType> Zombies => new List<ZombieType> { (ZombieType)8, (ZombieType)8, (ZombieType)15, (ZombieType)15, (ZombieType)15, (ZombieType)3, (ZombieType)3, (ZombieType)77, (ZombieType)114, (ZombieType)114, (ZombieType)4, (ZombieType)4, (ZombieType)2, (ZombieType)2, (ZombieType)21, (ZombieType)21, (ZombieType)9, (ZombieType)9, (ZombieType)109, (ZombieType)109 };

    public ScaryPot6() { }
}
