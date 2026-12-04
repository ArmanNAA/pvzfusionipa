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

public class BulletPoolManager : MonoBehaviour
{
    public static BulletPoolManager Instance;
    public Dictionary<BulletType, ObjectPool<Bullet>> pools = new Dictionary<BulletType, ObjectPool<Bullet>>();
    private Board board;

    public BulletPoolManager()
    {
    }
                    private void Awake()
    {
        Instance = this;
        board = Board.Instance;
        pools ??= new Dictionary<BulletType, ObjectPool<Bullet>>();
        foreach (BulletType bt in new[] { BulletType.Pea, BulletType.SnowPea, BulletType.FirePea_orange, BulletType.Cherry })
        {
            if (!pools.ContainsKey(bt))
            {
                BulletType captured = bt;
                pools[captured] = new ObjectPool<Bullet>(() => CreateBullet(captured), GetBullet, ReleaseBullet, DestoryBullet, false, 8, 64);
            }
        }
    }
    private Bullet CreateBullet(BulletType theBulletType)
    {
        var prefab = GameAPP.bulletPrefab[(int)theBulletType];
        if (prefab == null) return null;
        var go = UnityEngine.Object.Instantiate(prefab, board != null ? board.transform : transform);
        if (!go.TryGetComponent<Bullet>(out var b))
            b = go.AddComponent<Bullet>();
        b.theBulletType = (int)theBulletType;
        return b;
    }
    private void DestoryBullet(Bullet obj)
    {
        if (obj != null) UnityEngine.Object.Destroy(obj.gameObject);
    }
    private void GetBullet(Bullet obj)
    {
        if (obj != null) obj.gameObject.SetActive(true);
    }
    private void ReleaseBullet(Bullet obj)
    {
        if (obj != null) obj.gameObject.SetActive(false);
    }
}
