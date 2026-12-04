using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using PlantType = MixData.PlantType;

public class TravelBuffMenu : BaseMenu
{
    public GameObject cancelButton;
    public GameObject debuffHint;
    public bool leader;
    public bool withDebuff;
    public bool isDebuff;
    public int debuffNeedCount;
    public bool temp;

    private TravelBuffOptionButton[] windows;
    private List<MultipleChoiceMenu3.Option> options = new List<MultipleChoiceMenu3.Option>();
    private int page;
    private Action advanceRound;
    private bool completed;
    private bool selecting;
    private int positiveSelections;
    private int positiveLimit = 1;
    private Func<bool> ownsRound;
    private TravelMgr roundTravel;
    private Board roundBoard;
    public int MaxSelections { get; set; } = 1;
    public Action RefreshChoices { get; set; }
    public Action<IReadOnlyList<MultipleChoiceMenu3.Option>> ConfirmChoices { get; set; }
    private readonly HashSet<MultipleChoiceMenu3.Option> selected = new HashSet<MultipleChoiceMenu3.Option>();

    protected override void Awake()
    {
        base.Awake();
        windows = GetComponentsInChildren<TravelBuffOptionButton>(true);
        Render();
    }

    public void SetOptions(IEnumerable<MultipleChoiceMenu3.Option> source)
    {
        options = source?.Where(option => option != null).ToList() ?? new List<MultipleChoiceMenu3.Option>();
        page = 0;
        selected.Clear();
        Render();
    }

    public void GiveUpBuff()
    {
        if (completed || selecting || !UIModalInput.CanReceive(this)) return;
        if (ownsRound?.Invoke() == true && !isDebuff && withDebuff && debuffNeedCount > 0)
        {
            isDebuff = true;
            SetRoundOptions();
            return;
        }
        Quit();
    }

    public void Quit()
    {
        if (completed || !UIModalInput.CanReceive(this)) return;
        if (ownsRound?.Invoke() == true && isDebuff && debuffNeedCount > 0 && options.Count > 0)
        {
            GameAPP.PlaySound(26);
            return;
        }
        completed = true;
        var next = advanceRound;
        advanceRound = null;
        PopMenu();
        next?.Invoke();
    }

    public void AdvanceRoundOnCompletion(Action next) => advanceRound = next;

    public static bool ShowRoundRewards(Board board)
    {
        var travel = TravelMgr.Instance;
        if (travel == null || travel.data == null || board == null || Board.Instance != board ||
            UIResourcesLoader.Push<TravelBuffMenu>(UIType.TravelBuffMenu, out var menu) == null) return false;
        var data = travel.data;
        bool OwnsRun() => board != null && travel != null && Board.Instance == board
            && TravelMgr.Instance == travel && travel.data == data;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.OpenOptions;
        Time.timeScale = 0f;
        menu.roundTravel = travel;
        menu.roundBoard = board;
        menu.ownsRound = OwnsRun;
        bool curse = Lawnf.TravelCurse();
        menu.withDebuff |= curse || data.travelDifficulty == TravelDifficulty.Hell;
        menu.positiveLimit = curse ? 2 : 1;
        menu.AdvanceRoundOnCompletion(() =>
        {
            if (!OwnsRun()) return;
            void Resume()
            {
                if (OwnsRun()) ResumeTravel(board);
            }
            if (UIResourcesLoader.Push<TravelStore>(UIType.TravelStore, out var shop) != null)
                shop.AdvanceRound = Resume;
            else Resume();
        });
        menu.SetRoundOptions();
        return true;
    }

    internal static bool ShowLeaderReward(Board board, TravelMgr travel, Action next)
    {
        var data = travel.data;
        if (data == null || !AvailableDebuffs(travel, true).Any()
            || UIResourcesLoader.Push<TravelBuffMenu>(UIType.TravelBuffMenu, out var menu) == null)
            return false;
        menu.roundBoard = board;
        menu.roundTravel = travel;
        menu.ownsRound = () => board != null && Board.Instance == board
            && TravelMgr.Instance == travel && travel.data == data;
        menu.isDebuff = true;
        menu.leader = true;
        menu.debuffNeedCount = 1;
        menu.AdvanceRoundOnCompletion(next);
        menu.SetRoundOptions();
        return true;
    }

    private void SetRoundOptions()
    {
        var data = roundTravel.data;
        RefreshChoices = data.extraRefreshCount > 0 && !leader ? RefreshRoundOptions : null;
        SetOptions(GetChoices(roundTravel, ownsRound));
    }

