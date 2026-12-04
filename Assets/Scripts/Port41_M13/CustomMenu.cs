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

public class CustomMenu : BaseMenu
{
    public static CustomMenu Instance;
    public static SerializedLevelData _levelData;
    public SerializedLevelData levelData;
    private static SerializedLevelData openingDraft;
    private static SerializedLevelData lastExport;

    public static void OpenSavedDraft(BaseMenu owner, SerializedLevelData draft)
    {
        if (owner == null || draft == null) return;
        openingDraft = draft;
        try { owner.PushMenuUp("CustomMenu"); }
        finally { openingDraft = null; }
    }
    [Header("场景设置")]
    public RectTransform ScenesContent;
    public RectTransform CurrentSceneContainer;
    public CustomButton_scene FirstSceneButton;
    [Header("波数设置")]
    public TMP_InputField waveInput;
    [Header("阳光设置")]
    public TMP_InputField sunInput;
    [Header("关卡名、编号等设置")]
    public TMP_InputField nameInput;
    public TMP_InputField levelNumberInput;
    [Header("设置页面")]
    public List<CustomMenu_page> pages = new List<CustomMenu_page>();
    public Page page;
    public GameObject lastPage;
    public GameObject nextPage;
    public GameObject openPageButton;
    public GameObject closePageButton;
    public GameObject closeMenuButton;

    public SerializedLevelData LevelData => levelData != null ? levelData : (_levelData ??= new SerializedLevelData { startSun = 500, maxWave = 10, levelNumber = 1, cardCount = 14, boardConfig = new BoardConfig() });

    public CustomMenu()
    {
    }
    protected override void Awake()
    {
        base.Awake();
        Instance = this;
        if (openingDraft != null)
        {
            levelData = openingDraft.Copy();
            openingDraft = null;
        }
        else if (_levelData != null && !ReferenceEquals(_levelData, lastExport))
        {
            // Existing detail menus pass an edit request through the original static field.
            levelData = _levelData.Copy();
            _levelData = null;
        }
        else if (levelData == null || (levelData.levelNumber == 0 && levelData.maxWave == 0))
        {
            levelData = new SerializedLevelData
            {
                startSun = 500,
                maxWave = 10,
                levelNumber = 1,
                cardCount = 14,
                eventNodeGraph = EventNodeGraph.CreateCurrent(),
                name = "自定义关卡",
                boardConfig = new BoardConfig()
            };
        }
        InitScene();
        LoadOriginalSettings();
        if (Application.isMobilePlatform)
        {
            foreach (var hint in GetComponentsInChildren<TMP_Text>(true))
                if (EnglishRuntimeTranslator.SourceText(hint) is string source && source.Contains("鼠标右键创建节点") && source.Contains("滚轮缩放"))
                    hint.text = "点按编辑工具添加节点。拖动端口连线，双指平移或缩放画布。";
        }
    }
    public void ClosePage()
    {
        if (page != null) page.gameObject.SetActive(false);
        if (closePageButton != null) closePageButton.SetActive(false);
        if (openPageButton != null) openPageButton.SetActive(true);
        if (lastPage != null) lastPage.SetActive(false);
        if (nextPage != null) nextPage.SetActive(false);
    }
    public void EnterSettingLevel()
    {
        ExportLevel();
        var sld = LevelData;
        var built = sld.BuildLevel();
        LevelManager.Active();
        LevelManager.registry?.RegisterDynamicLevel(built, true);
        CursorChange.SetDefaultCursor();
        UIMgr.EnterGame((int)LevelType.CustomLevel, sld.levelNumber);
    }
    public void ExportLevel()
    {
        var sld = LevelData;
        if (pages != null)
        {
            foreach (var p in pages)
            {
                if (p != null) p.OnExport();
            }
        }
        SetName();
        SetNumber();
        SetSun();
        SetWave();
        lastExport = _levelData = sld.Copy();
        try
        {
            if (string.IsNullOrEmpty(sld.name)) sld.name = $"Custom_{sld.levelNumber}";
            LevelManager.SaveLevelData(sld);
            InGameText.Instance?.ShowText($"已保存自定义关卡：{sld.name}", 2.5f, -400f);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[CustomMenu] SaveLevelData warning: " + ex.Message);
        }
    }
    public void GotoPage(int page)
    {
        if (this.page == null) return;
        this.page.gameObject.SetActive(true);
        this.page.Show(page);
        if (openPageButton != null) openPageButton.SetActive(false);
        if (closePageButton != null) closePageButton.SetActive(true);
        if (lastPage != null) lastPage.SetActive(true);
        if (nextPage != null) nextPage.SetActive(true);
        CursorChange.SetDefaultCursor();
    }
    private void InitScene()
    {
        if (ScenesContent == null || FirstSceneButton == null) return;
        FirstSceneButton.gameObject.SetActive(false);
        foreach (var kv in MapData_cs.SceneName)
        {
            var btn = Instantiate(FirstSceneButton, ScenesContent, false);
            btn.gameObject.SetActive(true);
            btn.sceneType = kv.Key;
            if (btn.sceneText != null) btn.sceneText.text = kv.Value;
            var captured = btn;
            btn.theEvent ??= new UnityEvent();
            btn.theEvent.RemoveAllListeners();
            btn.theEvent.AddListener(() => SetScene(captured));
        }
    }
    public void LoadOriginalSettings()
    {
        var sld = LevelData;
        if (waveInput != null) waveInput.text = sld.maxWave.ToString();
        if (sunInput != null) sunInput.text = sld.startSun.ToString();
        if (nameInput != null) nameInput.text = sld.name ?? string.Empty;
        if (levelNumberInput != null) levelNumberInput.text = sld.levelNumber.ToString();
        if (pages != null)
        {
            foreach (var p in pages)
            {
                if (p != null) p.LoadOriginalSettings();
            }
        }
    }
    public void SetName()
    {
        if (nameInput != null) LevelData.name = nameInput.text ?? string.Empty;
    }
    public void SetNumber()
    {
        if (levelNumberInput != null && int.TryParse(levelNumberInput.text, out int num))
        {
            LevelData.levelNumber = Math.Max(1, num);
            levelNumberInput.text = LevelData.levelNumber.ToString();
        }
    }
    public void SetScene(CustomButton_scene customButton_Scene)
    {
        if (customButton_Scene == null) return;
        LevelData.sceneType = customButton_Scene.sceneType;
        if (CurrentSceneContainer != null)
        {
            for (int i = CurrentSceneContainer.childCount - 1; i >= 0; i--)
                Destroy(CurrentSceneContainer.GetChild(i).gameObject);
            var clone = Instantiate(customButton_Scene, CurrentSceneContainer, false);
            clone.gameObject.SetActive(true);
            if (clone.transform is RectTransform rt) rt.anchoredPosition = Vector2.zero;
        }
    }
    public void SetSpawnZombie()
    {
        GotoPage(0);
    }
    public void SetSun()
    {
        if (sunInput != null && int.TryParse(sunInput.text, out int sun))
            LevelData.startSun = Math.Max(0, sun);
    }
    public void SetWave()
    {
        if (waveInput != null && int.TryParse(waveInput.text, out int w))
        {
            LevelData.maxWave = Mathf.Clamp(w, 1, 200);
            waveInput.text = LevelData.maxWave.ToString();
        }
    }
}
