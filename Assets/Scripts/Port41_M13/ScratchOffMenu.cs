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

[DefaultExecutionOrder(20)]
public class ScratchOffMenu : BaseMenu
{
    public List<ScratchCell> cells = new List<ScratchCell>();
    public TextMeshProUGUI title;
    public int level;
    public int firstCost;
    public Action onStart;
    public Board board;
    public TheButton refreshButton1;
    public TheButton refreshButton2;
    public TheButton refreshButton3;
    public TheButton refreshButton4;
    private Dictionary<PlantType, int> ScratchData = new Dictionary<PlantType, int>();
    private Dictionary<ZombieType, int> ScratchData2 = new Dictionary<ZombieType, int>();
    private int cost;
    private int refreshCount;
    private Dictionary<Func<PlantType, bool>, int> dic = new Dictionary<Func<PlantType, bool>, int>();
    private Dictionary<Func<ZombieType, bool>, int> zombieDic = new Dictionary<Func<ZombieType, bool>, int>();
    private List<ZombieType> zombies = new List<ZombieType>();
    private readonly Dictionary<Func<PlantType, bool>, int> Dic1 = new Dictionary<Func<PlantType, bool>, int>();
    private readonly Dictionary<Func<PlantType, bool>, int> Dic2 = new Dictionary<Func<PlantType, bool>, int>();
    private readonly Dictionary<Func<PlantType, bool>, int> Dic3 = new Dictionary<Func<PlantType, bool>, int>();
    private readonly Dictionary<Func<PlantType, bool>, int> Dic4 = new Dictionary<Func<PlantType, bool>, int>();
    private readonly Dictionary<Func<ZombieType, bool>, int> ZombieDic1 = new Dictionary<Func<ZombieType, bool>, int>();
    private readonly Dictionary<Func<ZombieType, bool>, int> ZombieDic2 = new Dictionary<Func<ZombieType, bool>, int>();
    private readonly Dictionary<Func<ZombieType, bool>, int> ZombieDic3 = new Dictionary<Func<ZombieType, bool>, int>();
    private readonly Dictionary<Func<ZombieType, bool>, int> ZombieDic4 = new Dictionary<Func<ZombieType, bool>, int>();

    private int columns = 5;
    private Rect lastSafeArea;
    private Vector2Int lastScreenSize;
    private float lastCanvasScale = -1f;
    private const float RevealThreshold = 0.1f;
    private bool Incomplete => cells.Any(cell => cell != null && cell.Unlocked && cell.scratchProgress < RevealThreshold);
    private bool settled;
    private float priorTimeScale;

    protected override void Awake()
    {
        base.Awake();
        if (cells.Count == 0) cells.AddRange(GetComponentsInChildren<ScratchCell>(true));

        var grid = GetComponentInChildren<GridLayoutGroup>(true);
        if (grid != null && grid.constraint == GridLayoutGroup.Constraint.FixedColumnCount)
            columns = Mathf.Max(1, grid.constraintCount);
        foreach (var cell in cells)
            if (cell != null) cell.UnlockCell();

        refreshButton1 ??= transform.Find("Buttons/Refresh1")?.GetComponent<TheButton>();
        refreshButton2 ??= transform.Find("Buttons/Refresh2")?.GetComponent<TheButton>();
        refreshButton3 ??= transform.Find("Buttons/Refresh3")?.GetComponent<TheButton>();
        refreshButton4 ??= transform.Find("Buttons/Refresh4")?.GetComponent<TheButton>();
        BindRefresh(refreshButton1, 1);
        BindRefresh(refreshButton2, 2);
        BindRefresh(refreshButton3, 3);
        BindRefresh(refreshButton4, 4);
        StyleInstructions();
    }

    private void Start()
    {
        if (board == null) board = Board.Instance;
        if (cells.Count > 0 && !cells[0].thePlantType.HasValue && !cells[0].theZombieType.HasValue)
            SetLevel(Mathf.Max(1, level));
        onStart?.Invoke();
    }

