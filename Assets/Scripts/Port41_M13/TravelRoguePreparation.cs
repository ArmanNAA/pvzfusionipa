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

public class TravelRoguePreparation : MonoBehaviour
{
    public class HiddenItemGain
    {
    public CanvasGroup group;
    public float alpha;
    public bool interactable;
    public bool blocksRaycasts;
    public bool pending;
    
    public HiddenItemGain() { }
    
    }

    public class HiddenPurchaseCard
    {
    public CanvasGroup group;
    public float alpha;
    public bool pending;
    
    public HiddenPurchaseCard() { }
    
    }

    public class ItemGainFlight
    {
    public TravelRoguePurchaseEffect effect;
    public ItemGainEffect item;
    public CanvasGroup group;
    
    public ItemGainFlight() { }
    
    }

    public class PurchaseFlight
    {
    public TravelRoguePurchaseEffect effect;
    public TravelRogueCardData card;
    
    public PurchaseFlight() { }
    
    }

    private TravelRogueCraftingOverlay crafting;
    private TravelRogueCardSlot hoveredCard;
    [SerializeField]
    private RectTransform benchRoot;
    [SerializeField]
    private RectTransform activeRoot;
    [SerializeField]
    private TravelRogueSellZone sellZone;
    [SerializeField]
    private List<TravelRogueCardSlot> benchSlots = new List<TravelRogueCardSlot>();
    [SerializeField]
    private List<TravelRogueCardSlot> activeSlots = new List<TravelRogueCardSlot>();
    [SerializeField]
    private RectTransform equipmentRoot;
    [SerializeField]
    private RectTransform itemsRoot;
    [SerializeField]
    private RectTransform equipmentContent;
    [SerializeField]
    private RectTransform itemsContent;
    [SerializeField]
    private TravelRogueItemCell itemCellTemplate;
    [SerializeField]
    private TravelRogueCardSlot overflowSlot;
    [SerializeField]
    private RectTransform overflowRoot;
    private TravelRogueManager manager;
    private MultipleChoiceMenu3 menu;
    private GameObject preparationView;
    private RectTransform ghost;
    private TravelRogueCardSlot dragging;
    private TravelRogueItemCell draggingItem;
    private TravelRogueTooltip tooltip;
    private TravelRogueEquipmentPopup equipmentPopup;
    private readonly List<TravelRogueItemCell> equipmentCells = new List<TravelRogueItemCell>();
    private readonly List<TravelRogueItemCell> itemCells = new List<TravelRogueItemCell>();
    private readonly List<TravelRogueCardSlot> overflowSlots = new List<TravelRogueCardSlot>();
    private readonly List<TravelRogueShopHighlight> shopHighlights = new List<TravelRogueShopHighlight>();
    private int shopHighlightPage;
    private bool shopHighlightsVisible;
    private readonly Vector3[] corners;
    private readonly List<ItemGainEffect> pendingItemGains = new List<ItemGainEffect>();
    private readonly List<ItemGainFlight> itemGainFlights = new List<ItemGainFlight>();
    private readonly List<HiddenItemGain> hiddenItemGains = new List<HiddenItemGain>();
    private RectTransform purchaseEffectsRoot;
    private readonly List<TravelRoguePurchaseEffect> purchaseEffects = new List<TravelRoguePurchaseEffect>();
    private readonly List<PurchaseFlight> purchaseFlights = new List<PurchaseFlight>();
    private readonly List<HiddenPurchaseCard> hiddenPurchaseCards = new List<HiddenPurchaseCard>();
    private int? pointerId;
    private bool dragUsesTouchInput;
    private TravelRogueRunData dragRun;
    private TravelRogueCardData dragCard;
    private bool dragCardReserve;
    private TravelRogueEquipmentId dragItemId;
    private List<TravelRogueEquipmentId> dragItems;
    private int dragItemIndex;
    private string dragItemSource;

