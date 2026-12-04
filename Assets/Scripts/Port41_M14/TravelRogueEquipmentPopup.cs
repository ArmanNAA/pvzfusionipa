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

public class TravelRogueEquipmentPopup : MonoBehaviour, IPointerClickHandler, IEventSystemHandler
{
    private RectTransform layer;
    private RectTransform panel;
    private RectTransform content;
    private ScrollRect scroll;
    private TextMeshProUGUI title;
    private TextMeshProUGUI description;
    private TextMeshProUGUI section;
    private TextMeshProUGUI hint;
    private readonly List<RectTransform> entries = new List<RectTransform>();
    private readonly Vector3[] corners;
    private Canvas canvas;
    private MultipleChoiceMenu3 ownerMenu;

    public TravelRogueEquipmentPopup()
    {
        corners = new Vector3[4];
    }
    private static void AddLayout(RectTransform root, int padding, int spacing)
    {
        if (root == null) return;
        var layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(padding, padding, padding, padding);
        layout.spacing = spacing;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
    }
    private void Build()
    {
        if (panel != null) return;
        layer = MakeRect("Layer", transform);
        Pin(layer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var blocker = layer.gameObject.AddComponent<Image>();
        blocker.color = new Color(0f, 0f, 0f, 0.35f);
        panel = MakeRect("Panel", layer);
        panel.sizeDelta = new Vector2(460f, 320f);
        var bg = panel.gameObject.AddComponent<Image>();
        bg.color = new Color32(36, 48, 40, 245);
        var viewport = MakeRect("Viewport", panel);
        Pin(viewport, Vector2.zero, Vector2.one, new Vector2(12f, 12f), new Vector2(-12f, -12f));
        viewport.gameObject.AddComponent<RectMask2D>();
        var surface = viewport.gameObject.AddComponent<Image>();
        surface.color = Color.clear;
        content = MakeRect("Content", viewport);
        Pin(content, new Vector2(0f, 1f), Vector2.one, Vector2.zero, Vector2.zero);
        content.pivot = new Vector2(0.5f, 1f);
        AddLayout(content, 4, 8);
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        title = MakeText("Title", content, 28, Color.white);
        section = MakeText("Section", content, 22, Color.yellow);
        description = MakeText("Description", content, 22, new Color32(235, 228, 200, 255));
    }
    public static TravelRogueEquipmentPopup Create(Transform parent)
    {
        var rect = MakeRect("TravelRogueEquipmentPopup", parent);
        Pin(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var go = rect.gameObject;
        go.SetActive(false);
        var popup = go.AddComponent<TravelRogueEquipmentPopup>();
        popup.canvas = parent != null ? parent.GetComponentInParent<Canvas>() : null;
        popup.ownerMenu = parent != null ? parent.GetComponentInParent<MultipleChoiceMenu3>() : null;
        popup.Build();
        return popup;
    }
    public void Hide()
    {
        if (gameObject != null) gameObject.SetActive(false);
    }
    private RectTransform MakeEntry()
    {
        var r = MakeRect($"Entry_{entries.Count}", content);
        entries.Add(r);
        return r;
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
    private static TextMeshProUGUI MakeText(string name, Transform parent, int size, Color color)
    {
        var r = MakeRect(name, parent);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }
    private void OnDisable()
    {
        if (ownerMenu != null)
        {
            ownerMenu.SetInputBlocked(this, false);
            ownerMenu.SetPreviewsHidden(this, false);
        }
    }
    public virtual void OnPointerClick(PointerEventData pointer)
    {
        pointer?.Use();
        Hide();
    }
    private void Open(RectTransform element)
    {
        Build();
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        if (ownerMenu != null)
        {
            ownerMenu.SetInputBlocked(this, true);
            ownerMenu.SetPreviewsHidden(this, true);
        }
        if (scroll != null) { scroll.StopMovement(); content.anchoredPosition = Vector2.zero; }
        Place(element);
    }
    private static void Pin(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        if (rect == null) return;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
    private void Place(RectTransform element)
    {
        if (panel == null || element == null || layer == null) return;
        element.GetWorldCorners(corners);
        Vector3 mid = (corners[0] + corners[2]) * 0.5f;
        Vector2 local = layer.InverseTransformPoint(mid);
        Rect r = layer.rect;
        float x = Mathf.Clamp(local.x, r.xMin + 240f, r.xMax - 240f);
        float y = Mathf.Clamp(local.y + 40f, r.yMin + 170f, r.yMax - 170f);
        panel.anchoredPosition = new Vector2(x, y);
    }
    public void Show(TravelRogueManager manager, TravelRogueEquipmentId id, string source, RectTransform element)
    {
        Open(element);
        if (title != null) title.text = manager != null ? manager.EquipmentName(id, source) : TravelRogueManager.ItemName(id);
        if (description != null) description.text = manager != null ? manager.EquipmentDescription(id, source) : TravelRogueManager.ItemDescription(id);
        if (section != null) section.text = manager != null && manager.IsUltimateEquipment(id, source) ? "究极强化装备" : "装备";
    }
    public void ShowCard(TravelRogueManager manager, TravelRogueCardData card, RectTransform element)
    {
        if (card == null) return;
        Open(element);
        if (title != null) title.text = AlmanacMgr.GetPlantName((int)card.plant);
        if (description != null && manager != null)
        {
            card.EnsureEquipmentSources();
            var details = new List<string> { manager.CardDescription(card, false) };
            for (int i = 0; i < card.equipment.Count; i++)
            {
                var id = card.equipment[i];
                string source = card.equipmentSources[i];
                details.Add(manager.EquipmentName(id, source) + "\n" + manager.EquipmentDescription(id, source));
            }
            description.text = string.Join("\n\n", details);
        }
        if (section != null) section.text = $"品质 {TravelRogueConfig.QualityName(card.quality)}";
    }
    private void Update()
    {
        if (ownerMenu != null && !ownerMenu.isActiveAndEnabled) Hide();
    }
}
