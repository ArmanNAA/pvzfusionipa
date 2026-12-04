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

public class TravelRogueCraftingOverlay : MonoBehaviour, IPointerClickHandler, IEventSystemHandler
{
    public sealed class Preview
    {
    public RectTransform rect;
    public TravelRogueItemCell target;
    public TravelRogueEquipmentId result;
    public RectTransform viewport;
    
    public Preview() { }
    
    }

    private RectTransform layer;
    private RectTransform panel;
    private RectTransform formula;
    private Image blocker;
    private Canvas canvas;
    private MultipleChoiceMenu3 menu;
    private TravelRoguePreparation owner;
    private Action confirm;
    private bool confirming;
    private int revision;
    private readonly List<Preview> previews = new List<Preview>();
    private readonly Dictionary<RectTransform, Vector2> buttonPositions = new Dictionary<RectTransform, Vector2>();
    private readonly Vector3[] corners;
    private RectTransform cardPreview;
    private TravelRogueEquipmentId cardPreviewResult;
    private bool cardPreviewUltimate;

    public bool Confirming => confirming;

    public TravelRogueCraftingOverlay()
    {
        corners = new Vector3[4];
    }
    private static void AddEvent(EventTrigger trigger, EventTriggerType type, UnityAction<BaseEventData> action)
    {
        if (trigger == null || action == null) return;
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(action);
        trigger.triggers.Add(entry);
    }
    private void BuildPanel()
    {
        if (panel != null) return;
        layer = MakeRect("OverlayLayer", transform);
        layer.anchorMin = Vector2.zero; layer.anchorMax = Vector2.one;
        layer.offsetMin = layer.offsetMax = Vector2.zero;
        var backdrop = MakeRect("Backdrop", layer);
        backdrop.anchorMin = Vector2.zero;
        backdrop.anchorMax = Vector2.one;
        backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
        blocker = backdrop.gameObject.AddComponent<Image>();
        blocker.color = new Color(0f, 0f, 0f, 0.45f);
        panel = MakeRect("CraftPanel", layer);
        panel.sizeDelta = new Vector2(420f, 220f);
        var bg = panel.gameObject.AddComponent<Image>();
        bg.color = new Color32(34, 48, 38, 245);
        formula = MakeRect("Formula", panel);
        formula.sizeDelta = new Vector2(380f, 80f);
        formula.anchoredPosition = new Vector2(0f, 20f);
        MakeButton("ConfirmButton", "合成", -85f, Confirm);
        MakeButton("CancelButton", "取消", 85f, Close);
    }
    private Vector2 Clamp(Vector2 position, Vector2 size)
    {
        if (layer == null) return position;
        Rect r = layer.rect;
        return new Vector2(
            Mathf.Clamp(position.x, r.xMin + size.x * 0.5f, r.xMax - size.x * 0.5f),
            Mathf.Clamp(position.y, r.yMin + size.y * 0.5f, r.yMax - size.y * 0.5f));
    }
    public void Close()
    {
        if (confirming && menu != null)
        {
            menu.SetInputBlocked(this, false);
            menu.SetPreviewsHidden(this, false);
        }
        confirming = false;
        confirm = null;
        if (panel != null) panel.gameObject.SetActive(false);
        if (blocker != null) blocker.gameObject.SetActive(false);
    }
    private void Confirm()
    {
        var cb = confirm;
        Close();
        cb?.Invoke();
    }
    public static TravelRogueCraftingOverlay Create(TravelRoguePreparation owner, MultipleChoiceMenu3 menu)
    {
        var host = menu != null ? menu.transform : (owner != null ? owner.transform : null);
        var r = MakeRect("TravelRogueCraftingOverlay", host);
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        var ov = r.gameObject.AddComponent<TravelRogueCraftingOverlay>();
        ov.owner = owner;
        ov.menu = menu;
        ov.canvas = host != null ? host.GetComponentInParent<Canvas>() : null;
        ov.BuildPanel();
        ov.Close();
        return ov;
    }
    private Preview CreatePreview()
    {
        var r = MakeRect($"Preview_{previews.Count}", layer);
        r.sizeDelta = new Vector2(48f, 48f);
        var p = new Preview { rect = r };
        previews.Add(p);
        return p;
    }
    public void HideCardResult()
    {
        if (cardPreview != null)
        {
            Destroy(cardPreview.gameObject);
            cardPreview = null;
        }
    }
    public void HidePreviews()
    {
        foreach (var p in previews)
        {
            p.target = null;
            if (p.rect != null) p.rect.gameObject.SetActive(false);
        }
    }
    private void MakeButton(string name, string label, float x, UnityAction action)
    {
        var r = MakeRect(name, panel);
        r.sizeDelta = new Vector2(140f, 44f);
        r.anchoredPosition = new Vector2(x, -75f);
        var img = r.gameObject.AddComponent<Image>();
        img.color = new Color32(72, 118, 84, 255);
        var btn = r.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        if (action != null) btn.onClick.AddListener(action);
        var t = MakeText("Label", r, label, 22);
        t.rectTransform.anchorMin = Vector2.zero;
        t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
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
    private static TextMeshProUGUI MakeText(string name, Transform parent, string value, int size)
    {
        var r = MakeRect(name, parent);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = value ?? string.Empty;
        t.fontSize = size;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }
    private void OnDisable()
    {
        Close();
        HidePreviews();
    }
    public virtual void OnPointerClick(PointerEventData pointer)
    {
        Close();
    }
    public void PositionPreviews()
    {
        foreach (var p in previews)
        {
            if (p?.rect == null || p.target == null || layer == null) continue;
            var tr = p.target.transform as RectTransform;
            if (tr == null) continue;
            tr.GetWorldCorners(corners);
            Vector3 center = (corners[0] + corners[2]) * 0.5f;
            bool visible = p.target.isActiveAndEnabled && (p.viewport == null
                || p.viewport.rect.Contains(p.viewport.InverseTransformPoint(center)));
            p.rect.gameObject.SetActive(visible);
            if (!visible) continue;
            Vector2 local = layer.InverseTransformPoint(center);
            p.rect.anchoredPosition = Clamp(local + new Vector2(0f, 36f), p.rect.sizeDelta);
        }
    }
    public void ShowCardResult(TravelRogueCardSlot target, TravelRogueEquipmentId result, bool ultimate)
    {
        if (target != null && cardPreview != null && cardPreview.parent == target.transform
            && cardPreviewResult == result && cardPreviewUltimate == ultimate) return;
        HideCardResult();
        if (target == null || result == TravelRogueEquipmentId.None) return;
        cardPreviewResult = result;
        cardPreviewUltimate = ultimate;
        cardPreview = TravelRogueItemVisual.CreateIcon(target.transform, result, false, ultimate);
        if (cardPreview != null)
        {
            cardPreview.sizeDelta = new Vector2(48f, 48f);
            cardPreview.anchoredPosition = new Vector2(0f, 36f);
            foreach (var graphic in cardPreview.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
        }
    }
    public void ShowConfirmation(TravelRogueEquipmentId first, TravelRogueEquipmentId second, TravelRogueEquipmentId result, Vector3 anchor, Action callback)
    {
        BuildPanel();
        HideCardResult();
        HidePreviews();
        transform.SetAsLastSibling();
        confirm = callback;
        confirming = true;
        if (menu != null)
        {
            menu.SetInputBlocked(this, true);
            menu.SetPreviewsHidden(this, true);
        }
        if (blocker != null) blocker.gameObject.SetActive(true);
        if (panel != null) panel.gameObject.SetActive(true);
        var t = formula != null ? formula.GetComponentInChildren<TextMeshProUGUI>() : null;
        if (t == null)
        {
            t = MakeText("Text", formula, "", 22);
        }
        t.rectTransform.anchorMin = Vector2.zero;
        t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
        t.alignment = TextAlignmentOptions.Center;
        t.text = $"{TravelRogueManager.ItemName(first)} + {TravelRogueManager.ItemName(second)} -> {TravelRogueManager.ItemName(result)}";
    }
    public void ShowPreviews(TravelRogueItemCell source, List<TravelRogueItemCell> targets)
    {
        HidePreviews();
        if (source == null || targets == null || confirming) return;
        int count = 0;
        transform.SetAsLastSibling();
        for (int i = 0; i < targets.Count; i++)
        {
            var tgt = targets[i];
            if (tgt == null || tgt == source || tgt.Tool || !tgt.isActiveAndEnabled) continue;
            var recipe = TravelRogueEquipmentCatalog.Match(source.Id, tgt.Id);
            if (recipe == null) continue;
            var p = count < previews.Count ? previews[count] : CreatePreview();
            count++;
            p.target = tgt;
            p.viewport = tgt.GetComponentInParent<ScrollRect>()?.viewport;
            if (p.result != recipe.result)
            {
                if (p.rect.childCount > 0) Destroy(p.rect.GetChild(0).gameObject);
                p.result = recipe.result;
                var icon = TravelRogueItemVisual.CreateIcon(p.rect, p.result);
                icon.sizeDelta = p.rect.sizeDelta;
            }
            p.rect.gameObject.SetActive(true);
        }
        PositionPreviews();
    }
    private void Update()
    {
        if (confirming && Input.GetKeyDown(KeyCode.Escape)) Close();
        if (previews.Count > 0) PositionPreviews();
    }
}
