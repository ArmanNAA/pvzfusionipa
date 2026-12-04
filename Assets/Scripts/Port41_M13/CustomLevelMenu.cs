using System;
using System.IO;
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

public class CustomLevelMenu : BaseMenu
{
    private bool needCheck;
    public static bool local;
    public CustomButton_enterGame sampleLevel;
    public GameObject samplePage;
    public Transform pageHead;
    private int requestVersion;
    private bool loading;
    internal CustomButton_enterGame SelectedOnlineLevel { get; set; }

    [Serializable]
    private sealed class Catalog
    {
        public Entry[] levels;
        [Serializable]
        public sealed class Entry
        {
            public string levelId;
            public string levelName;
        }
    }

    private List<CustomButton_enterGame> levels = new List<CustomButton_enterGame>();
    public List<Transform> containers = new List<Transform>();
    private readonly List<CustomLevelData> localLevels = new List<CustomLevelData>();

    public CustomLevelMenu()
    {
    }
    protected override void Awake()
    {
        base.Awake();
    }
    private void Start() => InitLocalWindows();

    private void InitLocalWindows()
    {
        ResetPendingSelection();
        LevelManager.ReLoad();
        localLevels.Clear();
        var list = LevelManager.GetAllDynamicLevels();
        if (list != null)
            localLevels.AddRange(list.Where(level => level != null).OrderBy(level => level.LevelNumber));
        RebuildPages();
    }
    private void RebuildPages(Func<SerializedLevelData, bool> filter = null, Catalog catalog = null)
    {
        if (sampleLevel == null || pageHead == null) return;
        sampleLevel.gameObject.SetActive(false);
        if (samplePage != null) samplePage.SetActive(false);
        foreach (var entry in levels)
        {
            if (entry == null || entry.transform.parent != pageHead) continue;
            entry.gameObject.SetActive(false);
            entry.transform.SetParent(null, false);
            Destroy(entry.gameObject);
        }
        levels.Clear();

        containers ??= new List<Transform>();
        foreach (var page in containers)
        {
            if (page == null || page.parent != pageHead) continue;
            page.gameObject.SetActive(false);
            page.SetParent(null, false);
            Destroy(page.gameObject);
        }
        containers.Clear();

        int capacity = PageCapacity();
        Transform container = pageHead;
        CustomButton_enterGame AddTile()
        {
            if (samplePage != null && levels.Count % capacity == 0)
            {
                var page = Instantiate(samplePage, pageHead, false);
                page.SetActive(false);
                container = page.transform;
                containers.Add(container);
            }
            var button = Instantiate(sampleLevel, container, false);
            levels.Add(button);
            return button;
        }

        if (catalog != null)
        {
            foreach (var item in catalog.levels)
            {
                if (string.IsNullOrWhiteSpace(item?.levelId)) continue;
                var button = AddTile();
                button.useOriginalAction = false;
                button.SetOnlineLevelInfo(new OnlineLevelInfo { levelId = item.levelId, levelName = item.levelName });
                button.Init(item.levelName ?? item.levelId, PlantType.Peashooter);
                button.gameObject.SetActive(true);
            }
        }
        else foreach (var data in localLevels)
        {
            if (filter != null && (data.SerializedLevelData == null || !filter(data.SerializedLevelData))) continue;
            var button = AddTile();
            button.levelData = data;
            button._levelData = data;
            button.serializedLevel = data.SerializedLevelData;
            button.useOriginalAction = false;
            button.Init(string.IsNullOrEmpty(data.Name) ? $"自定义关卡 {data.LevelNumber}" : data.Name, PlantType.Peashooter);
            button.gameObject.SetActive(true);
        }
        if (pageHead.TryGetComponent<Page>(out var pager)) pager.Show(0);
        else if (containers.Count > 0) containers[0].gameObject.SetActive(true);
    }