    private void RefreshRoundOptions()
    {
        var data = roundTravel.data;
        if (selecting || ownsRound?.Invoke() != true || data.extraRefreshCount <= 0) return;
        var choices = GetChoices(roundTravel, ownsRound).ToList();
        if (choices.Count == 0) return;
        data.Refresh();
        if (Lawnf.TravelInvest(InvestBuff.淘宝积分))
            roundBoard.GetPoint(500f, false, false, null, true);
        if (data.extraRefreshCount <= 0) RefreshChoices = null;
        SetOptions(choices);
    }

    private IEnumerable<MultipleChoiceMenu3.Option> GetChoices(TravelMgr travel, Func<bool> ownsRun)
    {
        var pool = isDebuff
            ? AvailableDebuffs(travel, leader).Cast<object>().Distinct().ToList()
            : GetWeightedRewards(travel);
        int count = windows?.Length ?? 0;
        for (int i = 0; i < count && pool.Count > 0; i++)
        {
            int index = isDebuff ? UnityEngine.Random.Range(0, pool.Count) : travel.GetBuffPoolIndex(pool);
            object buff = pool[index];
            pool.RemoveAll(candidate => Equals(candidate, buff));
            yield return new MultipleChoiceMenu3.Option
            {
                buff = buff,
                plant = buff is TravelDebuff ? PlantType.Nothing : TravelMgr.GetPlantTypeByAdvBuff(buff),
                zombie = buff is TravelDebuff debuffType && TravelDictionary.debuffData.TryGetValue(debuffType, out var info)
                    ? info.Item2 : ZombieType.Nothing,
                title = GetDisplayTitle(buff),
                text = travel.GetText(buff),
                click = () =>
                {
                    if (!ownsRun()) return;
                    switch (buff)
                    {
                        case AdvBuff advanced: travel.GetNormalBuff(advanced); break;
                        case UltiBuff ultimate: travel.GetUltiBuff(ultimate); break;
                        case TravelDebuff debuff: travel.GetDebuff(debuff); break;
                    }
                }
            };
        }
    }

    private static IEnumerable<TravelDebuff> AvailableDebuffs(TravelMgr travel, bool leaders)
    {
        var route = travel.TravelPackage;
        if (leaders)
        {
            return TravelHelper.LeaderAppear.Where(buff => !travel.HasDebuff((int)buff)
                && !(route?.LandRoute == true && buff == TravelDebuff.究极鬼王)
                && TravelDictionary.debuffData.TryGetValue(buff, out var entry)
                && entry.Item2 != travel.data.routeBossType);
        }
        if (route?.Debuffs != null)
            return route.Debuffs.Where(buff => !travel.HasDebuff((int)buff));
        return travel.GetDebuffPool().Where(buff => (int)buff < 3000);
    }

    private List<object> GetWeightedRewards(TravelMgr travel)
    {
        var pool = travel.GetUltiBuffPool().Cast<object>()
            .Concat(travel.GetAdvancedBuffPool().Cast<object>()).Distinct().ToList();
        var eligible = new HashSet<object>(pool);
        int copies = pool.Count / 8 + 1;
        var present = new HashSet<MixData.PlantType>(Lawnf.GetAllPlants(roundBoard).Select(plant =>
            (MixData.PlantType)plant.thePlantType));
        foreach (var pair in TravelDictionary.PlantInfo)
        {
            if (!present.Contains(pair.Key)) continue;
            if (pair.Value.Item2 != null && eligible.Contains(pair.Value.Item2))
                for (int i = 0; i < copies; i++) pool.Add(pair.Value.Item2);
            if (pair.Value.Item3 != null && eligible.Contains(pair.Value.Item3))
                for (int i = 0; i < copies; i++) pool.Add(pair.Value.Item3);
        }

        Suppress(pool, AdvBuff.真樱, 4);
        Suppress(pool, AdvBuff.肉身成圣, 4);
        Suppress(pool, AdvBuff.连连看, 4);
        Suppress(pool, AdvBuff.枪枪爆头, 3);
        return pool;
    }

    private static void Suppress(List<object> pool, AdvBuff buff, int chances)
    {
        if (pool.Count > 4 && UnityEngine.Random.Range(0, chances) != 0) pool.Remove(buff);
    }

    private static string GetDisplayTitle(object buff)
    {
        string title = buff.ToString();
        int prefix = title.IndexOf('_');
        if (prefix >= 0 && prefix + 1 < title.Length) title = title.Substring(prefix + 1);
        if (title.Any(ch => ch >= '\u4e00' && ch <= '\u9fff')) return title;
        var plant = TravelMgr.GetPlantTypeByAdvBuff(buff);
        if (plant != MixData.PlantType.Nothing) return AlmanacMgr.GetPlantName((int)plant);
        return buff is TravelDebuff ? "负面词条" : buff is UltiBuff ? "究极词条" : "进阶词条";
    }

