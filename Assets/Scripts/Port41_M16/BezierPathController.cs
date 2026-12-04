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

public class BezierPathController : MonoBehaviour
{
    public static BezierPathController Instance;
    public Transform t;
    public bool debug;
    public GameObject ballPrefab;
    public List<GameObject> controlPointList = new List<GameObject>();
    public int segmentsPerCurve;
    public float r;
    public List<Vector3> ballPointList = new List<Vector3>();
    public float distance;

    public BezierPathController()
    {
    }
    private void Awake()
    {
        Instance = this;
        if (segmentsPerCurve <= 0) segmentsPerCurve = 20;
        if (distance <= 0f) distance = 0.25f;
        EnsurePathPoints();
    }
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    internal void EnsurePathPoints()
    {
        if (ballPointList.Count > 1) return;
        var cps = new List<Vector3>();
        foreach (var cp in controlPointList) if (cp != null) cps.Add(cp.transform.position);
        if (cps.Count < 4)
        {
            cps.Clear();
            cps.Add(new Vector3(-7f, 2.8f, 0f));
            cps.Add(new Vector3(5.5f, 3.2f, 0f));
            cps.Add(new Vector3(6.2f, -2.6f, 0f));
            cps.Add(new Vector3(-4.5f, -2.5f, 0f));
        }
        ballPointList = GetDrawingPoints(cps, Mathf.Max(8, segmentsPerCurve));
    }
    public Vector3 GetPosition(float progress)
    {
        EnsurePathPoints();
        if (ballPointList.Count == 0) return Vector3.zero;
        if (ballPointList.Count == 1) return ballPointList[0];
        float tClamped = Mathf.Clamp01(progress);
        float scaled = tClamped * (ballPointList.Count - 1);
        int i0 = Mathf.Clamp(Mathf.FloorToInt(scaled), 0, ballPointList.Count - 2);
        return Vector3.Lerp(ballPointList[i0], ballPointList[i0 + 1], scaled - i0);
    }
    private Vector3 CalculateBezierPoint(float t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        float u = 1f - t;
        float tt = t * t;
        float uu = u * u;
        return uu * u * p0 + 3f * uu * t * p1 + 3f * u * tt * p2 + tt * t * p3;
    }
    private List<Vector3> GetDrawingPoints(List<Vector3> controlPoints, int segmentsPerCurve)
    {
        var pts = new List<Vector3>();
        if (controlPoints == null || controlPoints.Count < 4) return pts;
        int steps = Mathf.Max(4, segmentsPerCurve);
        for (int i = 0; i <= steps; i++)
            pts.Add(CalculateBezierPoint(i / (float)steps, controlPoints[0], controlPoints[1], controlPoints[2], controlPoints[3]));
        return pts;
    }
    private void OnDrawGizmos()
    {
    }
}
