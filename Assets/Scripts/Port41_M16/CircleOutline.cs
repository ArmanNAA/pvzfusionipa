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

public class CircleOutline : Shadow
{
    [SerializeField]
    private int outlineWidth;

    public int OutlineWidth
    {
        get => outlineWidth;
        set
        {
            if (outlineWidth == value) return;
            outlineWidth = value;
            UpdateOutline();
        }
    }

    public CircleOutline()
    {
    }
    private void ApplyOutline(List<UIVertex> vertices, int startCount)
    {
        if (vertices == null || startCount <= 0) return;
        int radius = Mathf.Max(1, outlineWidth);
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI * 0.25f;
            // Each pass leaves the unshifted stream at the end of the list.
            int end = vertices.Count;
            ApplyShadowZeroAlloc(vertices, effectColor, end - startCount, end,
                Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
        }
    }
    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || vh == null) return;
        var verts = new List<UIVertex>();
        vh.GetUIVertexStream(verts);
        int cnt = verts.Count;
        ApplyOutline(verts, cnt);
        vh.Clear();
        vh.AddUIVertexTriangleStream(verts);
    }
    protected override void OnEnable()
    {
        base.OnEnable();
        UpdateOutline();
    }
    private void UpdateOutline()
    {
        if (graphic != null) graphic.SetVerticesDirty();
    }
}
