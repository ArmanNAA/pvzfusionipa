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

public class TravelRogueDebugConsole : MonoBehaviour
{
    private static TravelRogueDebugConsole current;
    private const int pageSize = 12;
    private TravelRogueManager manager;
    private Board board;
    private RectTransform root;
    private RectTransform content;
    private ScrollRect scroll;
    private TextMeshProUGUI status;
    private TextMeshProUGUI feedback;
    private TMP_InputField search;
    private TMP_InputField command;
    private float resumeScale;
    private GameStatus resumeStatus;
    private float statusTime;
    private int tab;
    private int page;
    private int quality;
    private int plantGroup;
    private int hexTier;
    private bool ownedOnly;
    private bool ultimate;
    private bool showOwnedCards;
    private bool inventoryOnly;
    private int selectedCard;
    private bool endlessSun;
    private bool readyCards;
    private bool healPlants;
    private int historyIndex;
    private int closedFrame;
    private MultipleChoiceMenu3 blockedMenu;
    private readonly List<string> history = new List<string>();
    private readonly List<string> records = new List<string>();
    private readonly Dictionary<string, string> values = new Dictionary<string, string>();
    private readonly string[] tabs;

    public static bool BlocksGameInput => IsOpen;
    public static bool IsOpen => current != null && current.root != null && current.root.gameObject.activeInHierarchy;

