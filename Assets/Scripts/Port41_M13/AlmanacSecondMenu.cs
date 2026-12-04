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

public class AlmanacSecondMenu : BaseMenu
{
    [Header("卡牌设置")]
    public RectTransform basicCardContent;
    public RectTransform basicCardHead;
    public Scrollbar cardScrollbar;
    [Header("生成以后的卡牌设置")]
    public List<AlmanacCardUI> cards = new List<AlmanacCardUI>();

    private const int CardsPerFrame = 12;
    private ScrollRect cardScroll;
    private Coroutine cardLoading;
    private Action<int> appendCard;
    private int nextCard;
    private int cardCount;
    private RectTransform cardGrid;

    protected void UseCardScroll()
    {
        if (basicCardContent == null) return;
        cardScroll = basicCardContent.GetComponentInParent<ScrollRect>(true);
        if (cardScroll != null) cardScroll.gameObject.SetActive(true);
    }

    protected void ReplaceCards<T>(GameObject prefab, RectTransform grid, IReadOnlyList<T> entries,
        Action<AlmanacCardUI, T> configure, Action<AlmanacCardUI> select)
    {
        StopCardLoading();
        foreach (var card in cards)
        {
            if (card == null) continue;
            card.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(card.gameObject);
            else DestroyImmediate(card.gameObject);
        }
        cards.Clear();
        nextCard = 0;
        cardGrid = grid;
        cardCount = prefab != null && grid != null ? entries.Count : 0;
        appendCard = index =>
        {
            var item = Instantiate(prefab, grid, false);
            if (!item.TryGetComponent<AlmanacCardUI>(out var card))
            {
                if (Application.isPlaying) Destroy(item);
                else DestroyImmediate(item);
                return;
            }
            configure(card, entries[index]);
            // The legacy card handles both press and click. The scroll view needs a
            // single release-based action to avoid opening a card during a swipe.
            card.enabled = card.onAlternateClick != null;
            if (!item.TryGetComponent<Button>(out var button))
                button = item.AddComponent<Button>();
            button.targetGraphic = item.GetComponent<Graphic>();
            if (button.targetGraphic == null) button.targetGraphic = card.background;
            if (button.targetGraphic != null) button.targetGraphic.raycastTarget = true;
            button.onClick.AddListener(() =>
            {
                if (!UIModalInput.CanReceive(button)) return;
                GameAPP.PlaySound(19);
                select(card);
            });
            cards.Add(card);
        };
        ResetCardScroll();
        if (nextCard == cardCount)
        {
            appendCard = null;
            ResizeCardScroll();
        }
        else if (Application.isPlaying)
            StartCardLoading();
        else
            AppendCardBatch(cardCount);
    }

    protected void ResetCardScroll()
    {
        if (cardScroll == null) return;
        cardScroll.StopMovement();
        cardScroll.verticalNormalizedPosition = 1f;
    }

    private void ResizeCardScroll()
    {
        if (cardGrid == null || basicCardContent == null || cardGrid == basicCardContent
            || !cardGrid.TryGetComponent<GridLayoutGroup>(out var layout))
            return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(cardGrid);
        float top = cardGrid.anchoredPosition.y + cardGrid.rect.height * (1f - cardGrid.pivot.y);
        float viewportHeight = cardScroll != null && cardScroll.viewport != null ? cardScroll.viewport.rect.height : 0f;
        basicCardContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            Mathf.Max(viewportHeight, Mathf.Max(0f, -top) + layout.preferredHeight));
    }

    private void AppendCardBatch(int end)
    {
        while (nextCard < end) appendCard(nextCard++);
        ResizeCardScroll();
        if (nextCard == cardCount) appendCard = null;
    }

    private IEnumerator LoadCards()
    {
        while (appendCard != null)
        {
            AppendCardBatch(Mathf.Min(cardCount, nextCard + CardsPerFrame));
            yield return null;
        }
        cardLoading = null;
    }

    private void StartCardLoading()
    {
        if (isActiveAndEnabled && cardLoading == null && appendCard != null)
            cardLoading = StartCoroutine(LoadCards());
    }

    private void StopCardLoading()
    {
        if (cardLoading == null) return;
        StopCoroutine(cardLoading);
        cardLoading = null;
    }

    private void OnEnable() => StartCardLoading();
    private void OnDisable() => StopCardLoading();
}
