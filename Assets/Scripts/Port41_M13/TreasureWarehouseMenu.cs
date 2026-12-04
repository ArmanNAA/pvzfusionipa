using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TreasureWarehouseMenu : BaseMenu
{
    public static TreasureWarehouseMenu Instance;
    public List<TreasureCard> cards = new List<TreasureCard>();
    public Transform library;
    public GameObject samplePage;
    public TextMeshProUGUI quickSellText;
    public bool quickSell;
    // Retain the old fixture surface until callers migrate to the visible card list.
    public ModeInventoryPanel Browser => null;
    public int ResultCount { get; private set; }

    private int page;

    protected override void Awake()
    {
        base.Awake();
        Instance = this;
        if (TreasureManager.Instance == null && TreasureMainMenu.Instance == null)
            TreasureData.LoadLocalProgress();
        LoadInventory();
    }

    private void LoadInventory()
    {
        foreach (var card in cards)
        {
            if (card == null) continue;
            card.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(card.gameObject);
            else DestroyImmediate(card.gameObject);
        }
        cards.Clear();

        var stored = TreasureData.treasureCards ?? new List<TreasureCardData>();
        var matches = stored.Where(card => card != null && !card.inGraden
            && (!quickSell || !card.equiped)).ToList();
        ResultCount = matches.Count;
        int pageSize = PageSize();
        page = Mathf.Clamp(page, 0, Mathf.Max(0, (matches.Count - 1) / pageSize));
        if (samplePage != null)
        {
            samplePage.SetActive(true);
            foreach (var data in matches.Skip(page * pageSize).Take(pageSize))
            {
                var card = TreasureCard.Spawn(samplePage.transform);
                if (card == null) break;
                data.Load(card);
                card.theStatus = TreasureCard.Status.WareHouse;
                card.Selected = selected =>
                {
                    if (!UIModalInput.CanReceive(this)) return;
                    if (quickSell) ConfirmSale(selected.data);
                    else ConfirmEquipment(selected.data);
                };
                cards.Add(card);
            }
        }
        SetPageButton("LastPage", page > 0);
        SetPageButton("Nextpage", (page + 1) * pageSize < matches.Count);
        var money = transform.Find("Money")?.GetComponent<TMP_Text>();
        if (money != null) money.text = $"秘境币 {TreasureData.treasureMoney}";
        UpdateSellLabel();
    }

    private int PageSize()
    {
        if (samplePage == null || !samplePage.TryGetComponent<GridLayoutGroup>(out var grid)) return 1;
        var bounds = ((RectTransform)grid.transform).rect;
        int columns = Mathf.Max(1, Mathf.FloorToInt((bounds.width - grid.padding.horizontal + grid.spacing.x)
            / Mathf.Max(1, grid.cellSize.x + grid.spacing.x)));
        int rows = Mathf.Max(1, Mathf.FloorToInt((bounds.height - grid.padding.vertical + grid.spacing.y)
            / Mathf.Max(1, grid.cellSize.y + grid.spacing.y)));
        return Mathf.Min(48, columns * rows);
    }

    private void SetPageButton(string name, bool available)
    {
        var button = transform.Find(name)?.GetComponent<UIButton>();
        if (button != null) button.Interactable = available;
    }

    public override void OnBackEnter() => LoadInventory();
    public void EnterStore() => PushMenuUp("TreasureStoreMenu");
    public void LastPage() => MovePage(-1);
    public void NextPage() => MovePage(1);
    private void MovePage(int offset)
    {
        if (!UIModalInput.CanReceive(this)) return;
        int next = Mathf.Clamp(page + offset, 0, Mathf.Max(0, (ResultCount - 1) / PageSize()));
        if (next == page) return;
        page = next;
        LoadInventory();
    }

    public void FastSell(string rarity)
    {
        if (!UIModalInput.CanReceive(this) || !Enum.TryParse(rarity, true, out CardLevel level)) return;
        var inventory = TreasureData.treasureCards;
        if (inventory == null) return;
        var matches = inventory.Where(card => card != null && !card.equiped && !card.inGraden
            && TreasureData.GetCardLevel(card.thePlantType) == level).ToList();
        if (matches.Count == 0) return;

        var previous = inventory.ToList();
        int previousMoney = TreasureData.treasureMoney;
        int proceeds = matches.Sum(SalePrice);
        var sold = new HashSet<TreasureCardData>(matches);
        inventory.RemoveAll(sold.Contains);
        TreasureData.treasureMoney += proceeds;
        if (!TreasureData.SaveLocalProgress())
        {
            inventory.Clear();
            inventory.AddRange(previous);
            TreasureData.treasureMoney = previousMoney;
            GameAPP.PlaySound(26);
        }
        page = 0;
        LoadInventory();
    }

    public void QuickSell()
    {
        if (!UIModalInput.CanReceive(this)) return;
        quickSell = !quickSell;
        page = 0;
        LoadInventory();
    }

    private void UpdateSellLabel()
    {
        if (quickSellText != null) quickSellText.text = quickSell ? "退出出售" : "出售卡牌";
    }

    private static int SalePrice(TreasureCardData card) => card.maxDurability <= 1 ? 0
        : Mathf.FloorToInt(TreasureData.GetPlantCost(card.thePlantType) * (float)card.durability / card.maxDurability);

    private void ConfirmSale(TreasureCardData card)
    {
        if (card == null || card.inGraden || card.equiped || TreasureData.treasureCards?.Contains(card) != true) return;
        if (PushPrefab(Resources.Load<GameObject>("ui/prefabs/TreasureConfirmMenu")) is TreasureConfirmMenu confirm)
        {
            int price = SalePrice(card);
            confirm.confirmType = ConfirmType.Custom;
            confirm.customText = $"出售 {Lawnf.GetName(card.thePlantType)}，获得 {price} 秘境币？";
            confirm.customAction = () =>
            {
                var inventory = TreasureData.treasureCards;
                int index = inventory?.IndexOf(card) ?? -1;
                if (index < 0 || card.equiped || card.inGraden) return;
                inventory.RemoveAt(index);
                TreasureData.treasureMoney += price;
                if (TreasureData.SaveLocalProgress()) return;
                inventory.Insert(index, card);
                TreasureData.treasureMoney -= price;
            };
        }
    }

    private void ConfirmEquipment(TreasureCardData card)
    {
        if (card == null || card.inGraden || TreasureData.treasureCards?.Contains(card) != true) return;
        if (PushPrefab(Resources.Load<GameObject>("ui/prefabs/TreasureConfirmMenu")) is TreasureConfirmMenu confirm)
        {
            string action = card.equiped ? "卸下" : "装备";
            confirm.confirmType = ConfirmType.Custom;
            confirm.customText = $"{action} {Lawnf.GetName(card.thePlantType)}？\n耐久 {card.durability} / {card.maxDurability}";
            confirm.customAction = () =>
            {
                if (TreasureData.treasureCards?.Contains(card) == true && !TreasureData.ToggleEquipment(card))
                    GameAPP.PlaySound(26);
            };
        }
    }

    protected override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }
}