    private bool OwnsPreparation => manager != null && manager == TravelRogueManager.Instance
        && Visible && UIModalInput.CanReceive(this) && !TravelRogueManager.ShopInputBlocked;
    private bool CanInteract => OwnsPreparation && menu?.InputBlocked != true && crafting?.Confirming != true;
    private bool DragContactIsLive => !dragUsesTouchInput || (pointerId.HasValue
        && M16WorldPointer.TryRead(pointerId.Value, out _, out var phase) && phase != TouchPhase.Canceled);
    private bool CanContinueDrag => CanInteract && DragContactIsLive && DragSourceIsCurrent;
    private bool DragSourceIsCurrent => dragRun != null && TravelRogueManager.Run == dragRun
        && (dragging != null
            ? dragging.isActiveAndEnabled && dragging.Card == dragCard
                && dragRun.cards?.Contains(dragCard) == true && dragCard.reserve == dragCardReserve && dragCard.slot == dragging.Index
            : draggingItem != null && draggingItem.isActiveAndEnabled && draggingItem.Id == dragItemId
                && draggingItem.Index == dragItemIndex && dragItems == CurrentDragItems
                && (uint)dragItemIndex < (uint)(dragItems?.Count ?? 0)
                && dragItems[dragItemIndex] == dragItemId && CurrentItemSource == dragItemSource);
    private List<TravelRogueEquipmentId> CurrentDragItems => draggingItem.Tool ? dragRun.items : dragRun.inventory;
    private string CurrentItemSource => !draggingItem.Tool && dragRun.inventorySources != null
        && (uint)dragItemIndex < (uint)dragRun.inventorySources.Count
        ? dragRun.inventorySources[dragItemIndex] : null;

    private bool CardGainEffectsVisible => true;
    private bool GiftCardsVisible => true;
    private bool ItemGainEffectsVisible => true;
    public bool Visible => isActiveAndEnabled && preparationView != null && preparationView.activeInHierarchy;

    public TravelRoguePreparation()
    {
    }
    public void BeginDrag(TravelRogueCardSlot slot, PointerEventData pointer)
    {
        if (!CanInteract || pointerId.HasValue || slot?.Card == null
            || pointer == null || pointer.button != PointerEventData.InputButton.Left
            || TravelRogueManager.Run == null) return;
        CaptureDrag(pointer);
        dragging = slot;
        dragCard = slot.Card;
        dragCardReserve = dragCard.reserve;
        slot.SetDropHighlight(true);
        sellZone?.Show(manager.CardSellPrice(slot.Card.id));
    }
    public void BeginItemDrag(TravelRogueItemCell cell, PointerEventData pointer)
    {
        if (!CanInteract || pointerId.HasValue || cell == null || cell.Id == TravelRogueEquipmentId.None
            || pointer == null || pointer.button != PointerEventData.InputButton.Left
            || TravelRogueManager.Run == null) return;
        CaptureDrag(pointer);
        draggingItem = cell;
        dragItemId = cell.Id;
        dragItemIndex = cell.Index;
        dragItems = CurrentDragItems;
        dragItemSource = cell.Tool ? null : dragRun.InventorySourceAt(cell.Index);
        cell.SetDragging(true);
        HideTooltip();
        if (!cell.Tool)
            Crafting().ShowPreviews(cell, equipmentCells.Where(other => other != null && other != cell
                && other.isActiveAndEnabled).ToList());
    }
    private void CaptureDrag(PointerEventData pointer)
    {
        pointerId = pointer.pointerId;
        dragUsesTouchInput = pointer.pointerId >= 0 && M16WorldPointer.TryRead(pointer.pointerId, out _, out _);
        dragRun = TravelRogueManager.Run;
    }
    public void Bind(TravelRogueManager owner)
    {
        manager = owner;
        menu = GetComponentInParent<MultipleChoiceMenu3>();
        var group = menu != null ? menu.transform.Find("Preparation") : null;
        preparationView = group != null ? group.gameObject : menu != null && menu.gameObject != gameObject
            ? gameObject : null;
        foreach (var slot in benchSlots.Concat(activeSlots))
            if (slot != null) slot.Bind(this);
        if (sellZone != null)
        {
            sellZone.Bind(this);
            sellZone.Show(-1);
        }
        Refresh();
    }
    internal void SetVisible(bool visible)
    {
        if (!visible)
        {
            EndDrag();
            HideTooltip();
            HideEquipmentPopup();
            CloseCrafting();
        }
        if (preparationView != null)
            preparationView.SetActive(visible);
    }

