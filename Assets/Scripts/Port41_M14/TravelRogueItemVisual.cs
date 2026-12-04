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

public static class TravelRogueItemVisual
{
    private static readonly Color surfaceColor;
    private static readonly Color hoverSurfaceColor;
    private static readonly Color borderColor;
    private static readonly Color hoverBorderColor;

    public static Image[] CreateFrame(RectTransform parent)
    {
        if (parent == null) return Array.Empty<Image>();
        var frameRect = MakeRect("ItemFrame", parent);
        Stretch(frameRect, 0f);
        var edges = new Image[4];
        Vector2[] mins = { new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 0f) };
        Vector2[] maxs = { new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
        Vector2[] sizes = { new Vector2(0f, 2f), new Vector2(0f, 2f), new Vector2(2f, 0f), new Vector2(2f, 0f) };
        for (int i = 0; i < 4; i++)
        {
            var e = MakeRect($"Edge{i}", frameRect);
            e.anchorMin = mins[i];
            e.anchorMax = maxs[i];
            e.sizeDelta = sizes[i];
            e.anchoredPosition = Vector2.zero;
            var img = e.gameObject.AddComponent<Image>();
            img.color = borderColor;
            img.raycastTarget = false;
            edges[i] = img;
        }
        return edges;
    }
    public static RectTransform CreateIcon(Transform parent, TravelRogueEquipmentId id, bool tool = false, bool ultimate = false)
    {
        var root = MakeRect("Item", parent);
        var bg = root.gameObject.AddComponent<Image>();
        bg.raycastTarget = false;
        var iconRect = MakeRect("Icon", root);
        var iconImg = iconRect.gameObject.AddComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        var edges = CreateFrame(root);
        Render(bg, iconImg, edges, id, tool, false, false);
        if (ultimate) UICornerMark.Set(iconImg, "究");
        return root;
    }
    public static bool HasBackground(TravelRogueEquipmentId id, bool tool)
    {
        var cfg = TravelRogueConfig.Instance;
        return cfg != null && cfg.Equipment(id) != null && !tool;
    }
    private static RectTransform MakeRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        if (parent != null)
        {
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
        }
        return (RectTransform)go.transform;
    }
    public static void Render(Image background, Image icon, Image[] edges, TravelRogueEquipmentId id, bool tool, bool hovered, bool dragging)
    {
        if (background != null)
            background.color = hovered || dragging ? hoverSurfaceColor : surfaceColor;
        if (icon != null)
        {
            icon.sprite = TravelRogueManager.Icon(id);
            icon.enabled = icon.sprite != null;
            icon.color = dragging ? new Color(1f, 1f, 1f, 0.7f) : Color.white;
            Stretch(icon.rectTransform, 4f);
        }
        if (edges != null)
        {
            var c = hovered ? hoverBorderColor : borderColor;
            foreach (var e in edges) if (e != null) e.color = c;
        }
    }
    private static void Stretch(RectTransform rect, float inset)
    {
        if (rect == null) return;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    static TravelRogueItemVisual()
    {
        surfaceColor = new Color32(45, 58, 49, 235);
        hoverSurfaceColor = new Color32(72, 92, 76, 250);
        borderColor = new Color32(186, 168, 120, 220);
        hoverBorderColor = new Color32(255, 224, 130, 255);
    }
}

