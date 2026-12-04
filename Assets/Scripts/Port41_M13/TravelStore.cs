using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class TravelStore : BaseMenu
{
    public static TravelStore Instance;
    public List<TravelStoreWindow> buyPlantWindows = new List<TravelStoreWindow>();
    public List<TravelStoreWindow> buyBuffWindows = new List<TravelStoreWindow>();
    public List<TextMeshProUGUI> pointText = new List<TextMeshProUGUI>();
    public List<TextMeshProUGUI> refreshText = new List<TextMeshProUGUI>();
    public GameObject investTextContainer;
    public TextMeshProUGUI investText;
    public TextMeshProUGUI investTextshadow;
    public RectTransform textContent;
    [SerializeField] private int refreshCount;

    public Action RefreshOffers { get; set; }
    public Action AdvanceRound { get; set; }
    private Board ownerBoard;
    private TravelMgr ownerTravel;
    private TravelData ownerData;
    private bool closed;

    private bool OwnsRun => ownerBoard != null && ownerTravel != null && ownerData != null
        && Board.Instance == ownerBoard && TravelMgr.Instance == ownerTravel && ownerTravel.data == ownerData;

    private int RemainingShopRefreshes
    {
        get
        {
            int budget = ownerTravel.HasNormalBuff((int)AdvBuff.合理投资) ? 6 : 3;
            if (GameAPP.developerMode) return 1000000;
            if (ownerData.travelProcess == TravelProcess.Fast) budget *= 3;
            if (Lawnf.TravelCurse()) budget *= 2;
            return Mathf.Max(0, budget - refreshCount);
        }
    }

    protected override void Awake()
    {
        base.Awake();
        Instance = this;
        var container = transform.Find("Buffs");
        if (container != null) container.gameObject.SetActive(true);
        var board = Board.Instance;
        var travel = TravelMgr.Instance;
        if (board != null && board.boardTag.isTravel && travel != null && travel.data != null)
        {
            ownerBoard = board;
            ownerTravel = travel;
            ownerData = travel.data;
            ownerData.usePoint = false;
            if (Lawnf.TravelCurse() && ownerData.curseStoreVisitCount < int.MaxValue)
                ownerData.curseStoreVisitCount++;
            RefreshOffers = RollBuffOffers;
            ApplyRefreshInvestments();
            RollBuffOffers();
            UpdateInvestText();
            return;
        }
        var config = Resources.Load<TravelRogueConfig>("data/TravelRogueConfig");
        SetOffers(ModeInventorySources.Travel(config).Where(entry => entry.Category == "装备"));
    }

    public void SetOffers(IEnumerable<ModeInventoryPanel.Entry> offers)
    {
        BindWindows(buyPlantWindows, Array.Empty<object>());
        BindWindows(buyBuffWindows, offers?.Cast<object>() ?? Array.Empty<object>());
        UpdateInvestText();
    }
    public void Exit()
    {
        if (closed || !UIModalInput.CanReceive(this)) return;
        if (OwnsRun && Lawnf.TravelHell())
        {
            int elapsed = ownerBoard.theCurrentSurvivalRound;
            bool leader = !ownerData.Invest || (elapsed % 3 == 0 && elapsed < (ownerData.invest_challenge ? 21 : 15));
            if (leader)
            {
                if (TravelBuffMenu.ShowLeaderReward(ownerBoard, ownerTravel, FinishExit))
                    return;
            }
            else if (ShowInvestPenalties()) return;
        }
        FinishExit();
    }

    private void FinishExit()
    {
        if (closed) return;
        closed = true;
        var next = AdvanceRound;
        AdvanceRound = null;
        bool resume = ownerData == null || OwnsRun;
        if (OwnsRun && !ownerData.usePoint && Lawnf.TravelInvest(InvestBuff.存款回报))
            AddExtraRefreshes(6);
        PopMenu();
        if (resume) next?.Invoke();
    }

    private bool ShowInvestPenalties()
    {
        var route = ownerTravel.TravelPackage;
        IEnumerable<TravelDebuff> candidates = route?.Debuffs != null ? route.Debuffs
            : ownerTravel.GetDebuffPool().Where(buff => (int)buff < 3000);
        var pool = candidates.Where(buff => !ownerTravel.HasDebuff((int)buff))
            .Distinct().ToList();
        if (pool.Count == 0) return false;
        var prefab = Resources.Load<GameObject>("ui/prefabs/MultipleChoiceMenu3");
        if (!(PushPrefab(prefab) is MultipleChoiceMenu3 menu)) return true;
        int remaining = ownerData.invest_challenge ? 2 : 1;
        menu.AllowGenericClose = false;
        menu.SetCloseOnSelect(false);
        void Roll()
        {
            var options = pool.OrderBy(_ => UnityEngine.Random.value).Take(3).Select(buff =>
                new MultipleChoiceMenu3.Option
                {
                    title = buff.ToString(), text = ownerTravel.GetText(buff),
                    zombie = TravelDictionary.debuffData.TryGetValue(buff, out var info) ? info.Item2 : ZombieType.Nothing,
                    click = () =>
                    {
                        if (!OwnsRun || !pool.Remove(buff)) return;
                        ownerTravel.GetDebuff(buff);
                        if (--remaining > 0 && pool.Count > 0) Roll();
                        else
                        {
                            menu.PopMenu();
                            FinishExit();
                        }
                    }
                }).ToList();
            menu.SetContent("选择僵尸词条", $"还需选择 {remaining} 个词条", options, null);
        }
        Roll();
        return true;
    }

    private void RollBuffOffers()
    {
        if (!OwnsRun) return;
        BindWindows(buyPlantWindows, ownerTravel.GetUnlocksPool().Distinct().OrderBy(_ => UnityEngine.Random.value).Cast<object>());
        var buffs = ownerTravel.GetAdvancedBuffPool(true).Cast<object>()
            .Concat(ownerTravel.GetUltiBuffPool().Cast<object>()).Distinct().ToList();
        BindWindows(buyBuffWindows, DrawBuffs(buffs));
    }

    private IEnumerable<object> DrawBuffs(List<object> pool)
    {
        while (pool.Count > 0)
        {
            int index = ownerTravel.GetBuffPoolIndex(pool);
            object offer = pool[index];
            pool.RemoveAt(index);
            yield return offer;
        }
    }

    private void BindWindows(IEnumerable<TravelStoreWindow> windows, IEnumerable<object> offers)
    {
        if (windows == null) return;
        using var rows = offers.GetEnumerator();
        foreach (var window in windows)
        {
            if (window == null) continue;
            window.Clear();
            bool available = rows.MoveNext() && rows.Current != null;
            window.gameObject.SetActive(available);
            if (!available) continue;
            if (rows.Current is ModeInventoryPanel.Entry entry)
            {
                window.buff = entry;
                window.set = true;
                window.canBuy = entry.Select != null;
                window.SetDescription($"{entry.Title}\n{entry.Description}");
                window.UpdateButtonText(window.canBuy ? "选择" : "查看", Color.white);
            }
            else
            {
                window.SetType(rows.Current);
            }
        }
    }

    public override void OnBackEnter() => UpdateInvestText();

    public void RefreshBuff()
    {
        if (closed || !UIModalInput.CanReceive(this) || RefreshOffers == null) return;
        if (ownerData != null)
        {
            if (!OwnsRun) return;
            if (!GameAPP.developerMode)
            {
                if (RemainingShopRefreshes > 0) refreshCount++;
                else if (ownerData.extraRefreshCount > 0) ownerData.Refresh();
                else
                {
                    GameAPP.PlaySound(26);
                    return;
                }
            }
            ApplyRefreshInvestments();
        }
        else refreshCount++;
        RefreshOffers();
        UpdateInvestText();
    }

    public void SelectBuff(TravelStoreWindow window) => SelectBuff(window, false);

    private void SelectBuff(TravelStoreWindow window, bool confirmed)
    {
        if (closed || window == null || !window.gameObject.activeInHierarchy || !window.set || window.sold
            || (!buyPlantWindows.Contains(window) && !buyBuffWindows.Contains(window))
            || !UIModalInput.CanReceive(this)) return;
        if (window.buff is ModeInventoryPanel.Entry entry)
        {
            if (window.canBuy && entry.Select != null)
            {
                window.sold = true;
                entry.Select();
            }
            return;
        }
        if (!OwnsRun || !window.canBuy || window.cost < 0 || ownerBoard.thePoints < window.cost)
        {
            GameAPP.PlaySound(26);
            return;
        }
        bool curse = Lawnf.TravelCurse();
        if (IsRestrictedCost(GetBaseCost(window.buff, curse), curse))
        {
            GameAPP.PlaySound(26);
            return;
        }
        Action purchase = null;
        switch (window.buff)
        {
            case AdvBuff buff when ownerData.advBuffs?.Contains(buff) != true:
                purchase = () => ownerTravel.GetNormalBuff(buff);
                break;
            case UltiBuff ultimate when ownerData.GetBuffLevel(ultimate) == 0:
                purchase = () => ownerTravel.GetUltiBuff(ultimate);
                break;
            case TravelUnlocks plant when ownerData.unlockedPlants?.Contains(plant) != true:
                purchase = () => ownerTravel.UnlockPlant(plant);
                break;
        }
        if (purchase == null) return;

        if (!confirmed && curse && GetBaseCost(window.buff, true) >= 10000)
        {
            var offer = window.buff;
            int price = window.cost;
            var prefab = Resources.Load<GameObject>("ui/prefabs/ConfirmMenu");
            if (PushPrefab(prefab) is ConfirmMenu dialog)
            {
                dialog.SetTitle($"花费 {price} 积分购买该词条？其他昂贵词条将会涨价。");
                if (dialog.activeButton != null)
                {
                    dialog.activeButton.clickEvent ??= new UnityEngine.Events.UnityEvent();
                    dialog.activeButton.clickEvent.AddListener(() =>
                    {
                        dialog.PopMenu();
                        if (this != null && OwnsRun && window != null && Equals(window.buff, offer)
                            && window.cost == price) SelectBuff(window, true);
                    });
                }
            }
            return;
        }
        window.sold = true;
        ownerData.usePoint = true;
        ownerBoard.thePoints -= window.cost;
        purchase();
        UpdateInvestText();
    }

    private void ApplyRefreshInvestments()
    {
        if (Lawnf.TravelInvest(InvestBuff.概率事件) && UnityEngine.Random.Range(0, 100) < 45)
            AddExtraRefreshes(1);
        if (Lawnf.TravelInvest(InvestBuff.淘宝积分))
            ownerBoard.GetPoint(500f, false, false, null, true);
    }

    private void AddExtraRefreshes(int count)
    {
        ownerData.extraRefreshCount = (int)Math.Min(int.MaxValue, (long)ownerData.extraRefreshCount + count);
    }

    private bool IsRestrictedCost(int baseCost, bool curse) =>
        baseCost > 15000 && (curse || ownerData.invest_challenge);

    private int GetBaseCost(object offer, bool curse)
    {
        switch (offer)
        {
            case TravelUnlocks _: return curse ? 5000 : 2000;
            case UltiBuff _: return ownerData.Invest ? 4000 : 5000;
            case AdvBuff advanced:
                if (ownerData.Invest && (int)advanced < 1000) return 3000;
                return advanced switch
                {
                    AdvBuff.连连看 or AdvBuff.真毁 => 8000,
                    AdvBuff.升级 or AdvBuff.生命偷取 or AdvBuff.净化
                        or AdvBuff.Curse_倒反天罡 or AdvBuff.UltimateSunNut or AdvBuff.SuperHypnoDoom_sp => 10000,
                    AdvBuff.爽快射击 or AdvBuff.定时炸弹 or AdvBuff.电力相生
                        or AdvBuff.星神合一 or AdvBuff.火力全开 or AdvBuff.星月护符 or AdvBuff.永寂新星
                        or AdvBuff.无限火力 or AdvBuff.小小作战 or AdvBuff.元素反应 or AdvBuff.星火燎原
                        or AdvBuff.Curse_巨人杀手 or AdvBuff.Curse_诅咒之力 or AdvBuff.Curse_贪婪诅咒 => 15000,
                    AdvBuff.排山倒海 => 16000,
                    AdvBuff.绝对力量 or AdvBuff.过载 or AdvBuff.腐化
                        or AdvBuff.我是传奇 or AdvBuff.力量会给予希望 or AdvBuff.超新星爆发 => 20000,
                    _ => ownerTravel.IsMini(advanced) ? 15000 : 5000,
                };
            default: return 0;
        }
    }

    public void UpdateInvestText()
    {
        bool ownsRun = OwnsRun;
        int value = ownsRun ? Mathf.RoundToInt(ownerBoard.thePoints) : EvolutionEconomy.GetMoney();
        int remaining = ownsRun ? RemainingShopRefreshes : 0;
        int extra = ownsRun ? Mathf.Max(0, ownerData.extraRefreshCount) : 0;
        bool canRefresh = RefreshOffers != null && (ownerData == null || (ownsRun && (remaining > 0 || extra > 0)));
        foreach (var label in pointText)
            if (label != null) label.text = $"当前积分：{value}";
        foreach (var label in refreshText)
            if (label != null) label.text = ownerData == null ? "刷新" : $"刷新（{remaining}）（+{extra}）";
        var refresh = transform.Find("Refresh")?.GetComponent<UIButton>();
        if (refresh != null) refresh.Interactable = canRefresh;

        bool invest = ownsRun && ownerData.Invest;
        if (investTextContainer != null) investTextContainer.SetActive(invest);
        if (invest)
        {
            int count = ownerData.investmentBuffs?.Count ?? 0;
            if (investText != null) investText.text = $"已持有投资词条：{count}";
            if (investTextshadow != null) investTextshadow.text = $"已持有投资词条：{count}";
        }
        if (!ownsRun) return;
        bool curse = Lawnf.TravelCurse();
        int expensiveBought = curse && ownerData.advBuffs != null
            ? ownerData.advBuffs.Count(buff => GetBaseCost(buff, curse) >= 10000) : 0;
        foreach (var window in buyPlantWindows.Concat(buyBuffWindows))
        {
            if (window == null || !window.set) continue;
            int baseCost = GetBaseCost(window.buff, curse);
            bool disallowed = IsRestrictedCost(baseCost, curse);
            if (!window.sold)
            {
                long price = baseCost;
                if (!disallowed && curse && baseCost > 0 && !(window.buff is TravelUnlocks))
                {
                    long scale = 10L + Math.Max(0, ownerData.curseStoreVisitCount);
                    if (baseCost >= 10000) scale += 10L * expensiveBought;
                    price = Math.Min(int.MaxValue, price * scale / 10);
                }
                if (!disallowed && ownerData.travelProcess == TravelProcess.Fast) price /= 4;
                window.cost = (int)price;
            }
            window.canBuy = !window.sold && !disallowed;
            var label = window.sold ? "已售出" : disallowed ? "过于昂贵" : $"{window.cost} 积分";
            bool affordable = window.canBuy && ownerBoard.thePoints >= window.cost;
            window.UpdateButtonText(label, affordable ? Color.white : new Color32(255, 110, 110, 255));
        }
    }

    protected override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }
}
