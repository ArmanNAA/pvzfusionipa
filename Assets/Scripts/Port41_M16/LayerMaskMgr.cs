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

public class LayerMaskMgr
{
    public static LayerMask plantBulletExclude;
    public static LayerMask zombieBulletExclude;
    public static LayerMask dreamBulletExclude;
    public static LayerMask plantExclude;
    public static LayerMask zombieExclude;
    public static LayerMask hypnoZombieExclude;
    public static LayerMask BulletLayer;
    public static LayerMask ZombieBulletLayer;
    public static LayerMask DreamInclude;

    public LayerMaskMgr()
    {
    }
    public static void InitLayer()
    {
        BulletLayer = LayerMask.GetMask("Bullet");
        ZombieBulletLayer = LayerMask.GetMask("ZombieBullet");
        plantBulletExclude = LayerMask.GetMask("Plant", "TorchWood");
        zombieBulletExclude = LayerMask.GetMask("Zombie");
        plantExclude = LayerMask.GetMask("Plant");
        zombieExclude = LayerMask.GetMask("Zombie");
        hypnoZombieExclude = LayerMask.GetMask("Zombie");
        dreamBulletExclude = LayerMask.GetMask("Bullet", "ZombieBullet");
        DreamInclude = LayerMask.GetMask("Plant", "Zombie");
    }
}