    private void ClearItemGainEffects()
    {
        pendingItemGains.Clear();
        foreach (var f in itemGainFlights)
            if (f?.effect != null) f.effect.Stop();
        itemGainFlights.Clear();
        foreach (var h in hiddenItemGains) RestoreItemGain(h);
        hiddenItemGains.Clear();
    }
    private void ClearPurchaseEffects()
    {
        foreach (var f in purchaseFlights)
            if (f?.effect != null) f.effect.Stop();
        purchaseFlights.Clear();
        hiddenPurchaseCards.Clear();
    }
    public void ClickCard(TravelRogueCardSlot slot)
    {
        if (!CanInteract || pointerId.HasValue || slot?.Card == null) return;
        if (slot.Card.equipment?.Count > 0)
        {
            if (equipmentPopup == null) equipmentPopup = TravelRogueEquipmentPopup.Create(menu.transform);
            equipmentPopup.ShowCard(manager, slot.Card, (RectTransform)slot.transform);
        }
        else ShowCardTooltip(slot);
    }
    public void ClickItem(TravelRogueItemCell cell)
    {
        if (!CanInteract || pointerId.HasValue || cell == null || cell.Id == TravelRogueEquipmentId.None) return;
        if (!cell.Tool || !TravelRogueManager.IsChoiceItem(cell.Id))
        {
            ShowItemTooltip(cell);
            return;
        }
        var run = TravelRogueManager.Run;
        int index = cell.Index;
        var id = cell.Id;
        if (menu.PushPrefab(Resources.Load<GameObject>("ui/prefabs/ConfirmMenu")) is ConfirmMenu dialog)
        {
            dialog.SetTitle($"{TravelRogueManager.ItemName(id)}\n{TravelRogueManager.ItemDescription(id)}");
            if (dialog.activeButton == null) return;
            foreach (var label in dialog.activeButton.GetComponentsInChildren<TMP_Text>(true)) label.text = "打开";
            dialog.activeButton.clickEvent ??= new UnityEvent();
            dialog.activeButton.clickEvent.AddListener(() =>
            {
                dialog.PopMenu();
                if (CanInteract && run == TravelRogueManager.Run && (uint)index < (uint)(run?.items?.Count ?? 0)
                    && run.items[index] == id) manager.OpenChoiceItem(id, index);
            });
        }
    }
    private void CloseCrafting()
    {
        crafting?.Close();
        crafting?.HidePreviews();
    }
    private TravelRogueCraftingOverlay Crafting()
    {
        return crafting != null ? crafting : (crafting = TravelRogueCraftingOverlay.Create(this, menu));
    }
    private TravelRoguePurchaseEffect CreateGainEffect(Vector3 origin, RectTransform target, int quality)
    {
        if (purchaseEffectsRoot == null) purchaseEffectsRoot = transform as RectTransform;
        var fx = purchaseEffects.FirstOrDefault(e => e != null && !e.Playing);
        if (fx == null && purchaseEffectsRoot != null)
        {
            var go = new GameObject("GainEffect", typeof(RectTransform), typeof(TravelRoguePurchaseEffect));
            go.transform.SetParent(purchaseEffectsRoot, false);
            fx = go.GetComponent<TravelRoguePurchaseEffect>();
            purchaseEffects.Add(fx);
        }
        if (fx != null) fx.Play(origin, target, quality);
        return fx;
    }
    public bool Drop(TravelRogueCardSlot target, PointerEventData pointer)
    {
        if (!OwnsDrag(pointer) || !CanContinueDrag || target == null) return false;
        if (draggingItem != null && !draggingItem.Tool && target.Card != null
            && RequestCardCraft(target.Card, target.transform.position)) return true;
        bool changed = draggingItem != null ? manager.DropItemOnCard(draggingItem, target.Card)
            : dragging != null && target != dragging && manager.MoveCard(dragCardReserve, dragCard.slot, target.Card?.reserve ?? target.Reserve, target.Index);
        EndDrag();
        if (changed) Refresh();
        return changed;
    }
    public bool DropItem(TravelRogueItemCell target, PointerEventData pointer)
    {
        if (!OwnsDrag(pointer) || !CanContinueDrag || draggingItem == null || target == null
            || draggingItem == target || draggingItem.Tool || target.Tool) return false;
        return RequestInventoryCraft(draggingItem.Index, target.Index, target);
    }
    public void EndDrag()
    {
        crafting?.HidePreviews();
        crafting?.HideCardResult();
        dragging?.SetDropHighlight(false);
        draggingItem?.SetDragging(false);
        dragging = null;
        draggingItem = null;
        pointerId = null;
        dragUsesTouchInput = false;
        dragRun = null;
        dragCard = null;
        dragItems = null;
        dragItemSource = null;
        sellZone?.Show(-1);
    }
    internal void FinishDrag(PointerEventData pointer)
    {
        if (OwnsDrag(pointer)) EndDrag();
    }
    internal bool OwnsDrag(PointerEventData pointer) => pointer != null && pointerId == pointer.pointerId;
    internal void EnqueueItemGainEffect(ItemGainEffect item)
    {
        if (item == null) return;
        pendingItemGains.Add(item);
        RefreshItemGainEffects();
    }
    private void HideEquipmentPopup()
    {
        equipmentPopup?.Hide();
    }
    public void HideTooltip()
    {
        tooltip?.Hide();
    }
    public void HoverCard(TravelRogueCardSlot target)
    {
        hoveredCard = target;
        if (target?.Card != null) ShowCardTooltip(target);
        else HideTooltip();
    }
    public void HoverItem(TravelRogueItemCell target)
    {
        if (target != null && target.Id != TravelRogueEquipmentId.None) ShowItemTooltip(target);
        else HideTooltip();
    }
    private TravelRogueItemCell ItemGainCell(ItemGainEffect item)
    {
        if (item == null) return null;
        var list = item.tool ? itemCells : equipmentCells;
        return list.FirstOrDefault(c => c != null && c.gameObject.activeSelf && c.Id == item.id);
    }
    private void LateUpdate()
    {
        if (pointerId.HasValue && !CanContinueDrag) EndDrag();
    }
    public void LeaveCard(TravelRogueCardSlot target)
    {
        HideTooltip();
    }
    public void LeaveItem(TravelRogueItemCell target)
    {
        HideTooltip();
    }
    public void MoveDrag(PointerEventData pointer)
    {
        if (OwnsDrag(pointer) && !CanContinueDrag) EndDrag();
    }
    private void CancelPreparationInput()
    {
        EndDrag();
        HideTooltip();
    }
    private void OnDisable() => CancelPreparationInput();
    private void OnApplicationPause(bool paused)
    {
        if (paused) CancelPreparationInput();
    }
    private void OnApplicationFocus(bool focused)
    {
        if (!focused) CancelPreparationInput();
    }
    private void OnDestroy()
    {
        if (tooltip != null) Destroy(tooltip.gameObject);
    }
    public void PlayPurchaseEffect(Vector3 origin, TravelRogueCardData card, int quality)
    {
        var view = PurchaseCardView(card);
        if (view != null)
        {
            var fx = CreateGainEffect(origin, view.transform as RectTransform, quality);
            if (fx != null) purchaseFlights.Add(new PurchaseFlight { effect = fx, card = card });
        }
        RefreshPurchaseCards();
    }
    private CardUI PurchaseCardView(TravelRogueCardData card)
    {
        if (card == null) return null;
        return benchSlots.Concat(activeSlots).FirstOrDefault(s => s != null && s.Card == card)?.Preview;
    }
    private void RebuildItemGrids()
    {
        var run = TravelRogueManager.Run;
        RenderGrid(equipmentCells, equipmentContent, run?.inventory, false);
        RenderGrid(itemCells, itemsContent, run?.items, true);
    }
    public void Refresh()
    {
        if (manager == null) return;
        var cards = TravelRogueManager.Run?.cards;
        foreach (var slot in benchSlots.Concat(activeSlots))
            if (slot != null)
                slot.Render(cards?.Find(card => card != null && card.reserve == slot.Reserve && card.slot == slot.Index));
        RenderOverflowCards();
        RebuildItemGrids();
    }
    private void RefreshItemGainEffects()
    {
        for (int i = pendingItemGains.Count - 1; i >= 0; i--)
        {
            var item = pendingItemGains[i];
            var cell = ItemGainCell(item);
            if (cell != null)
            {
                var fx = CreateGainEffect(item.origin, cell.transform as RectTransform, item.quality);
                if (fx != null) itemGainFlights.Add(new ItemGainFlight { effect = fx, item = item });
                pendingItemGains.RemoveAt(i);
            }
        }
    }
    private void RefreshPurchaseCards()
    {
        for (int i = purchaseFlights.Count - 1; i >= 0; i--)
            if (purchaseFlights[i]?.effect == null || !purchaseFlights[i].effect.Playing)
                purchaseFlights.RemoveAt(i);
    }
    private void RefreshShopHighlights()
    {
        var run = TravelRogueManager.Run;
        if (run?.offers == null) return;
        for (int i = 0; i < shopHighlights.Count && i < run.offers.Count; i++)
        {
            var offer = run.offers[i];
            if (offer == null || shopHighlights[i] == null) continue;
            bool owned = run.cards != null && run.cards.Any(c => c != null && c.plant == offer.plant);
            bool canMerge = run.WouldMergeCard(offer);
            shopHighlights[i].SetState(owned, canMerge);
        }
    }
    private void RenderGrid(List<TravelRogueItemCell> cells, RectTransform content, List<TravelRogueEquipmentId> ids, bool tool)
    {
        if (content == null || itemCellTemplate == null) return;
        int count = ids?.Count ?? 0;
        while (cells.Count < count)
        {
            var cell = Instantiate(itemCellTemplate, content, false);
            cell.Bind(this);
            cells.Add(cell);
        }
        for (int i = 0; i < cells.Count; i++)
        {
            if (i < count) cells[i].Render(ids[i], i, TravelRogueManager.Icon(ids[i]), tool);
            cells[i].gameObject.SetActive(i < count);
        }
    }
    private void RenderOverflowCards()
    {
        var run = TravelRogueManager.Run;
        var over = run != null ? run.OverflowCards.ToList() : new List<TravelRogueCardData>();
        if (overflowRoot != null) overflowRoot.gameObject.SetActive(over.Count > 0);
        if (overflowSlot == null || overflowRoot == null) return;
        overflowSlot.gameObject.SetActive(false);
        while (overflowSlots.Count < over.Count)
        {
            var slot = Instantiate(overflowSlot, overflowRoot, false);
            slot.Bind(this);
            overflowSlots.Add(slot);
        }
        for (int i = 0; i < overflowSlots.Count; i++)
        {
            var slot = overflowSlots[i];
            slot.gameObject.SetActive(i < over.Count);
            if (i >= over.Count) continue;
            slot.SetOverflowIndex(over[i].slot);
            slot.Render(over[i]);
        }
    }

