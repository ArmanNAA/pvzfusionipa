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

namespace Core.RightMenu
{
    public class RightMenu : MonoBehaviour
    {
        public static RightMenu Instance { get; private set; }
        public static bool on;
        private const float width = 222;
        private const float height = 52;
        [Header("预制体")]
        public TheButton selectionPrefab;
        public GameObject splitLinePrefab;
        [Header("主要")]
        public RectTransform layout;
        public Stack<GameObject> currentDisplay;
        private bool mouseUsed;
        private Mouse mouse;

        public RightMenu()
        {
        }
    private void Awake()
    {
        Instance = this;
        if (currentDisplay == null) currentDisplay = new Stack<GameObject>();
        mouse = Mouse.Instance;
        on = false;
    }

    private void Start()
    {
        if (currentDisplay.Count == 0) gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!on) return;
        if (Input.GetMouseButtonDown(0))
        {
            Vector2 pos = Input.mousePosition;
            if (!ContainsMenuPoint(pos)) CloseMenu();
        }
        else if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            Vector2 pos = Input.GetTouch(0).position;
            if (!ContainsMenuPoint(pos)) CloseMenu();
        }
    }

    private bool ContainsMenuPoint(Vector2 position)
    {
        if (layout != null && RectTransformUtility.RectangleContainsScreenPoint(layout, position, Camera.main))
            return true;
        return currentDisplay != null && currentDisplay.Count > 1
            && currentDisplay.Peek() != null && currentDisplay.Peek().activeInHierarchy
            && currentDisplay.Peek().transform is RectTransform submenu
            && RectTransformUtility.RectangleContainsScreenPoint(submenu, position, Camera.main);
    }

    private static RightMenu EnsureOrCreateMenu()
    {
        var menu = Instance;
        if (menu == null)
        {
            menu = FindObjectsOfType<RightMenu>(true).FirstOrDefault();
        }
        if (menu == null && GameAPP.canvas != null)
        {
            var prefab = Resources.Load<GameObject>("ui/prefabs/RightMenu");
            if (prefab == null || !prefab.TryGetComponent<RightMenu>(out _))
                prefab = Resources.Load<GameObject>("ui/rightmenu/RightMenu");
            if (prefab != null && prefab.TryGetComponent<RightMenu>(out var template))
            {
                menu = Instantiate(template, GameAPP.canvas.transform, false);
            }
        }
        return menu;
    }

    public static void EnsureOpenAt(Vector2 worldPos, Plant plant)
    {
        if (plant == null || Board.Instance == null || GameAPP.theGameStatus != 0 || UIModalInput.BlocksWorldInput) return;
        var menu = EnsureOrCreateMenu();
        if (menu == null) return;
        menu.OpenForPlant(worldPos, plant);
    }

    public static void ShowAll()
    {
        if (Board.Instance == null || GameAPP.theGameStatus != 0 || UIModalInput.BlocksWorldInput) return;
        var menu = EnsureOrCreateMenu();
        if (menu == null) return;
        menu.ShowAllInternal();
    }

    private void ShowAllInternal()
    {
        var plants = Lawnf.GetAllPlants(Board.Instance);
        plants.RemoveAll(p => p == null);
        if (plants.Count == 0)
        {
            CloseMenu();
            InGameText.Instance?.ShowText("请先确保场上有植物", 3f, -400f);
            return;
        }
        ClearOptions();
        foreach (var plant in plants)
        {
            if (plant == null) continue;
            string name = Lawnf.GetName((PlantType)plant.thePlantType);
            string label = $"({plant.thePlantRow + 1},{plant.thePlantColumn + 1}) {(string.IsNullOrEmpty(name) ? "植物" : name)}";
            var actions = BuildPlantActionMap(plant);
            RegisterGroupButton(label, actions);
        }
        if (transform is RectTransform rt)
            rt.anchoredPosition = Vector2.zero;
        currentDisplay ??= new Stack<GameObject>();
        currentDisplay.Clear();
        currentDisplay.Push(gameObject);
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        on = true;
        FitMenu();
    }

    public void OpenForPlant(Vector2 worldPos, Plant plant)
    {
        if (plant == null) return;
        ClearOptions();
        CreatePlantButtons(plant);
        currentDisplay ??= new Stack<GameObject>();
        currentDisplay.Clear();
        currentDisplay.Push(gameObject);
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        on = true;

        if (transform is RectTransform rt && rt.parent is RectTransform parentRt && Camera.main != null)
        {
            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(Camera.main, worldPos);
            var canvas = GetComponentInParent<Canvas>()?.rootCanvas;
            var menuCamera = canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null : canvas != null && canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, screenPos, menuCamera, out var localPt))
            {
                var anchor = layout != null ? layout : rt;
                rt.anchoredPosition += localPt - (Vector2)parentRt.InverseTransformPoint(anchor.position);
            }
        }
        else
        {
            transform.position = worldPos;
        }
        FitMenu();
    }

    private void LateUpdate()
    {
        if (on) FitMenu();
    }

    private void FitMenu()
    {
        if (!(transform is RectTransform rt) || !(rt.parent is RectTransform parentRt)) return;
        var rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
        if (rootCanvas == null) return;

        Rect pixelRect = rootCanvas.pixelRect;
        Rect safe = Screen.safeArea;
        float minX = Mathf.Max(pixelRect.xMin, safe.xMin);
        float minY = Mathf.Max(pixelRect.yMin, safe.yMin);
        float maxX = Mathf.Min(pixelRect.xMax, safe.xMax);
        float maxY = Mathf.Min(pixelRect.yMax, safe.yMax);
        if (maxX <= minX || maxY <= minY) return;

        Camera cam = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : (rootCanvas.worldCamera != null ? rootCanvas.worldCamera : Camera.main);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, new Vector2(minX, minY), cam, out var safeMin)
            || !RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, new Vector2(maxX, maxY), cam, out var safeMax))
            return;

        Canvas.ForceUpdateCanvases();
        RectTransform target = layout != null ? layout : rt;
        var corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector2 bMin = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 bMax = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        for (int i = 0; i < 4; i++)
        {
            Vector2 local = parentRt.InverseTransformPoint(corners[i]);
            bMin = Vector2.Min(bMin, local);
            bMax = Vector2.Max(bMax, local);
        }

        const float pad = 8f;
        float dx = 0f;
        float dy = 0f;
        if (bMin.x < safeMin.x + pad) dx = (safeMin.x + pad) - bMin.x;
        else if (bMax.x > safeMax.x - pad) dx = (safeMax.x - pad) - bMax.x;
        if (bMin.y < safeMin.y + pad) dy = (safeMin.y + pad) - bMin.y;
        else if (bMax.y > safeMax.y - pad) dy = (safeMax.y - pad) - bMax.y;
        if (!Mathf.Approximately(dx, 0f) || !Mathf.Approximately(dy, 0f))
            rt.anchoredPosition += new Vector2(dx, dy);
    }
    private void ClearOptions()
    {
        currentDisplay?.Clear();
        if (layout != null)
        {
            for (int i = layout.childCount - 1; i >= 0; i--)
            {
                var option = layout.GetChild(i).gameObject;
                option.SetActive(false);
                if (selectionPrefab != null && option == selectionPrefab.gameObject) continue;
                if (Application.isPlaying) Destroy(option);
                else DestroyImmediate(option);
            }
        }
        on = false;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        on = false;
    }

    private void CloseMenu()
    {
        if (currentDisplay != null)
        {
            while (currentDisplay.TryPop(out var go))
                if (go != null) go.SetActive(false);
        }
        on = false;
        gameObject.SetActive(false);
        CursorChange.SetDefaultCursor();
    }
    private void CloseToMain()
    {
        if (currentDisplay == null) return;
        while (currentDisplay.Count > 1 && currentDisplay.TryPop(out var go))
        {
            if (go != null && go != gameObject) go.SetActive(false);
        }
        if (currentDisplay.Count == 0) currentDisplay.Push(gameObject);
    }
    private Dictionary<string, UnityEngine.Events.UnityAction> BuildPlantActionMap(Plant plant)
    {
        var map = new Dictionary<string, UnityEngine.Events.UnityAction>();
        if (plant == null) return map;
        string pName = Lawnf.GetName((PlantType)plant.thePlantType);
        map["查看图鉴"] = () => OpenPlantInfo(plant);
        if (plant is TowerPlant tp)
            map["升级植物"] = tp.OpenUpgradeMenu;

        if (GameAPP.developerMode)
        {
            if (plant is TowerPlant tower)
                AddDebugAction("免费升级植物", tower.Upgrade);
            AddDebugAction("升星强化", plant.StarUp);
            AddDebugAction("回满血", () => plant.Recover(plant.thePlantMaxHealth));
            AddDebugAction("加50%基础攻击力", () => plant.ModifyDamage(0, 0.5f, true));
            AddDebugAction("加50%基础生命值", () => plant.ModifyHealth(0, 0.5f, true));
            AddDebugAction("加1000护盾", () => plant.GetShield(1000f));
            AddDebugAction("加60%独立伤害增幅", () => plant.ModifyDamage(0, 0.6f, true));
            AddDebugAction("加40%速度增幅", () => plant.AddSpeed(0.4f));
            AddDebugAction("伤害 +100%", () =>
            {
                plant.ModifyDamage(0, 1f, true);
                InGameText.Instance?.ShowText($"{pName} 伤害 +100%", 2f, -400f);
            });
            AddDebugAction("攻速 +100%", () =>
            {
                plant.AddSpeed(1f);
                InGameText.Instance?.ShowText($"{pName} 攻速 +100%", 2f, -400f);
            });
            AddDebugAction("升到3级", () =>
            {
                while (plant.GetLevel() < 3 && plant.Upgrade(plant.GetLevel() + 1, free: true)) { }
            });
            AddDebugAction("掉落卡牌", () => Lawnf.SetDroppedCard(plant.transform.position + new Vector3(0f, 0.4f, 0f), (PlantType)plant.thePlantType));
            AddDebugAction("删除植物", () => plant.Die((int)DieReason.ByShovel));
            var sm = GameLevel.RogueShooting.ShootingManager.Instance;
            if (sm != null)
            {
                AddDebugAction("抽取词条", () => sm.ShowBuff());
                AddDebugAction("加100幸运", () => sm.Lucky += 1f);
                AddDebugAction("加10次刷新", () => sm.refreshCount += 10);
            }
        }
        return map;

        void AddDebugAction(string label, UnityEngine.Events.UnityAction action)
        {
            map[label] = () =>
            {
                if (GameAPP.developerMode && plant != null) action();
            };
        }
    }

    private void CreatePlantButtons(Plant plant)
    {
        if (plant == null) return;
        string pName = Lawnf.GetName((PlantType)plant.thePlantType);
        RegisterButton(string.IsNullOrEmpty(pName) ? "植物信息" : pName, () => OpenPlantInfo(plant));
        if (plant is TowerPlant tp)
        {
            RegisterButton("升级植物", tp.OpenUpgradeMenu);
        }
        if (GameAPP.developerMode)
        {
            RegisterGroupButton("调试功能", BuildPlantActionMap(plant));
        }
    }
    private void OpenPlantInfo(Plant plant)
    {
        if (plant == null) return;
        var battle = Board.Instance;
        var previous = (GameAPP.theGameStatus, Time.timeScale);
        if (UIResourcesLoader.Push<AlmanacPlantWindow>(UIType.PlantInfoMenu, out var window) == null) return;
        if (battle != null && previous.Item1 == (int)GameAPP.GameStatus.InGame)
            window.gameObject.AddComponent<PlantInfoBattlePause>().Capture(battle, previous);
        window.InitWindow((PlantType)plant.thePlantType);
    }

    public bool OnUpdate()
    {
        if (Input.GetMouseButtonDown(1))
        {
            Camera cam = Camera.main;
            Vector3 world = cam != null ? cam.ScreenToWorldPoint(Input.mousePosition) : Input.mousePosition;
            ShowMenu(new Vector2(world.x, world.y));
            return on;
        }
        if (on && Input.GetMouseButtonDown(0))
        {
            if (!ContainsMenuPoint(Input.mousePosition)) CloseMenu();
        }
        return on;
    }
    private void OpenSubMenu(TheButton parent)
    {
        if (parent == null) return;
        CloseToMain();
        for (int i = 0; i < parent.transform.childCount; i++)
        {
            var child = parent.transform.GetChild(i).gameObject;
            if (child.name.StartsWith("SubMenu_"))
            {
                child.SetActive(true);
                currentDisplay.Push(child);
            }
        }
    }
    private void ShowMenu(Vector2 position)
    {
        ClearOptions();
        if (mouse == null) mouse = Mouse.Instance;
        var plants = mouse != null ? mouse.GetPlantsOnMouse() : null;
        if (plants == null || plants.Count == 0)
        {
            CloseMenu();
            return;
        }
        foreach (var p in plants)
        {
            if (p != null) CreatePlantButtons(p);
        }
        transform.position = position;
        currentDisplay ??= new Stack<GameObject>();
        currentDisplay.Clear();
        currentDisplay.Push(gameObject);
        gameObject.SetActive(true);
        on = true;
        FitMenu();
    }

    public TheButton RegisterButton(string name, UnityEngine.Events.UnityAction onclick)
    {
        if (selectionPrefab == null || layout == null) return null;
        var btn = Instantiate(selectionPrefab, layout, false);
        btn.gameObject.name = name ?? "Button";
        btn.gameObject.SetActive(true);
        var label = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null) label.text = name ?? string.Empty;
        if (btn.theEvent == null) btn.theEvent = new UnityEngine.Events.UnityEvent();
        btn.theEvent.RemoveAllListeners();
        if (onclick != null) btn.theEvent.AddListener(onclick);
        btn.theEvent.AddListener(CloseMenu);
        return btn;
    }

    public TheButton RegisterGroupButton(string name, Dictionary<string, UnityEngine.Events.UnityAction> onclicks)
    {
        if (selectionPrefab == null || layout == null) return null;
        var rootBtn = Instantiate(selectionPrefab, layout, false);
        rootBtn.gameObject.name = name ?? "Group";
        rootBtn.gameObject.SetActive(true);
        var label = rootBtn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null) label.text = (name ?? string.Empty) + " >";

        var panel = new GameObject("SubMenu_" + name, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        panel.transform.SetParent(rootBtn.transform, false);
        var rt = (RectTransform)panel.transform;
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(4f, 0f);
        rt.sizeDelta = new Vector2(width, height);
        var csf = panel.GetComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        if (onclicks != null)
        {
            foreach (var kv in onclicks)
            {
                var sub = Instantiate(selectionPrefab, panel.transform, false);
                sub.gameObject.name = kv.Key ?? "Option";
                sub.gameObject.SetActive(true);
                var sl = sub.GetComponentInChildren<TextMeshProUGUI>(true);
                if (sl != null) sl.text = kv.Key ?? string.Empty;
                if (sub.theEvent == null) sub.theEvent = new UnityEngine.Events.UnityEvent();
                sub.theEvent.RemoveAllListeners();
                var act = kv.Value;
                sub.theEvent.AddListener(() => { act?.Invoke(); CloseMenu(); });
            }
        }
        panel.SetActive(false);

        if (rootBtn.theEvent == null) rootBtn.theEvent = new UnityEngine.Events.UnityEvent();
        rootBtn.theEvent.RemoveAllListeners();
        rootBtn.theEvent.AddListener(() =>
        {
            CloseToMain();
            panel.SetActive(true);
            currentDisplay.Push(panel);
        });
        return rootBtn;
    }
}

internal sealed class PlantInfoBattlePause : MonoBehaviour
{
    private Board board;
    private (int Status, float Scale) previous;

    internal void Capture(Board owner, (int Status, float Scale) state)
    {
        board = owner;
        previous = state;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.Pause;
        Time.timeScale = 0f;
    }

    private void OnDisable()
    {
        if (board != null && board.isActiveAndEnabled && Board.Instance == board
            && GameAPP.theGameStatus == (int)GameAPP.GameStatus.Pause)
        {
            GameAPP.theGameStatus = previous.Status;
            Time.timeScale = previous.Scale;
        }
        board = null;
    }
}

}
