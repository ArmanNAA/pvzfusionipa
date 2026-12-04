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

public class ZumaBall : MonoBehaviour
{
    public enum BallStatus
    {
    Moving = 0,
    OnShooter = 1,
    OnRoad = 2,
    Waiting = 3,
    }

    public enum BallType
    {
    BrownBall = 0,
    IronBall = 1,
    DarkBall = 2,
    HyponoBall = 3,
    BlueBall = 4,
    ExplodeBall = 5,
    }

    public float progress;
    public float lastProgress;
    public bool deleteFlag;
    public ZumaBall fallbackTarget;
    public Rigidbody2D rb;
    public BallType theBallType;
    public BallStatus theBallStatus;

    public ZumaBall Head
    {
        get
        {
            var cur = this;
            int g = 0;
            while (cur.Pre != null && g++ < 512) cur = cur.Pre;
            return cur;
        }
    }
    public ZumaBall Next { get; set; }
    public ZumaBall Pre { get; set; }
    public int SegmentIndex => Head != null && Zuma.Instance != null ? Zuma.Instance.ballSegmentList.IndexOf(Head) : 0;
    public ZumaBall Tail
    {
        get
        {
            var cur = this;
            int g = 0;
            while (cur.Next != null && g++ < 512) cur = cur.Next;
            return cur;
        }
    }

    public ZumaBall()
    {
    }
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }
    private void CheckOutOfScreen()
    {
        if (theBallStatus == BallStatus.Moving && (Mathf.Abs(transform.position.x) > 12f || Mathf.Abs(transform.position.y) > 8f))
            Die();
    }
    public void Die()
    {
        if (deleteFlag) return;
        deleteFlag = true;
        if (Zuma.Instance != null) Zuma.Instance.RemoveBallFromChain(this);
        if (Pre != null) Pre.Next = Next;
        if (Next != null) Next.Pre = Pre;
        Pre = null;
        Next = null;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
    public bool IsArriveFailHole()
    {
        return progress >= 0.99f;
    }
    public bool IsCross(Vector3 targetPos, float distance)
    {
        return Vector2.Distance(transform.position, targetPos) <= Mathf.Max(0.25f, distance);
    }
    public bool ISExitStartHole()
    {
        return progress > 0.03f;
    }
    public int SameColorCount(out List<ZumaBall> list)
    {
        list = new List<ZumaBall> { this };
        var p = Pre;
        int g = 0;
        while (p != null && p.theBallType == theBallType && g++ < 256)
        {
            list.Insert(0, p);
            p = p.Pre;
        }
        var n = Next;
        g = 0;
        while (n != null && n.theBallType == theBallType && g++ < 256)
        {
            list.Add(n);
            n = n.Next;
        }
        return list.Count;
    }
    private void Update()
    {
        if (GameAPP.theGameStatus != 0) return;
        CheckOutOfScreen();
    }
}
