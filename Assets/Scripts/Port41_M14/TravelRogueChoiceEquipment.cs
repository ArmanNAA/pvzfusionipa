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

public class TravelRogueChoiceEquipment : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
{
    private TravelRogueManager manager;
    private MultipleChoiceMenu3 menu;
    private TravelRogueEquipmentId equipment;
    private string source;
    private TravelRogueTooltip tooltip;

    public TravelRogueChoiceEquipment()
    {
    }
    public static void BuildCardEquipment(RectTransform parent, TravelRogueManager manager, TravelRogueCardData card)
    {
        if (parent == null || card?.equipment == null) return;
        card.EnsureEquipmentSources();
        for (int i = 0; i < card.equipment.Count; i++)
        {
            var id = card.equipment[i];
            if (id == TravelRogueEquipmentId.None) continue;
            string src = i < card.equipmentSources.Count ? card.equipmentSources[i] : string.Empty;
            bool ult = manager != null && manager.IsUltimateEquipment(id, src);
            var icon = TravelRogueItemVisual.CreateIcon(parent, id, false, ult);
            if (icon != null)
            {
                Place(icon, new Vector2(i * 38f, 0f), 34f);
                var hover = icon.gameObject.AddComponent<TravelRogueChoiceEquipment>();
                hover.manager = manager;
                hover.menu = parent.GetComponentInParent<MultipleChoiceMenu3>();
                hover.equipment = id;
                hover.source = src;
            }
        }
    }
    public static void BuildPreview(RectTransform parent, TravelRogueEquipmentId id, bool ultimate = false)
    {
        if (parent == null || id == TravelRogueEquipmentId.None) return;
        var icon = TravelRogueItemVisual.CreateIcon(parent, id, false, ultimate);
        if (icon != null) Place(icon, Vector2.zero, 42f);
    }
    private void HideTooltip()
    {
        if (tooltip != null) tooltip.Hide();
    }
    private void LateUpdate()
    {
        HideTooltip();
    }
    private void OnDestroy()
    {
        if (tooltip != null) Destroy(tooltip.gameObject);
        tooltip = null;
    }
    private void OnDisable()
    {
        HideTooltip();
    }
    public virtual void OnPointerEnter(PointerEventData pointer)
    {
        if (menu != null && menu.InputBlocked) return;
        if (tooltip == null) tooltip = TravelRogueTooltip.Create(transform);
        tooltip?.ShowEquipment(TravelRogueManager.ItemName(equipment), manager,
            new[] { equipment }, new[] { source }, transform as RectTransform);
    }
    public virtual void OnPointerExit(PointerEventData pointer)
    {
        HideTooltip();
    }
    private static void Place(RectTransform rect, Vector2 position, float size)
    {
        if (rect == null) return;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(size, size);
    }
}