    public TravelRogueDebugConsole()
    {
        tabs = new[] { "概览", "卡牌", "装备", "海克斯", "进度", "日志" };
    }
    private void Action(Transform parent, string label, string text, float width = 140)
    {
        Button(parent ?? content, label, () => { string res = Execute(text); if (feedback != null) feedback.text = res; }, width);
    }
    private void Awake()
    {
        if (board == null) board = Board.Instance;
    }
    private void BlockMenuInput()
    {
        if (blockedMenu != null) return;
        var m = UnityEngine.Object.FindFirstObjectByType<MultipleChoiceMenu3>();
        if (m != null) blockedMenu = m;
    }
    private void Build()
    {
        if (root != null) return;
        root = Rect("TravelRogueDebugRoot", transform);
        Pin(root, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero);
        root.gameObject.AddComponent<Image>().color = new Color32(20, 26, 22, 235);
        status = Text(root, "Status", "", 20);
        feedback = Text(root, "Feedback", "", 18, Color.yellow);
        content = Rect("Content", root);
        Layout(content, false, 6f, 10);
        command = MakeInput(root, "Command", "", null, "help");
    }
    private static Button Button(Transform parent, string label, Action click, float width = 140)
    {
        var r = Rect("Btn", parent);
        r.sizeDelta = new Vector2(width, 38f);
        var img = r.gameObject.AddComponent<Image>();
        img.color = new Color32(54, 78, 62, 240);
        var btn = r.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        if (click != null) btn.onClick.AddListener(() => click());
        Text(r, "Label", label, 18);
        return btn;
    }
    public void Close()
    {
        closedFrame = Time.frameCount;
        if (blockedMenu != null)
        {
            blockedMenu.SetInputBlocked(this, false);
            blockedMenu = null;
        }
        if (root != null && root.gameObject.activeSelf) root.gameObject.SetActive(false);
        Time.timeScale = resumeScale > 0f ? resumeScale : GameAPP.gameSpeed;
    }
    public string Execute(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        history.Add(text);
        records.Add(text);
        string[] parts = text.Trim().Split(' ');
        string cmd = parts[0].ToLowerInvariant();
        if (cmd == "help") return "commands: sun <n> | upgrade | heal <n> | win";
        if (cmd == "sun" && parts.Length > 1 && int.TryParse(parts[1], out int s) && Board.Instance != null)
        {
            Board.Instance.GetSun(s);
            return $"Added {s} sun";
        }
        if (cmd == "upgrade" && TravelRogueManager.Instance != null)
            return TravelRogueManager.Instance.UpgradeShop() ? "Shop upgraded" : "Cannot upgrade";
        if (cmd == "win" && TravelRogueManager.Instance != null)
        {
            TravelRogueManager.Instance.CompleteRound();
            return "Round completed";
        }
        return $"Unknown command: {cmd}";
    }
    private void Field(Transform row, string key, string fallback)
    {
        MakeInput(row, key, Value(key, fallback), v => values[key] = v, key);
    }
    private void LateUpdate()
    {
        if (!TravelRogueManager.IsLevel || !IsOpen) return;
        BlockMenuInput();
        Time.timeScale = 0f;
        if (readyCards && TravelRogueManager.Instance != null)
            TravelRogueManager.Instance.DebugReadyCards();
    }
    private static void Layout(RectTransform rect, bool horizontal, float spacing, int padding)
    {
        if (rect == null) return;
        if (horizontal)
        {
            var g = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            g.spacing = spacing; g.padding = new RectOffset(padding, padding, padding, padding);
        }
        else
        {
            var g = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            g.spacing = spacing; g.padding = new RectOffset(padding, padding, padding, padding);
        }
    }
    private static TMP_InputField MakeInput(Transform parent, string name, string value, Action<string> changed, string placeholder = "")
    {
        var r = Rect(name, parent);
        r.sizeDelta = new Vector2(220f, 36f);
        r.gameObject.AddComponent<Image>().color = new Color32(25, 32, 28, 255);
        var txt = Text(r, "Text", value, 18);
        var inp = r.gameObject.AddComponent<TMP_InputField>();
        inp.textComponent = txt;
        inp.text = value ?? string.Empty;
        if (changed != null) inp.onValueChanged.AddListener(v => changed(v));
        return inp;
    }
    private bool Match(string value)
    {
        string q = search != null ? search.text : string.Empty;
        return string.IsNullOrEmpty(q) || (!string.IsNullOrEmpty(value) && value.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0);
    }
    private void OnDestroy()
    {
        Close();
    }
    private void OnDisable()
    {
        Close();
    }
    public void Open()
    {
        current = this;
        Build();
        if (root != null) root.gameObject.SetActive(true);
        Render();
    }
    private IEnumerable<T> Page<T>(IEnumerable<T> items)
    {
        return items != null ? items.Skip(page * pageSize).Take(pageSize) : Enumerable.Empty<T>();
    }
    private static void Pin(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        if (rect == null) return;
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
    }
    private static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        if (parent != null) go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }
    private void RefreshView()
    {
        Render();
    }
    private void Render()
    {
        if (content == null) return;
        for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
        RenderProgress();
        RenderCards();
        RenderEquipment();
        RenderHexes();
        RenderResources();
        RenderRecords();
    }
    private void RenderBattle()
    {
        var r = Row("战斗快捷");
        Action(r, "满阳", "sun 9999");
        Action(r, "过关", "win");
        Action(r, "清场", "clear");
        RenderSpeed();
    }
    private void RenderCards()
    {
        var r = TravelRogueManager.Run;
        var row = Row("卡牌");
        Button(row, "下一品质", () => { quality = (quality % 6) + 1; Render(); }, 120f);
        if (r?.cards == null) return;
        foreach (var c in Page(r.cards))
        {
            if (c != null && Match(AlmanacMgr.GetPlantName((int)c.plant)))
                Text(Row(), "Card", $"{AlmanacMgr.GetPlantName((int)c.plant)} {TravelRogueConfig.QualityName(c.quality)}", 16);
        }
    }
    private void RenderEquipment()
    {
        var r = TravelRogueManager.Run;
        var row = Row("装备清单");
        Text(row, "EqHdr", $"持有数量:{r?.inventory?.Count ?? 0}", 16);
        if (r?.inventory == null) return;
        foreach (var eq in Page(r.inventory))
            Text(Row(), "Eq", TravelRogueManager.ItemName(eq), 16);
    }
    private void RenderHexes()
    {
        var r = TravelRogueManager.Run;
        var row = Row("海克斯词条");
        Text(row, "HexHdr", $"数量:{r?.hexes?.Count ?? 0}", 16);
        if (r?.hexes == null) return;
        foreach (var h in Page(r.hexes))
            Text(Row(), "Hex", h.ToString(), 16);
    }
    private void RenderProgress()
    {
        var r = TravelRogueManager.Run;
        var row = Row("进度");
        Action(row, "跳关", "jump 1");
        if (r != null) Text(row, "Val", $"大关:{r.stageCount} 节点:{r.nodeIndex} 血量:{r.health}/{r.maxHealth} 商店Lv.{r.shopLevel}", 18);
        else Text(row, "Val", "未在局内", 18);
    }
    private void RenderQuality()
    {
        var row = Row("发放品质");
        for (int i = 1; i <= 6; i++)
        {
            int q = i;
            string mark = quality == q ? "●" : "○";
            Button(row, mark + TravelRogueConfig.QualityName(q), () =>
            {
                quality = q;
                Render();
            }, 110f);
        }
        Field(row, "count", "1");
    }
    private void RenderRecords()
    {
        var hdr = Row("指令记录");
        Button(hdr, "清空记录", () => { records.Clear(); Render(); }, 110f);
        foreach (var rec in Page(records))
        {
            var t = Text(Row(), "Rec", rec, 16);
            t.richText = false;
        }
    }
    private void RenderResources()
    {
        var row = Row("资源与倍率");
        Resource("阳光", "sun", "500");
        Resource("点券", "points", "100");
        Action(row, "刷新卡牌", "ready");
        RenderSpeed();
    }
    private void RenderSpeed()
    {
        Text(Row("倍率"), "Speed", $"TimeScale={Time.timeScale:0.##}", 16);
    }
    private void Resource(string name, string key, string fallback)
    {
        var row = Row(name);
        Field(row, key, fallback);
    }
    private RectTransform Row(string label = null)
    {
        var r = Rect("Row", content);
        Layout(r, true, 8f, 4);
        if (!string.IsNullOrEmpty(label)) Text(r, "Label", label, 18);
        return r;
    }
    private void Submit()
    {
        if (command == null) return;
        string res = Execute(command.text);
        if (feedback != null) feedback.text = res;
        command.text = string.Empty;
        Render();
    }
    private static TextMeshProUGUI Text(string name, Transform parent, string value, int size = 21, Nullable<Color> color = null)
    {
        return Text(parent, name, value, size, color);
    }
    public void Toggle()
    {
        if (Input.GetKeyDown(KeyCode.BackQuote))
        {
            if (IsOpen) Close();
            else
            {
                resumeScale = Time.timeScale > 0f ? Time.timeScale : GameAPP.gameSpeed;
                Open();
            }
        }
    }
    private void Update()
    {
        if (!TravelRogueManager.IsLevel) return;
        Toggle();
        if (IsOpen && Time.unscaledTime >= statusTime)
        {
            statusTime = Time.unscaledTime + 0.25f;
            UpdateStatus();
        }
    }
    private void UpdateStatus()
    {
        if (status == null || !IsOpen) return;
        var r = TravelRogueManager.Run;
        if (r != null) status.text = $"Nodes={r.nodeIndex} Cards={r.cards?.Count ?? 0} Sun={Board.Instance?.theSun ?? 0}";
    }
    private string Value(string key, string fallback)
    {
        return values.TryGetValue(key, out var v) ? v : (fallback ?? string.Empty);
    }

    private static TextMeshProUGUI Text(Transform parent, string name, string value, int size = 21, Nullable<Color> color = null)
    {
        var r = Rect(name, parent);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = value ?? string.Empty;
        t.fontSize = size;
        t.color = color ?? Color.white;
        t.raycastTarget = false;
        return t;
    }
}

