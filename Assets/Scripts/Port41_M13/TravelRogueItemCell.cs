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
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using RouteConfig = PlantEvolution.PlantEvolutionConfigLoader.RouteConfig;
using StageConfig = PlantEvolution.PlantEvolutionConfigLoader.StageConfig;
using NumberField = GameLevel.EventNodes.EventDataEditorWindow.NumberField;
using AlmanacDataLoader = AlmanacData.AlmanacDataLoader;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;
using GameLevel.Abyss;
using GameLevel.RogueShooting;
using Core.RightMenu;
using RhythmGame;
using RhythmGameEditor;
using ZenGarden;
using OpenBLive.Runtime;
using AutoChess;
using UI;
using ButtonState = MainMenu.ButtonState;
using Product = HoverGardenPanel.Product;
using TaskType = TreasureTask.TaskType;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

public class TravelRogueItemCell : MonoBehaviour, IBeginDragHandler, IEventSystemHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, IPointerDownHandler
{
    [SerializeField]
    private Image icon;
    private TravelRoguePreparation owner;
    private bool dragged;
    private Image background;
    private ScrollRect scrolling;
    private float pressedAt;
    private int? pressedPointer;
    private bool hovered;
    private bool dragging;

    public TravelRogueEquipmentId Id { get; private set; }
    public int Index { get; private set; }
    public bool Tool { get; private set; }

    public TravelRogueItemCell()
    {
    }
    public void Bind(TravelRoguePreparation preparation)
    {
        owner = preparation;
        if (background == null) background = GetComponent<Image>();
        UISafeAreaAdapter.EnsureTouchTarget(background);
    }
    public virtual void OnBeginDrag(PointerEventData pointer)
    {
        if (pointer == null || pointer.pointerId != pressedPointer) return;
        dragged = true;
        pointer.eligibleForClick = false;
        if (pointer.pointerId >= 0 && Time.unscaledTime - pressedAt < 0.35f)
        {
            scrolling = GetComponentInParent<ScrollRect>();
            if (scrolling != null && scrolling.isActiveAndEnabled && scrolling.vertical)
            {
                scrolling.OnInitializePotentialDrag(pointer);
                scrolling.OnBeginDrag(pointer);
            }
            return;
        }
        if (Id != TravelRogueEquipmentId.None) owner?.BeginItemDrag(this, pointer);
    }
    private void OnDisable()
    {
        scrolling = null;
        pressedPointer = null;
        hovered = dragging = dragged = false;
        RefreshFrame();
    }
    public virtual void OnDrag(PointerEventData pointer)
    {
        if (pointer == null || pointer.pointerId != pressedPointer) return;
        if (scrolling != null) scrolling.OnDrag(pointer);
        else if (dragged) owner?.MoveDrag(pointer);
    }
    public virtual void OnDrop(PointerEventData pointer)
    {
        owner?.DropItem(this, pointer);
    }
    public virtual void OnEndDrag(PointerEventData pointer)
    {
        if (pointer == null || pointer.pointerId != pressedPointer) return;
        if (scrolling != null) scrolling.OnEndDrag(pointer);
        else owner?.FinishDrag(pointer);
        scrolling = null;
        pressedPointer = null;
    }
    public virtual void OnPointerClick(PointerEventData pointer)
    {
        if (pointer == null || pointer.pointerId != pressedPointer) return;
        pressedPointer = null;
        if (!dragged && pointer.button == PointerEventData.InputButton.Left)
            owner?.ClickItem(this);
    }
    public virtual void OnPointerDown(PointerEventData pointer)
    {
        if (pointer == null || pointer.button != PointerEventData.InputButton.Left
            || (pressedPointer.HasValue && (scrolling != null || dragging))) return;
        pressedPointer = pointer.pointerId;
        pressedAt = Time.unscaledTime;
        dragged = false;
    }
    public virtual void OnPointerEnter(PointerEventData pointer)
    {
        if (pointer != null && (Input.touchCount > 0 || pointer.pointerId >= 0)) return;
        hovered = true;
        RefreshFrame();
        if (owner != null) owner.HideTooltip();
        if (owner != null && Id != TravelRogueEquipmentId.None)
            owner.ShowItemTooltip(this);
    }
    public virtual void OnPointerExit(PointerEventData pointer)
    {
        hovered = false;
        RefreshFrame();
    }
    private void RefreshFrame()
    {
        if (icon != null) icon.color = dragging ? new Color(1f, 1f, 1f, 0.55f) : hovered ? new Color(0.8f, 1f, 0.8f) : Color.white;
    }
    public void Render(TravelRogueEquipmentId id, int index, Sprite sprite, bool tool)
    {
        Id = id;
        Index = index;
        Tool = tool;
        if (icon != null)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            icon.raycastTarget = false;
        }
        RefreshFrame();
    }
    public void SetDragging(bool value)
    {
        dragging = value;
        RefreshFrame();
    }
}
