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

public class TravelRogueCardSlot : MonoBehaviour, IBeginDragHandler, IEventSystemHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerClickHandler
{
    [SerializeField]
    private bool reserve;
    [SerializeField]
    private int index;
    private TravelRoguePreparation owner;
    private CardUI preview;
    private Image previewImage;
    private Image[] dropEdges;
    private bool dragged;
    private bool overflow;
    private TextMeshProUGUI caption;
    private Image background;
    private Color restingColor;
    private bool initialized;

    public TravelRogueCardData Card { get; private set; }
    public int Index => index;
    public bool Overflow => overflow;
    public CardUI Preview => preview;
    public bool Reserve => reserve;

    public TravelRogueCardSlot()
    {
    }
    public void Bind(TravelRoguePreparation preparation)
    {
        owner = preparation;
        EnsureView();
    }
    private void EnsureView()
    {
        if (initialized) return;
        initialized = true;
        background = GetComponent<Image>();
        if (background != null) restingColor = background.color;
        preview = GetComponentInChildren<CardUI>(true);
        caption = GetComponentInChildren<TextMeshProUGUI>(true);
        if (caption == null && transform is RectTransform)
        {
            var label = EvolutionCardPanel.MakeRect("Card name", transform);
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            label.offsetMin = label.offsetMax = Vector2.zero;
            caption = EvolutionCardPanel.MakeText(label, "", 20, Color.white, TextAlignmentOptions.Center);
        }
        if (caption != null) caption.raycastTarget = false;
        UISafeAreaAdapter.EnsureTouchTarget(background);
    }
    public virtual void OnBeginDrag(PointerEventData pointer)
    {
        dragged = Card != null;
        if (dragged) owner?.BeginDrag(this, pointer);
    }
    private void OnDisable()
    {
        dragged = false;
        SetDropHighlight(false);
    }
    public virtual void OnDrag(PointerEventData pointer)
    {
        if (dragged) owner?.MoveDrag(pointer);
    }
    public virtual void OnDrop(PointerEventData pointer)
    {
        owner?.Drop(this, pointer);
    }
    public virtual void OnEndDrag(PointerEventData pointer)
    {
        owner?.FinishDrag(pointer);
    }
    public virtual void OnPointerClick(PointerEventData pointer)
    {
        if (!dragged && pointer.button == PointerEventData.InputButton.Left)
            owner?.ClickCard(this);
    }
    public virtual void OnPointerDown(PointerEventData pointer)
    {
        dragged = false;
    }
    public virtual void OnPointerEnter(PointerEventData pointer)
    {
    }
    public virtual void OnPointerExit(PointerEventData pointer)
    {
    }
    public void Render(TravelRogueCardData card)
    {
        EnsureView();
        Card = card;
        if (caption != null)
            caption.text = card == null ? "" : AlmanacMgr.GetPlantName((int)card.plant) + "\n" + TravelRogueConfig.QualityName(card.quality);
    }
    public void SetDropHighlight(bool value)
    {
        if (background != null) background.color = value ? new Color(0.65f, 0.90f, 0.54f, 1f) : restingColor;
    }
    public void SetOverflowIndex(int slot)
    {
        overflow = true;
        reserve = false;
        index = slot;
    }
}