    private int PageCapacity()
    {
        if (samplePage == null || samplePage.transform is not RectTransform rect ||
            !samplePage.TryGetComponent<GridLayoutGroup>(out var grid))
            return 1;
        float height = rect.rect.height;
        if (transform is RectTransform viewport)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            float bottom = float.PositiveInfinity;
            float top = float.NegativeInfinity;
            foreach (var point in corners)
            {
                float y = viewport.InverseTransformPoint(point).y;
                bottom = Mathf.Min(bottom, y);
                top = Mathf.Max(top, y);
            }
            height = Mathf.Min(top, viewport.rect.yMax) - Mathf.Max(bottom, viewport.rect.yMin + grid.cellSize.y);
        }
        int columns = Mathf.Max(1, Mathf.FloorToInt((rect.rect.width - grid.padding.horizontal + grid.spacing.x)
            / Mathf.Max(1f, grid.cellSize.x + grid.spacing.x)));
        int rows = Mathf.Max(1, Mathf.FloorToInt((height - grid.padding.vertical + grid.spacing.y)
            / Mathf.Max(1f, grid.cellSize.y + grid.spacing.y)));
        if (grid.constraint == GridLayoutGroup.Constraint.FixedColumnCount) columns = Mathf.Max(1, grid.constraintCount);
        if (grid.constraint == GridLayoutGroup.Constraint.FixedRowCount) rows = Mathf.Max(1, grid.constraintCount);
        return columns * rows;
    }

    private void InitOnlineWindow(bool needCheck)
    {
        this.needCheck = needCheck;
    }
    private void ResetPendingSelection()
    {
        requestVersion++;
        loading = false;
        SelectedOnlineLevel = null;
    }

    public override void OnHide()
    {
        base.OnHide();
        ResetPendingSelection();
    }

    public override void OnBackEnter()
    {
        base.OnBackEnter();
        InitLocalWindows();
    }

    private void ShowLocalCategory(Func<SerializedLevelData, bool> filter)
    {
        ResetPendingSelection();
        RebuildPages(filter);
    }

    public void IZ() => ShowLocalCategory(metadata => metadata.boardTag.isIZ);
    public void LoadOnlineFiles() => LoadCatalog().Forget();

    internal static async UniTask<string> ReadPublicLevel(string path, CancellationToken token)
    {
        using var request = UnityWebRequest.Get(OnlineLevelLoader.ServerBaseUrl + "/" + path);
        request.timeout = OnlineLevelLoader.TimeoutSeconds;
        await request.SendWebRequest().ToUniTask(cancellationToken: token);
        return request.downloadHandler.text;
    }

    private async UniTask LoadCatalog()
    {
        if (loading) return;
        int version = ++requestVersion;
        loading = true;
        try
        {
            var json = await ReadPublicLevel("user-levels", this.GetCancellationTokenOnDestroy());
            if (this == null || !isActiveAndEnabled || version != requestVersion) return;
            var catalog = JsonUtility.FromJson<Catalog>(json);
            if (catalog?.levels == null) throw new FormatException("无效的关卡列表");
            SelectedOnlineLevel = null;
            RebuildPages(catalog: catalog);
            if (levels.Count == 0) InGameText.Instance?.ShowText("暂无在线关卡", 2.5f, -400f);
        }
        catch (OperationCanceledException) { }
        catch (Exception error)
        {
            if (this != null && isActiveAndEnabled && version == requestVersion)
                InGameText.Instance?.ShowText("在线列表加载失败：" + error.Message, 3f, -400f);
        }
        finally { if (version == requestVersion) loading = false; }
    }

    public void LookAll() => InitLocalWindows();
    public void OpenFile()
    {
        ResetPendingSelection();
        string folder = LevelConstants.LevelFolderPath;
        try
        {
            Directory.CreateDirectory(folder);
            ShowDirectory(folder);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            InGameText.Instance?.ShowText(ex.Message, 3f, -400f);
        }
    }

    private RectTransform filesPanel;

    private void ShowDirectory(string folder)
    {
        string[] directories = Directory.GetDirectories(folder);
        string[] files = Directory.GetFiles(folder, "*.json");
        if (filesPanel != null)
        {
            filesPanel.gameObject.SetActive(false);
            Destroy(filesPanel.gameObject);
        }
        var panel = EvolutionCardPanel.MakeRect("LevelFiles", transform);
        filesPanel = panel;
        panel.anchorMin = new Vector2(0.15f, 0.10f);
        panel.anchorMax = new Vector2(0.85f, 0.90f);
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        panel.gameObject.AddComponent<Image>().color = new Color32(47, 40, 32, 255);
        var view = EvolutionCardPanel.MakeRect("Files", panel);
        InGameHudControls.Stretch(view);
        view.offsetMin = new Vector2(12f, 12f);
        view.offsetMax = new Vector2(-12f, -12f);
        view.gameObject.AddComponent<RectMask2D>();
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.viewport = view;
        var content = scroll.content = EvolutionCardPanel.MakeRect("Contents", view);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = content.pivot = Vector2.one;
        content.sizeDelta = Vector2.zero;
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 4f;
        layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        void Row(string title, Action click)
        {
            var row = EvolutionCardPanel.MakeRect(title, content);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            EvolutionCardPanel.StyleButton(row.gameObject.AddComponent<Button>(), title, () =>
            {
                try { click(); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is FormatException)
                { InGameText.Instance?.ShowText(ex.Message, 3f, -400f); }
            });
        }
        Row("关闭 " + Path.GetFileName(folder), () => Destroy(panel.gameObject));
        if (folder != LevelConstants.LevelFolderPath)
            Row("上一级", () => ShowDirectory(Path.GetDirectoryName(folder)));
        foreach (var path in directories.OrderBy(path => path))
            Row(Path.GetFileName(path) + "/", () => ShowDirectory(path));
        foreach (var path in files.OrderBy(path => path))
            Row(Path.GetFileName(path), () =>
            {
                if (!LevelLoader.TryRead(File.ReadAllText(path), Path.GetFileName(path), LevelSource.Custom,
                    out var entry, out var error) || !(entry.Data is CustomLevelData level))
                    throw new FormatException(error);
                Destroy(panel.gameObject);
                CustomMenu.OpenSavedDraft(this, level.SerializedLevelData);
            });
    }

    public void ReloadFiles()
    {
        InitLocalWindows();
    }
    public void ScaryPot() => ShowLocalCategory(metadata => metadata.boardTag.isScaryPot);
    public void Shooting() => ShowLocalCategory(metadata => metadata.boardTag.isShooting);
    public void SuperRandom() => ShowLocalCategory(metadata => metadata.boardTag.isSuperRandom || metadata.boardConfig?.applyRandomData == true);
}