    private bool SameIngredient(TravelRogueRunData run, int index, TravelRogueEquipmentId id, string source)
    {
        return OwnsPreparation && run == TravelRogueManager.Run && (uint)index < (uint)run.inventory.Count
            && run.inventory[index] == id && run.InventorySourceAt(index) == source;
    }

    private bool RequestInventoryCraft(int first, int second, TravelRogueItemCell target)
    {
        var run = dragRun;
        var a = dragItemId;
        var b = target.Id;
        var recipe = TravelRogueEquipmentCatalog.Match(a, b);
        if (first == second || recipe == null || (uint)second >= (uint)run.inventory.Count
            || run.inventory[second] != b) return false;
        string sourceA = dragItemSource;
        string sourceB = run.InventorySourceAt(second);
        EndDrag();
        Crafting().ShowConfirmation(a, b, recipe.result, target.transform.position, () =>
        {
            if (SameIngredient(run, first, a, sourceA) && SameIngredient(run, second, b, sourceB)
                && manager.CombineInventoryItems(first, second)) Refresh();
        });
        return true;
    }

    private bool RequestCardCraft(TravelRogueCardData card, Vector3 anchor)
    {
        if (card.equipment == null || card.equipment.Count == 0) return false;
        var run = dragRun;
        var id = dragItemId;
        int index = dragItemIndex;
        string source = dragItemSource;
        var result = manager.PreviewEquipmentOnCard(card, index, out bool ultimate);
        card.EnsureEquipmentSources();
        int material = ultimate ? manager.PrismaticFusionSlot(card, index)
            : TravelRogueManager.CardEquipmentMaterial(card, id);
        if (material < 0 || result == TravelRogueEquipmentId.None) return false;
        var equipped = card.equipment[material];
        string equippedSource = card.equipmentSources[material];
        EndDrag();
        Crafting().ShowConfirmation(equipped, id, result, anchor, () =>
        {
            if (SameIngredient(run, index, id, source) && run.cards.Contains(card)
                && (uint)material < (uint)card.equipment.Count && card.equipment[material] == equipped
                && card.equipmentSources[material] == equippedSource
                && manager.PreviewEquipmentOnCard(card, index, out bool nowUltimate) == result && nowUltimate == ultimate
                && manager.EquipToCard(card, index))
                Refresh();
        });
        return true;
    }

