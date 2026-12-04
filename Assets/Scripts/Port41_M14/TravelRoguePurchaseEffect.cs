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

public class TravelRoguePurchaseEffect : MaskableGraphic
{
    private const float gatherDuration = 0.2f;
    private const float flightDuration = 0.55f;
    private const float arrivalDuration = 0.1f;
    private const int particleCount = 28;
    private const int circleSegments = 32;
    private Vector2 origin;
    private Vector2 destination;
    private RectTransform target;
    private float elapsed;
    private int quality;

    public bool Playing { get; private set; }

    public TravelRoguePurchaseEffect()
    {
    }
    private static void Diamond(VertexHelper mesh, Vector2 center, float radius, float angle, Color tint)
    {
        if (mesh == null || radius <= 0.1f) return;
        int start = mesh.currentVertCount;
        float ca = Mathf.Cos(angle), sa = Mathf.Sin(angle);
        Vector2[] pts = { new Vector2(0f, radius), new Vector2(radius * 0.6f, 0f), new Vector2(0f, -radius), new Vector2(-radius * 0.6f, 0f) };
        for (int i = 0; i < 4; i++)
        {
            Vector2 p = new Vector2(pts[i].x * ca - pts[i].y * sa, pts[i].x * sa + pts[i].y * ca);
            mesh.AddVert(center + p, tint, Vector2.zero);
        }
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }
    private static void Disc(VertexHelper mesh, Vector2 center, float radius, Color tint, float edgeAlpha)
    {
        if (mesh == null || radius <= 0.1f) return;
        int start = mesh.currentVertCount;
        mesh.AddVert(center, tint, Vector2.zero);
        Color edge = tint; edge.a = edgeAlpha;
        for (int i = 0; i <= circleSegments; i++)
        {
            float a = i * Mathf.PI * 2f / circleSegments;
            mesh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, edge, Vector2.zero);
            if (i > 0) mesh.AddTriangle(start, start + i, start + i + 1);
        }
    }
    private void DrawOrb(VertexHelper mesh, Vector2 position, float radius, float alpha)
    {
        Disc(mesh, position, radius, Tint(0, alpha), 0f);
        Ring(mesh, position, radius * 1.25f, 3f, Tint(1, alpha * 0.8f));
    }
    private void DrawParticles(VertexHelper mesh)
    {
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, gatherDuration + flightDuration));
        Vector2 pos = FlightPosition(t);
        for (int i = 0; i < particleCount; i++)
        {
            float a = i * 0.7f + elapsed * 4f;
            float r = (1f - t) * 28f + 6f;
            Diamond(mesh, pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, 4f, a, Tint(i, 1f - t * 0.4f));
        }
    }
    private Vector2 FlightPosition(float progress)
    {
        float t = Mathf.Clamp01(progress);
        Vector2 ctrl = (origin + destination) * 0.5f + Vector2.up * 120f;
        float u = 1f - t;
        return u * u * origin + 2f * u * t * ctrl + t * t * destination;
    }
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!Playing) return;
        float total = gatherDuration + flightDuration + arrivalDuration;
        float p = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, total));
        DrawOrb(mesh, FlightPosition(p), 16f, 1f - p * 0.5f);
        DrawParticles(mesh);
    }
    public void Play(Vector3 sourceWorld, RectTransform targetRect, int cardQuality)
    {
        target = targetRect;
        quality = cardQuality;
        origin = Vector2.zero;
        if (Camera.main != null && rectTransform != null)
        {
            Vector2 sc = Camera.main.WorldToScreenPoint(sourceWorld);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, sc, null, out origin);
        }
        UpdateDestination();
        elapsed = 0f;
        Playing = true;
        raycastTarget = false;
        gameObject.SetActive(true);
        SetVerticesDirty();
    }
    private static Color QualityColor(int quality)
    {
        return TravelRoguePlant.QualityColor(quality);
    }
    private static void Ring(VertexHelper mesh, Vector2 center, float radius, float thickness, Color tint)
    {
        if (mesh == null || radius <= 0.1f) return;
        float r0 = Mathf.Max(0.1f, radius - thickness * 0.5f);
        float r1 = radius + thickness * 0.5f;
        int start = mesh.currentVertCount;
        for (int i = 0; i <= circleSegments; i++)
        {
            float a = i * Mathf.PI * 2f / circleSegments;
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            mesh.AddVert(center + dir * r0, tint, Vector2.zero);
            mesh.AddVert(center + dir * r1, tint, Vector2.zero);
            if (i > 0)
            {
                int b = start + (i - 1) * 2;
                mesh.AddTriangle(b, b + 1, b + 3);
                mesh.AddTriangle(b, b + 3, b + 2);
            }
        }
    }
    public void SetTarget(RectTransform targetRect)
    {
        target = targetRect;
        UpdateDestination();
    }
    public void Stop()
    {
        Playing = false;
        SetVerticesDirty();
        if (gameObject != null) gameObject.SetActive(false);
    }
    private Color Tint(int particle, float alpha)
    {
        Color c = QualityColor(quality);
        c.a = Mathf.Clamp01(alpha);
        return c;
    }
    private void Update()
    {
        if (!Playing) return;
        elapsed += Time.unscaledDeltaTime;
        UpdateDestination();
        SetVerticesDirty();
        if (elapsed >= gatherDuration + flightDuration + arrivalDuration) Stop();
    }
    private void UpdateDestination()
    {
        if (target == null || rectTransform == null) return;
        Rect r = target.rect;
        Vector3 worldCenter = target.TransformPoint(r.center);
        Vector3 localPt = rectTransform.InverseTransformPoint(worldCenter);
        destination = new Vector2(localPt.x, localPt.y);
    }
}