    private void StyleInstructions()
    {
        var instructions = GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(text => text.name == "LowerTips");
        if (instructions == null) return;
        instructions.raycastTarget = false;
        instructions.color = new Color(1f, .97f, .84f);
        var label = instructions.rectTransform;
        var panel = new GameObject("Instructions backing", typeof(RectTransform), typeof(Image));
        var rect = panel.GetComponent<RectTransform>();
        rect.SetParent(label.parent, false);
        rect.SetSiblingIndex(label.GetSiblingIndex());
        rect.anchorMin = label.anchorMin;
        rect.anchorMax = label.anchorMax;
        rect.pivot = label.pivot;
        rect.anchoredPosition = label.anchoredPosition;
        rect.sizeDelta = label.sizeDelta + new Vector2(28f, 14f);
        var background = panel.GetComponent<Image>();
        background.color = new Color(.05f, .12f, .07f, .92f);
        background.raycastTarget = false;
    }

    private void LateUpdate()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;
        Rect safeArea = Screen.safeArea;
        var size = new Vector2Int(Screen.width, Screen.height);
        float scale = canvas.rootCanvas.scaleFactor;
        if (safeArea == lastSafeArea && size == lastScreenSize && Mathf.Approximately(scale, lastCanvasScale)) return;
        lastSafeArea = safeArea;
        lastScreenSize = size;
        lastCanvasScale = scale;
        foreach (var cell in cells)
            if (cell != null) UISafeAreaAdapter.EnsureTouchTarget(cell.GetComponent<Image>());
    }

    private void OnEnable() => lastCanvasScale = -1f;

    private void OnDisable() => ReleaseMasks();

    protected override void OnDestroy()
    {
        ReleaseMasks();
        RestoreBoardTime();
        base.OnDestroy();
    }

    internal void PauseForBoard(Board owner)
    {
        board = owner;
        priorTimeScale = Time.timeScale;
        Time.timeScale = 0f;
    }

    private void RestoreBoardTime()
    {
        if (priorTimeScale > 0f && board != null && Board.Instance == board && !board.over
            && !board.droppedAwardOrOver && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame
            && Time.timeScale == 0f)
            Time.timeScale = priorTimeScale;
        priorTimeScale = 0f;
    }

    public void CloseMenu()
    {
        if (!UIModalInput.CanReceive(this)) return;
        if (!settled && Incomplete)
        {
            InGameText.Instance?.ShowText("请先刮开所有已解锁的格子", 2.5f, -400f);
            return;
        }
        OnEndScratch();
        PopMenu();
    }

    public override void OnExit()
    {
        ReleaseMasks();
        ModeResourceCleanup.Request();
        RestoreBoardTime();
        base.OnExit();
    }

    public void Refresh(int row)
    {
        if (row < 1 || row > Mathf.CeilToInt(cells.Count / (float)columns) || !UIModalInput.CanReceive(this)) return;
        var activeBoard = board;
        if (activeBoard != null && (Board.Instance != activeBoard || activeBoard.over || activeBoard.droppedAwardOrOver))
            return;
        int price = Mathf.RoundToInt(Lawnf.TravelDebuff(37) ? cost * 1.5f : cost);
        if (activeBoard != null && activeBoard.theSun < price)
        {
            InGameText.Instance?.ShowText("阳光不足", 2f, -400f);
            GameAPP.PlaySound(26, 0.5f, 1.0f);
            return;
        }
        if (activeBoard != null && cost > 0) activeBoard.UseSun(cost);
        refreshCount++;
        cost = Mathf.RoundToInt(cost * 1.5f);
        UpdateRefreshLabels();
        int start = (row - 1) * columns;
        var pool = GetPlants();
        for (int i = start; i < Mathf.Min(cells.Count, start + columns); i++)
        {
            if (cells[i] == null) continue;
            cells[i].ResetScratch();
            cells[i].UnlockCell();
            if (pool.Count > 0)
            {
                var pt = pool[UnityEngine.Random.Range(0, pool.Count)];
                UpdateCell(cells[i], pt);
            }
        }
        GameAPP.PlaySound(29, 0.5f, 1.0f);
    }

    public void SetLevel(int level)
    {
        this.level = Mathf.Clamp(level, 1, 4);
        settled = false;
        refreshCount = 0;
        cost = firstCost > 0
            ? Mathf.Max(50, firstCost / 2)
            : this.level switch { 1 => 50, 2 => 150, 3 => 400, _ => 1000 };
        UpdateRefreshLabels();
        if (title != null)
        {
            string tier = this.level switch { 1 => "普通", 2 => "精良", 3 => "稀有", _ => "史诗" };
            title.text = $"植物刮刮乐 {tier}";
        }

        var plants = GetPlants();
        var zPool = GetZombieTypes();
        float zombieChance = this.level >= 3 ? 0.12f : 0.08f;
        for (int i = 0; i < cells.Count; i++)
        {
            var cell = cells[i];
            if (cell == null) continue;
            cell.ResetScratch();
            cell.UnlockCell();
            if (zPool.Count > 0 && UnityEngine.Random.value < zombieChance)
            {
                var zt = zPool[UnityEngine.Random.Range(0, zPool.Count)];
                cell.SetZombieType(zt);
                var zs = EvolutionZombieIndex.GetPortrait((int)zt);
                if (zs != null) cell.SetPrizeTexture(zs);
            }
            else if (plants.Count > 0)
            {
                var pt = plants[UnityEngine.Random.Range(0, plants.Count)];
                UpdateCell(cell, pt);
            }
        }
    }

    private void UpdateRefreshLabels()
    {
        foreach (var btn in new[] { refreshButton1, refreshButton2, refreshButton3, refreshButton4 })
        {
            if (btn == null) continue;
            var label = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = $"刷新本行({cost})";
        }
    }

    public List<PlantType> GetPlants()
    {
        var result = new List<PlantType>();
        foreach (PlantType p in Enum.GetValues(typeof(PlantType)))
        {
            int id = (int)p;
            if (id < 0 || GameAPP.plantPrefab[id] == null || TypeMgr.IsWaterPlant(p) || TypeMgr.IsPot(p)) continue;
            if (level <= 1 && Lawnf.IsBasicPlant(id)) result.Add(p);
            else if (level == 2 && (Lawnf.IsBasicPlant(id) || Lawnf.IsSecondPlant(id))) result.Add(p);
            else if (level == 3 && (Lawnf.IsSecondPlant(id) || Lawnf.IsSuperPlant(id))) result.Add(p);
            else if (level >= 4 && (Lawnf.IsSuperPlant(id) || Lawnf.IsUltiPlant(id))) result.Add(p);
        }
        if (result.Count == 0)
            result.AddRange(new[] { PlantType.Peashooter, PlantType.SunFlower, PlantType.CherryBomb, PlantType.WallNut });
        return result;
    }

    public List<ZombieType> GetZombieTypes()
    {
        var zombies = new List<ZombieType>();
        foreach (int id in GameAPP.zombiePrefab.GetRegisteredIds())
        {
            var zombieType = (ZombieType)id;
            if (!TypeMgr.BannedInRandomZombies(zombieType) && !TypeMgr.WaterZombie(zombieType))
                zombies.Add(zombieType);
        }
        return zombies;
    }

    public void UpdateCell(ScratchCell cell, PlantType plantType)
    {
        if (cell == null) return;
        cell.SetPlantType(plantType);
        var sprite = Round17MenuBindings.GetPlantPortrait((int)plantType);
        if (sprite != null) cell.SetPrizeTexture(sprite);
    }

    public Dictionary<PlantType, int> GetScratchData()
    {
        ScratchData.Clear();
        foreach (var c in cells)
        {
            if (c != null && c.Unlocked && c.scratchProgress >= RevealThreshold && c.thePlantType.HasValue)
            {
                ScratchData.TryGetValue(c.thePlantType.Value, out int count);
                ScratchData[c.thePlantType.Value] = count + 1;
            }
        }
        return ScratchData;
    }

    public Dictionary<ZombieType, int> GetScratchData2()
    {
        ScratchData2.Clear();
        foreach (var c in cells)
        {
            if (c != null && c.Unlocked && c.scratchProgress >= RevealThreshold && c.theZombieType.HasValue)
            {
                ScratchData2.TryGetValue(c.theZombieType.Value, out int count);
                ScratchData2[c.theZombieType.Value] = count + 1;
            }
        }
        return ScratchData2;
    }

    public string ScratchDataSettle()
    {
        var data = GetScratchData();
        int maxMatch = data.Count > 0 ? data.Values.Max() : 0;
        var activeBoard = board != null ? board : Board.Instance;
        if (maxMatch >= 4)
        {
            foreach (var kv in data)
                Lawnf.SetDroppedCard(new Vector2(UnityEngine.Random.Range(-2f, 2f), UnityEngine.Random.Range(-1f, 1f)), kv.Key, 0);
            BigAward(null);
            return "恭喜你刮出大奖，获得全部植物卡牌！";
        }
        if (NormalAward())
            return maxMatch >= 3 ? "恭喜你刮出大奖（3连）！" : "你开到了普通奖励";
        if (data.Count == 0)
            return "一无所有";
        PumpinerAward(activeBoard);
        return "你开到了普通奖励";
    }

    public string ScratchData2Settle()
    {
        var zData = GetScratchData2();
        if (zData.Count == 0) return string.Empty;
        ZombieAward(board != null ? board : Board.Instance);
        return "\n但也开到了一些僵尸";
    }

    public void OnEndScratch()
    {
        if (settled || Incomplete || board == null || Board.Instance != board || board.over || board.droppedAwardOrOver) return;
        settled = true;
        string pMsg = ScratchDataSettle();
        string zMsg = ScratchData2Settle();
        InGameText.Instance?.ShowText(pMsg + zMsg, 4f, -400f);
    }

    public void BigAward(Plant plant)
    {
        var b = board != null ? board : Board.Instance;
        if (b != null) b.GetSun(500 * Mathf.Max(1, level));
        GameAPP.PlaySound(30, 0.7f, 1.0f);
    }

    public bool NormalAward()
    {
        bool awarded = false;
        foreach (var kv in GetScratchData())
        {
            if (kv.Value >= 3)
            {
                for (int i = 0; i < 3; i++)
                    Lawnf.SetDroppedCard(new Vector2(UnityEngine.Random.Range(-1.5f, 1.5f), 0f), kv.Key, 0);
                awarded = true;
            }
            else if (kv.Value == 2)
            {
                Lawnf.SetDroppedCard(new Vector2(UnityEngine.Random.Range(-1.5f, 1.5f), 0f), kv.Key, 0);
                awarded = true;
            }
        }
        return awarded;
    }

    public void ZombieAward(Board activeBoard)
    {
        if (activeBoard == null || activeBoard.createZombie == null) return;
        foreach (var kv in ScratchData2)
        {
            int row = UnityEngine.Random.Range(0, Mathf.Max(1, activeBoard.roadNum));
            activeBoard.createZombie.SetZombie(0, row, (int)kv.Key);
        }
        InGameText.Instance?.ShowText("你开到了僵尸礼盒", 3f, -400f);
    }

    public void PumpinerAward(Board activeBoard)
    {
        if (activeBoard == null) return;
        int roll = UnityEngine.Random.Range(0, 3);
        if (roll == 0)
        {
            if (TravelMgr.Instance != null)
            {
                var pool = TravelMgr.Instance.GetAdvancedBuffPool();
                if (pool != null && pool.Count > 0)
                    TravelMgr.Instance.GetNormalBuff(pool[UnityEngine.Random.Range(0, pool.Count)]);
                else
                    TravelMgr.Instance.GetNormalBuff(UnityEngine.Random.Range(0, 10));
            }
            InGameText.Instance?.ShowText("你开到了南瓜箱子，爆出了随机词条", 3f, -400f);
        }
        else if (roll == 1)
        {
            var plants = Lawnf.GetAllPlants(activeBoard);
            if (plants == null || plants.Count == 0)
            {
                Lawnf.SetDroppedCard(Vector2.zero, (PlantType)256, 0);
                Lawnf.SetDroppedCard(Vector2.zero, (PlantType)229, 0);
                InGameText.Instance?.ShowText("你开到了南瓜箱子，爆出了一个好运礼盒", 3f, -400f);
            }
            else
            {
                plants[UnityEngine.Random.Range(0, plants.Count)]?.Upgrade(3, true, true);
                InGameText.Instance?.ShowText("你开到了南瓜箱子，爆出了一株三级植物", 3f, -400f);
            }
        }
        else
        {
            if (CreateItem.Instance != null)
            {
                for (int i = 0; i < 100; i++)
                    CreateItem.Instance.SetCoin(0, 0, (int)ItemType.NormalSun, 1, Vector3.zero);
            }
            else
            {
                activeBoard.GetSun(5000);
            }
            InGameText.Instance?.ShowText("你开到了南瓜箱子，爆出了5000阳光", 3f, -400f);
        }
    }

    private void ReleaseMasks()
    {
        foreach (var cell in cells)
            if (cell != null) cell.ResetScratch();
    }

    private void BindRefresh(TheButton button, int row)
    {
        if (button == null) return;
        button.theEvent ??= new UnityEvent();
        button.theEvent.AddListener(() => Refresh(row));
    }
}
