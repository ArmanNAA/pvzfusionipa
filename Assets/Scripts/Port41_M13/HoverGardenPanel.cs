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
using TaskType = TreasureTask.TaskType;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

public class HoverGardenPanel : BaseMenu
{
    public class Milestone
    {
    public HoverGardenKind Kind;
    public int Quality;
    public TextMeshProUGUI Label;
    public Image State;
    
    public Milestone() { }
    
    }

    [Serializable]
    public class Product
    {
    public HoverGardenTool Tool;
    public int Quality;
    public TheButton Button;
    public TextMeshProUGUI Name;
    public TextMeshProUGUI Price;
    public Image Icon;
    public Image QualityMark;
    public TextMeshProUGUI Description;
    public TextMeshProUGUI UnlockHint;
    
    public Product() { }
    
    }

    public class ResearchRow
    {
    public HoverGardenResearch Research;
    public TextMeshProUGUI Name;
    public TextMeshProUGUI Description;
    public TheButton Button;
    public TextMeshProUGUI Cost;
    
    public ResearchRow() { }
    
    }

    public HoverGardenManager Owner;
    public RectTransform Workshop;
    public RectTransform PlantInspector;
    public RectTransform RemovePlant;
    public RectTransform Help;
    public RectTransform Research;
    public RectTransform StageTools;
    public TheButton[] CloseButtons;
    public Product[] Products;
    public Product[] SpecialProducts;
    public ResearchRow[] ResearchRows;
    public Milestone[] Milestones;
    public TextMeshProUGUI ResearchBalance;
    public TextMeshProUGUI StageBalance;
    public TheButton ResearchButton;
    public TheButton StageToolsButton;
    public TheButton StageBackButton;
    public TheButton ResearchBackButton;
    public TextMeshProUGUI Balance;
    public TextMeshProUGUI CheckpointInfo;
    public TextMeshProUGUI EmergencyInfo;
    public TheButton EmergencyButton;
    public TheButton HelpButton;
    public TextMeshProUGUI InspectorTitle;
    public Image PlantPortrait;
    public TextMeshProUGUI PlantStats;
    public GameObject RecipeOptions;
    public GameObject DragHint;
    public TextMeshProUGUI RecipeTitle;
    public TheButton[] RecipeButtons;
    public TextMeshProUGUI[] RecipeLabels;
    public TheButton UpgradePlantButton;
    public TextMeshProUGUI UpgradePlantLabel;
    public TheButton RemovePlantButton;
    public TextMeshProUGUI RemovePlantLabel;
    public TheButton KeepPlantButton;
    public TheButton ConfirmRemoveButton;
    public TextMeshProUGUI RemovalWarning;
    public TextMeshProUGUI HelpText;
    public Color SelectedRecipeColor;
    public Color NormalRecipeColor;
    public RectTransform InventoryManagement;
    public RectTransform InventorySale;
    public RectTransform PlantBlacklist;
    public TheButton InventorySaleTab;
    public TheButton PlantBlacklistTab;
    public TheButton[] SellQualityButtons;
    public TextMeshProUGUI[] SellQualityLabels;
    public TheButton[] BlacklistAddButtons;
    public TextMeshProUGUI[] BlacklistAddLabels;
    public TheButton[] BlacklistRemoveButtons;
    public TextMeshProUGUI[] BlacklistRemoveLabels;
    public TheButton[] BlacklistPageButtons;
    public TextMeshProUGUI BlacklistInfo;

