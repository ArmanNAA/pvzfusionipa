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
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

public class TravelRogueShopHighlight : MaskableGraphic
{
    private const int cornerSegments = 8;
    private const int pointCount = 36;
    private const float cornerRadius = 12;
    private static readonly Color mergeColor;
    private readonly Vector2[] points = new Vector2[pointCount];
    private readonly Vector2[] normals = new Vector2[pointCount];
    private readonly float[] distances = new float[pointCount];
    private Rect pathRect;
    private float perimeter;

    public bool CanMerge { get; private set; }
    public bool Owned { get; private set; }

    static TravelRogueShopHighlight()
    {
        mergeColor = new Color(1f, 0.85f, 0.2f, 0.95f);
    }
    private void Band(VertexHelper mesh, float inner, float outer, Color innerColor, Color outerColor)
    {
        int start = mesh.currentVertCount;
        for (int i = 0; i <= pointCount; i++)
        {
            int idx = i % pointCount;
            mesh.AddVert(points[idx] + normals[idx] * inner, innerColor, Vector2.zero);
            mesh.AddVert(points[idx] + normals[idx] * outer, outerColor, Vector2.zero);
            if (i > 0) Connect(mesh, start + (i - 1) * 2);
        }
    }
    private static void Connect(VertexHelper mesh, int first)
    {
        mesh.AddTriangle(first, first + 1, first + 3);
        mesh.AddTriangle(first, first + 3, first + 2);
    }
    public static TravelRogueShopHighlight Create(RectTransform frame)
    {
        if (frame == null) return null;
        var go = new GameObject("ShopHighlight", typeof(RectTransform), typeof(TravelRogueShopHighlight));
        go.transform.SetParent(frame, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var hl = go.GetComponent<TravelRogueShopHighlight>();
        hl.raycastTarget = false;
        return hl;
    }
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        UpdatePath();
        Color col = CanMerge ? mergeColor : new Color(0.45f, 0.9f, 1f, 0.85f);
        Band(mesh, -2f, 3f, Tint(col, 0.85f), Tint(col, 0f));
        Trail(mesh, Mathf.Repeat(Time.unscaledTime * 0.4f, 1f));
    }
    private Vector2 PerimeterPoint(float progress, out Vector2 normal)
    {
        float p = Mathf.Repeat(progress, 1f);
        int idx = Mathf.Clamp(Mathf.FloorToInt(p * pointCount), 0, pointCount - 1);
        normal = normals[idx];
        return points[idx];
    }
    public void SetState(bool owned, bool canMerge)
    {
        Owned = owned;
        CanMerge = canMerge;
        SetVisible(owned || canMerge);
        SetVerticesDirty();
    }
    public void SetVisible(bool visible)
    {
        if (gameObject != null) gameObject.SetActive(visible);
    }
    private static void Spark(VertexHelper mesh, Vector2 center, float radius, Color tint)
    {
        int s = mesh.currentVertCount;
        mesh.AddVert(center + new Vector2(0f, radius), tint, Vector2.zero);
        mesh.AddVert(center + new Vector2(radius, 0f), tint, Vector2.zero);
        mesh.AddVert(center + new Vector2(0f, -radius), tint, Vector2.zero);
        mesh.AddVert(center + new Vector2(-radius, 0f), tint, Vector2.zero);
        mesh.AddTriangle(s, s + 1, s + 2);
        mesh.AddTriangle(s, s + 2, s + 3);
    }
    private static Color Tint(Color tint, float alpha)
    {
        tint.a = Mathf.Clamp01(alpha);
        return tint;
    }
    private void Trail(VertexHelper mesh, float phase)
    {
        if (mesh == null || points == null || points.Length == 0 || perimeter <= 0.01f) return;
        Vector2 pt = PerimeterPoint(Mathf.Repeat(phase, 1f), out var normal);
        Color32 c = (Color32)Tint(CanMerge ? mergeColor : color, 0.85f);
        int baseIdx = mesh.currentVertCount;
        mesh.AddVert(pt - normal * 4f, c, Vector2.zero);
        mesh.AddVert(pt + normal * 4f, c, Vector2.one);
        Vector2 pt2 = PerimeterPoint(Mathf.Repeat(phase + 0.04f, 1f), out var n2);
        mesh.AddVert(pt2 + n2 * 4f, c, Vector2.one);
        mesh.AddVert(pt2 - n2 * 4f, c, Vector2.zero);
        mesh.AddTriangle(baseIdx, baseIdx + 1, baseIdx + 2);
        mesh.AddTriangle(baseIdx, baseIdx + 2, baseIdx + 3);
        Spark(mesh, pt, 5f, c);
    }
    private void Update()
    {
        if (Owned || CanMerge) SetVerticesDirty();
    }
    private void UpdatePath()
    {
        if (rectTransform == null) return;
        pathRect = rectTransform.rect;
        float w = Mathf.Max(1f, pathRect.width);
        float h = Mathf.Max(1f, pathRect.height);
        perimeter = 2f * (w + h);
        for (int i = 0; i < pointCount; i++)
        {
            float d = perimeter * i / pointCount;
            distances[i] = d;
            if (d < w) { points[i] = new Vector2(pathRect.xMin + d, pathRect.yMin); normals[i] = Vector2.down; }
            else if (d < w + h) { points[i] = new Vector2(pathRect.xMax, pathRect.yMin + d - w); normals[i] = Vector2.right; }
            else if (d < 2f * w + h) { points[i] = new Vector2(pathRect.xMax - (d - w - h), pathRect.yMax); normals[i] = Vector2.up; }
            else { points[i] = new Vector2(pathRect.xMin, pathRect.yMax - (d - 2f * w - h)); normals[i] = Vector2.left; }
        }
    }
}