    private static void ResumeTravel(Board board)
    {
        if (Board.Instance != board) return;
        board.TravelNextRound();
        if (board != Board.Instance) return;
        board.droppedAwardOrOver = false;
        board.newZombieWaveCountDown = 6f;
        Time.timeScale = Mathf.Max(.1f, GameAPP.gameSpeed);
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
    }
    public void LastPage() => SetPage(page - 1);
    public void NextPage() => SetPage(page + 1);

    private void SetPage(int target)
    {
        if (!UIModalInput.CanReceive(this)) return;
        page = Mathf.Clamp(target, 0, Mathf.Max(0, (options.Count - 1) / Mathf.Max(1, windows?.Length ?? 0)));
        Render();
    }

    public override void OnBackEnter()
    {
        selected.RemoveWhere(option => option == null || !option.enabled || option.sold);
        if (completed) PopMenu();
        else Render();
    }

    public void RefeshOptions(bool refresh = false)
    {
        if (!UIModalInput.CanReceive(this)) return;
        RefreshChoices?.Invoke();
        if (this != null && isActiveAndEnabled) Render();
    }

    public void SelectBuff(TravelBuffOptionButton window)
    {
        if (windows == null || completed || selecting || !UIModalInput.CanReceive(this)) return;
        int slot = Array.IndexOf(windows, window);
        int index = page * windows.Length + slot;
        if (slot < 0 || index >= options.Count) return;
        var option = options[index];
        if (!option.enabled || option.sold) return;
        if (ownsRound != null)
        {
            SelectRoundOption(option);
            return;
        }
        if (MaxSelections <= 1)
        {
            option.click?.Invoke();
            if (advanceRound != null) Quit();
            return;
        }

        if (!selected.Remove(option) && selected.Count < MaxSelections) selected.Add(option);
        Render();
    }

    private void SelectRoundOption(MultipleChoiceMenu3.Option option)
    {
        if (!ownsRound()) return;
        selecting = true;
        option.sold = true;
        try
        {
            option.click?.Invoke();
        }
        finally
        {
            selecting = false;
        }
        if (!ownsRound()) return;
        if (isDebuff)
        {
            debuffNeedCount = Mathf.Max(0, debuffNeedCount - 1);
            if (debuffNeedCount > 0)
            {
                SetRoundOptions();
                if (options.Count > 0) return;
            }
        }
        else
        {
            positiveSelections++;
            if (withDebuff) debuffNeedCount++;
            isDebuff = positiveSelections >= positiveLimit && debuffNeedCount > 0;
            if (isDebuff || positiveSelections < positiveLimit)
            {
                SetRoundOptions();
                if (options.Count > 0) return;
                if (!isDebuff && debuffNeedCount > 0)
                {
                    isDebuff = true;
                    SetRoundOptions();
                    if (options.Count > 0) return;
                }
            }
        }
        Quit();
    }

    public void ConfirmSelection()
    {
        if (!UIModalInput.CanReceive(this) || selected.Count == 0) return;
        var completed = options.Where(selected.Contains).ToList();
        selected.Clear();
        foreach (var option in completed) option.click?.Invoke();
        ConfirmChoices?.Invoke(completed);
        if (advanceRound != null) Quit();
        else if (this != null && isActiveAndEnabled) Render();
    }

    private void Render()
    {
        if (windows == null) return;
        for (int i = 0; i < windows.Length; i++)
        {
            var window = windows[i];
            int index = page * windows.Length + i;
            var option = index < options.Count ? options[index] : null;
            window.gameObject.SetActive(option != null);
            window.BindOption(option);
            if (option == null) continue;
            window.Interactable = option.enabled && !option.sold;
            if (window.introduce != null)
                window.introduce.text = (selected.Contains(option) ? "✓ " : "") + option.title + "\n" + option.text;
        }
        var refresh = transform.Find("Refresh");
        if (refresh != null) refresh.gameObject.SetActive(RefreshChoices != null);
        if (cancelButton != null && ownsRound != null)
            cancelButton.SetActive(!isDebuff || options.Count == 0);
        if (debuffHint != null)
        {
            bool showHint = !temp && !isDebuff && withDebuff && TravelMgr.Instance?.data != null
                && !TravelMgr.Instance.data.Invest && Lawnf.TravelHell();
            debuffHint.SetActive(showHint);
        }
    }
}