    private static void RestoreItemGain(HiddenItemGain hidden)
    {
        if (hidden?.group == null) return;
        hidden.group.alpha = hidden.alpha;
        hidden.group.interactable = hidden.interactable;
        hidden.group.blocksRaycasts = hidden.blocksRaycasts;
        hidden.pending = false;
    }
    public bool SellDraggedCard()
    {
        var card = dragging?.Card;
        if (!CanContinueDrag || card == null) return false;
        EndDrag();
        if (!manager.SellPreparationCard(card.id)) return false;
        Refresh();
        return true;
    }
    public void ShowCardTooltip(TravelRogueCardSlot slot)
    {
        if (slot?.Card != null && manager != null)
            Tooltip().Show(AlmanacMgr.GetPlantName((int)slot.Card.plant), manager.CardDescription(slot.Card), (RectTransform)slot.transform);
    }
    public void ShowCraftTooltip(TravelRogueEquipmentId result, RectTransform anchor)
    {
        if (result == TravelRogueEquipmentId.None) return;
        Tooltip().Show(TravelRogueManager.ItemName(result), TravelRogueManager.ItemDescription(result), anchor);
    }
    public void ShowItemTooltip(TravelRogueItemCell cell)
    {
        if (cell == null || manager == null || cell.Id == TravelRogueEquipmentId.None) return;
        string source = cell.Tool ? null : TravelRogueManager.Run?.InventorySourceAt(cell.Index);
        Tooltip().Show(manager.EquipmentName(cell.Id, source), cell.Tool ? TravelRogueManager.ItemDescription(cell.Id)
            : manager.EquipmentDescription(cell.Id, source), (RectTransform)cell.transform);
    }
    private TravelRogueTooltip Tooltip()
    {
        return tooltip != null ? tooltip : tooltip = TravelRogueTooltip.Create(transform);
    }
    public bool TryGetCardGainOrigin(int optionIndex, out Vector3 position)
    {
        if (menu?.Windows != null && optionIndex >= 0 && optionIndex < menu.Windows.Count && menu.Windows[optionIndex] != null)
        {
            position = menu.Windows[optionIndex].transform.position;
            return true;
        }
        position = Vector3.zero;
        return false;
    }
    internal bool TryGetItemGainOrigin(int optionIndex, out Vector3 origin)
    {
        return TryGetCardGainOrigin(optionIndex, out origin);
    }
    public bool TryGetPurchaseOrigin(int offerIndex, out Vector3 position)
    {
        return TryGetCardGainOrigin(offerIndex, out position);
    }
    private void UpdateVisibility()
    {
        bool vis = TravelRogueManager.IsLevel && TravelRogueManager.Run != null;
        if (gameObject != null && gameObject.activeSelf != vis) gameObject.SetActive(vis);
    }
}