    public HoverGardenPanel()
    {
    }
    public override void OnBackEnter()
    {
        RefreshView();
    }
private void OnDisable()
    {
        if (Application.isPlaying)
            CursorChange.SetDefaultCursor();
    }
    public override void OnExit()
    {
        Owner?.OnPanelMenuExit(this);
    }
public override void OnHide()
    {
        Owner?.CancelVisualDrag();
        Owner?.ClearFocus();
        CursorChange.SetDefaultCursor();
    }
    protected override void Awake()
    {
        base.Awake();
        if (Application.isMobilePlatform)
        {
            if (HelpText != null && HelpText.text != null)
                HelpText.text = (EnglishRuntimeTranslator.SourceText(HelpText) ?? HelpText.text)
                    .Replace("鼠标停在向日葵上产阳光，停在育种葵上生产植物，停在上方种子卡上加快冷却。", "向日葵、育种葵和种子卡分别显示产出或冷却进度。")
                    .Replace("右键植物查看详情。", "");
            foreach (var hint in GetComponentsInChildren<TMP_Text>(true))
            {
                string source = EnglishRuntimeTranslator.SourceText(hint);
                if (source != null && source.Contains("鼠标悬浮效率"))
                    hint.text = source.Replace("鼠标悬浮效率", "悬停效率");
            }
        }
        foreach (var button in CloseButtons ?? Array.Empty<TheButton>())
            BindButton(button, PopMenu);
        BindButton(ResearchButton, () => ShowPanel(Research));
        BindButton(StageToolsButton, () => ShowPanel(StageTools));
        BindButton(StageBackButton, () => ShowPanel(Workshop));
        BindButton(ResearchBackButton, () => ShowPanel(Workshop));
        BindButton(HelpButton, () => ShowPanel(Help));
        BindButton(InventorySaleTab, () => SetInventoryTab(true));
        BindButton(PlantBlacklistTab, () => SetInventoryTab(false));
        foreach (var product in (Products ?? Array.Empty<Product>()).Concat(SpecialProducts ?? Array.Empty<Product>()))
        {
            if (product == null) continue;
            BindButton(product.Button, () =>
            {
                if (Owner == null) return;
                if (Owner.BuyTool(product.Tool, product.Quality)) RefreshView();
                else if (product.UnlockHint != null) product.UnlockHint.text = "当前不可购买";
            });
        }
        foreach (var row in ResearchRows ?? Array.Empty<ResearchRow>())
            if (row != null) BindButton(row.Button, () =>
            {
                if (Owner != null && Owner.BuyResearch(row.Research)) RefreshView();
            });
        if (SellQualityButtons != null)
        {
            for (int i = 0; i < SellQualityButtons.Length; i++)
            {
                int quality = i + 1;
                BindButton(SellQualityButtons[i], () =>
                {
                    if (Owner != null && Owner.SellInventoryQuality(quality) > 0) RefreshView();
                });
            }
        }
    }
    public void Bind(HoverGardenManager manager)
    {
        Owner = manager;
        RefreshView();
    }
    private void BindButton(TheButton button, Action action)
    {
        if (button == null) return;
        button.theEvent ??= new UnityEvent();
        button.theEvent.AddListener(() => { if (UIModalInput.CanReceive(this)) action(); });
        UISafeAreaAdapter.EnsureTouchTarget(button.HitGraphic);
    }
    private void SetInventoryTab(bool sale)
    {
        if (InventorySale != null) InventorySale.gameObject.SetActive(sale);
        if (PlantBlacklist != null) PlantBlacklist.gameObject.SetActive(!sale);
        RefreshView();
    }
    public void RefreshView()
    {
        var run = Owner?.Run;
        if (run == null) return;
        if (Balance != null) Balance.text = $"阳光 {Mathf.Max(0, run.totalSun - run.spentSun):0}";
        if (ResearchBalance != null) ResearchBalance.text = $"研究点 {run.researchPoints}";
        if (StageBalance != null) StageBalance.text = $"阳光 {Mathf.Max(0, run.totalSun - run.spentSun):0}";
        if (CheckpointInfo != null) CheckpointInfo.text = $"波次 {run.wave}　基地生命 {run.health}";
        if (EmergencyInfo != null) EmergencyInfo.text = $"剩余应急 {run.emergencies}";
        if (BlacklistInfo != null) BlacklistInfo.text = $"已屏蔽 {(run.plantBlacklist?.Count ?? 0)} 种植物";
        foreach (var product in (Products ?? Array.Empty<Product>()).Concat(SpecialProducts ?? Array.Empty<Product>()))
        {
            if (product == null) continue;
            if (product.Price != null) product.Price.text = Owner.ToolPrice(product.Tool, product.Quality).ToString();
            if (product.UnlockHint != null) product.UnlockHint.text = Owner.ToolUnlockText(product.Tool);
        }
        foreach (var row in ResearchRows ?? Array.Empty<ResearchRow>())
        {
            if (row == null) continue;
            if (row.Name != null) row.Name.text = Owner.ResearchName(row.Research);
            if (row.Description != null) row.Description.text = Owner.ResearchDescription(row.Research);
            int cost = Owner.ResearchCost(row.Research);
            if (row.Cost != null) row.Cost.text = cost.ToString();
            if (row.Button != null) row.Button.Interactable = cost > 0 && run.researchPoints >= cost;
        }
    }
    public void ShowPanel(RectTransform panel)
    {
        if (panel == null) return;
        foreach (var page in new[] { Workshop, PlantInspector, RemovePlant, Help, Research, StageTools, InventoryManagement })
            if (page != null) page.gameObject.SetActive(page == panel);
        RefreshView();
    }
private void Update()
    {
        Owner?.KeepPanelPaused();
    }
}
