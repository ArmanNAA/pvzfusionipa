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

public class BoardLayer
{
    public class Layer<T>
    {
    private readonly Dictionary<T, int> zombieTypeCounter;
    private readonly int interval;
    private int typeCount;
    private readonly Dictionary<T, int> typeOffset;
    
    public Layer(int interval) { }
    
    public int GetNextSortingOrder(T type) { return 0; }
    
    }

    private readonly Layer<ZombieType> zombieLayer;
    private readonly Layer<BulletType> bulletLayer;

    public BoardLayer()
    {
    }
    public int GetBulletLayer(BulletType bulletType)
    {
        return bulletLayer != null ? bulletLayer.GetNextSortingOrder(bulletType) : 0;
    }
    public int GetZombieLayer(ZombieType zombieType)
    {
        return zombieLayer != null ? zombieLayer.GetNextSortingOrder(zombieType) : 0;
    }
}
