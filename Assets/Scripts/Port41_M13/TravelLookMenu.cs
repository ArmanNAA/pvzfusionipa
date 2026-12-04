using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class TravelLookMenu : BaseMenu
{
    public static TravelLookMenu Instance;
    public TextMeshProUGUI treasureText;
    public GameObject investButton;
    public bool showAll;
    // Older fixtures can still resolve the member while they migrate to the live windows.
    public ModeInventoryPanel Browser => null;
    public int ResultCount => filtered.Count;

    private TravelLookBuff[] windows;
    private UIButton previousPage;
    private UIButton nextPage;
    private TravelRogueTooltip tooltip;
    private List<ModeInventoryPanel.Entry> entries = new List<ModeInventoryPanel.Entry>();
    private List<ModeInventoryPanel.Entry> filtered = new List<ModeInventoryPanel.Entry>();
    private string category = string.Empty;
    private int page;

    protected override void Awake()
    {
        base.Awake();
        Instance = this;
        var container = transform.Find("Buffs");
        windows = container != null ? container.GetComponentsInChildren<TravelLookBuff>(true)
            : GetComponentsInChildren<TravelLookBuff>(true);
        var buttons = GetComponentsInChildren<UIButton>(true);
        previousPage = buttons.FirstOrDefault(button => Calls(button, nameof(LastPage)));
        nextPage = buttons.FirstOrDefault(button => Calls(button, nameof(NextPage)));
        if (container != null) container.gameObject.SetActive(true);
        for (int i = 0; i < windows.Length; i++)
        {
            int slot = i;
            windows[i].clickEvent ??= new UnityEvent();
            windows[i].clickEvent.AddListener(() => ShowDetails(slot));
        }
        RefreshOwnedEntries();
    }

    public void SetEntries(IEnumerable<ModeInventoryPanel.Entry> source)
    {
        entries = source?.Where(entry => entry != null).ToList() ?? new List<ModeInventoryPanel.Entry>();
        ApplyFilter();
    }

    public void LastPage() => MovePage(-1);
    public void NextPage() => MovePage(1);

    public void LookBuff(string type)
    {
        if (!UIModalInput.CanReceive(this)) return;
        category = Enum.TryParse(type, true, out BuffType parsed)
            ? ModeInventorySources.CategoryFor(parsed) : type ?? string.Empty;
        page = 0;
        ApplyFilter();
    }

    public override void OnHide() => tooltip?.Hide();
    public override void OnBackEnter() => RefreshOwnedEntries();

    private int PageSize => Mathf.Max(1, windows?.Length ?? 0);
    private int LastPageIndex => Mathf.Max(0, (filtered.Count - 1) / PageSize);

    private void MovePage(int offset)
    {
        if (!UIModalInput.CanReceive(this)) return;
        int next = Mathf.Clamp(page + offset, 0, LastPageIndex);
        if (next == page) return;
        page = next;
        RenderPage();
    }

    private void ApplyFilter()
    {
        filtered = entries.Where(entry => category.Length == 0 || entry.Category == category).ToList();
        page = Mathf.Clamp(page, 0, LastPageIndex);
        RenderPage();
    }

    private void RenderPage()
    {
        tooltip?.Hide();
        if (windows == null) return;
        for (int i = 0; i < windows.Length; i++)
        {
            int index = page * PageSize + i;
            var window = windows[i];
            window.Clear();
            bool available = index < filtered.Count;
            window.gameObject.SetActive(available);
            if (!available) continue;
            var entry = filtered[index];
            var buff = ResolveBuff(entry);
            if (buff != null) window.SetBuff(buff);
            if (window.introduce != null) window.introduce.text = entry.Title;
        }
        if (previousPage != null) previousPage.Interactable = page > 0;
        if (nextPage != null) nextPage.Interactable = page < LastPageIndex;
    }

    private bool Calls(UIButton button, string method)
    {
        var callbacks = button.clickEvent;
        if (callbacks == null) return false;
        for (int i = 0; i < callbacks.GetPersistentEventCount(); i++)
            if (callbacks.GetPersistentTarget(i) == this && callbacks.GetPersistentMethodName(i) == method)
                return true;
        return false;
    }

    private static object ResolveBuff(ModeInventoryPanel.Entry entry)
    {
        if (!int.TryParse(entry.Id, out int id)) return null;
        switch (entry.Category)
        {
            case "植物解锁": return (TravelUnlocks)id;
            case "进阶词条": return (AdvBuff)id;
            case "究极词条": return (UltiBuff)id;
            case "负面词条": return (TravelDebuff)id;
            case "投资词条": return (InvestBuff)id;
            default: return null;
        }
    }

    private void ShowDetails(int slot)
    {
        if (!UIModalInput.CanReceive(this)) return;
        int index = page * PageSize + slot;
        if (slot < 0 || slot >= windows.Length || index >= filtered.Count) return;
        var window = windows[slot];
        var entry = filtered[index];
        // These data types already show their live description in TravelLookBuff.
        var travel = TravelMgr.Instance;
        if (travel != null && (window.buff is AdvBuff || window.buff is TravelDebuff
            || window.buff is UltiBuff ultimate && (travel.data?.GetBuffLevel(ultimate) ?? 1) < 2)) return;
        if (tooltip == null) tooltip = TravelRogueTooltip.Create(transform);
        tooltip.Show(entry.Title, entry.Description, window.transform as RectTransform);
    }

    private void RefreshOwnedEntries()
    {
        var config = TravelRogueConfig.Instance;
        var travel = TravelMgr.Instance?.data;
        var run = TravelRogueManager.Instance != null ? TravelRogueManager.Run : null;
        var entries = ModeInventorySources.Travel(config);
        if (!showAll && (travel != null || run != null))
        {
            var owned = new HashSet<(string category, string id)>();
            void Include<T>(IEnumerable<T> values, string category) where T : Enum
            {
                if (values == null) return;
                foreach (var value in values) owned.Add((category, Convert.ToInt64(value).ToString()));
            }
            Include(travel?.unlockedPlants, "植物解锁");
            Include(travel?.advBuffs, "进阶词条");
            Include(travel?.ultiBuffs, "究极词条");
            Include(travel?.ultiBuffs_lv2, "究极词条");
            Include(travel?.travelDebuffs, "负面词条");
            Include(travel?.investBuffs, "投资词条");
            Include(travel?.investmentBuffs, "投资词条");
            var equipped = run?.cards?.Where(card => card?.equipment != null).SelectMany(card => card.equipment);
            var items = ((IEnumerable<TravelRogueEquipmentId>)run?.inventory ?? Enumerable.Empty<TravelRogueEquipmentId>())
                .Concat(equipped ?? Enumerable.Empty<TravelRogueEquipmentId>()).ToHashSet();
            entries = entries.Where(item => owned.Contains((item.Category, item.Id))
                || (item.Category == "装备" && Enum.TryParse(item.Id, out TravelRogueEquipmentId id) && items.Contains(id)));
            if (run?.hexes != null)
                entries = entries.Concat(run.hexes.Distinct().Select(hex =>
                {
                    var definition = TravelRogueHexCatalog.Find(hex);
                    return new ModeInventoryPanel.Entry(hex.ToString(), definition?.name ?? hex.ToString(),
                        definition?.description ?? string.Empty, "海克斯", "");
                }));
        }
        SetEntries(entries);
        if (investButton != null)
            investButton.SetActive(travel?.Invest == true || run != null);
    }

    protected override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }
}
