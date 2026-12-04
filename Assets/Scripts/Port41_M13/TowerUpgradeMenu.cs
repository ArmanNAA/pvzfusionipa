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

public class TowerUpgradeMenu : BaseMenu
{
    public static TowerUpgradeMenu Instance;
    public TowerPlant plant;
    public GameObject upgrade1;
    public GameObject upgrade2;
    public GameObject upgrade3;
    public TextMeshProUGUI des;
    public TextMeshProUGUI des2;
    public GameObject shootButton;
    private int basicCost;

    public TowerUpgradeMenu()
    {
    }
    protected override void Awake()
    {
        base.Awake();
        Instance = this;
        LayoutPanel();
    }

    private void LayoutPanel()
    {
        var panel = transform.Find("SeedLibrary") as RectTransform;
        if (panel == null) return;

        if (transform is RectTransform root)
        {
            InGameHudControls.Stretch(root);
            UISafeAreaAdapter.Attach(gameObject).UseViewportAnchorsOnly();
        }

        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0f, .5f);
        panel.localScale = Vector3.one;
        panel.anchoredPosition = new Vector2(24f, 0f);
        panel.sizeDelta = new Vector2(480f, 588f);

        LayoutOption(upgrade1, 227f);
        LayoutOption(upgrade2, 147f);
        LayoutOption(upgrade3, 67f);
        // The two authored descriptions formerly shared the same footprint.
        // Move the detail child first, then lay out both as independent fields.
        LayoutDescription(des2, panel, -24f, 104f, 22f);
        LayoutDescription(des, panel, -150f, 110f, 24f);

        LayoutFooter(panel.Find("Attack"), -112f, "射击");
        LayoutFooter(panel.Find("Cancel"), 112f, "关闭");
    }

    private static void LayoutOption(GameObject option, float y)
    {
        if (option == null || !(option.transform is RectTransform row)) return;
        Center(row, new Vector2(0f, y), new Vector2(432f, 70f));
        var title = LayoutButtonLabel(row);
        if (title != null)
        {
            title.rectTransform.offsetMax = new Vector2(-116f, -4f);
            title.alignment = TextAlignmentOptions.MidlineLeft;
        }
        var cost = FindCost(row);
        if (cost == null || !(cost.rectTransform.parent is RectTransform badge)) return;
        badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(1f, .5f);
        badge.localScale = Vector3.one;
        badge.anchoredPosition = new Vector2(-14f, 0f);
        badge.sizeDelta = new Vector2(100f, 40f);
        FitLabel(cost, TextAlignmentOptions.Center, 21f);
        if (badge.TryGetComponent<Graphic>(out var artwork)) artwork.raycastTarget = false;
    }

    private static void LayoutDescription(TextMeshProUGUI label, RectTransform panel, float y, float height, float fontSize)
    {
        if (label == null) return;
        var rect = label.rectTransform;
        rect.SetParent(panel, false);
        Center(rect, new Vector2(0f, y), new Vector2(408f, height));
        label.enableWordWrapping = true;
        label.enableAutoSizing = true;
        label.fontSizeMin = 18f;
        label.fontSizeMax = fontSize;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.color = new Color32(255, 226, 163, 255);
        label.raycastTarget = false;
    }

    private static void LayoutFooter(Transform control, float x, string title)
    {
        if (!(control is RectTransform button)) return;
        Center(button, new Vector2(x, -244f), new Vector2(208f, 58f));
        var label = LayoutButtonLabel(button);
        if (label != null) label.text = title;
    }

    private static TextMeshProUGUI LayoutButtonLabel(RectTransform row)
    {
        var duplicate = row.Find("Text_shadow");
        if (duplicate != null) duplicate.gameObject.SetActive(false);
        var title = row.Find("Text")?.GetComponent<TextMeshProUGUI>();
        if (title != null) FitLabel(title, TextAlignmentOptions.Center, 28f);
        return title;
    }

    private static void FitLabel(TextMeshProUGUI label, TextAlignmentOptions alignment, float fontSize)
    {
        var rect = label.rectTransform;
        InGameHudControls.Stretch(rect);
        rect.offsetMin = new Vector2(12f, 4f);
        rect.offsetMax = new Vector2(-12f, -4f);
        label.enableWordWrapping = false;
        label.enableAutoSizing = true;
        label.fontSizeMin = 16f;
        label.fontSizeMax = fontSize;
        label.alignment = alignment;
        label.color = new Color32(255, 226, 163, 255);
        label.raycastTarget = false;
    }

    private static void Center(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.localScale = Vector3.one;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static TextMeshProUGUI FindCost(Transform row)
    {
        foreach (Transform child in row)
            if (child.name.StartsWith("Cost", StringComparison.Ordinal))
                return child.GetComponentInChildren<TextMeshProUGUI>(true);
        return null;
    }

    public void Quit() => PopMenu();
    private int BasicUpgradeCost => basicCost / 25 * 10;

    public void Select1() => SelectUpgrade(TowerUpgradeType.Upgraded);
    public void Select2() => SelectUpgrade(TowerUpgradeType.BranchA);
    public void Select3() => SelectUpgrade(TowerUpgradeType.BranchB);

    private void SelectUpgrade(TowerUpgradeType selection)
    {
        if (plant == null || plant.board == null)
        {
            Quit();
            return;
        }

        var current = plant.upgradeType;
        bool isBasic = selection == TowerUpgradeType.Upgraded;
        if (isBasic ? current != TowerUpgradeType.Default : current != TowerUpgradeType.Upgraded)
        {
            string reason = isBasic ? "你已经升级了该选项"
                : current == TowerUpgradeType.Default ? "需要先升级基础强化"
                : current == selection ? "已有此升级" : "已选择另一分支";
            ShowUpgradeError(reason);
            return;
        }

        int cost = isBasic ? BasicUpgradeCost : basicCost;
        Board targetBoard = plant.board;
        if (targetBoard.theSun < cost)
        {
            ShowUpgradeError($"阳光不足，需要{cost}");
            return;
        }

        plant.Upgrade(selection);
        targetBoard.UseSun(cost);
        SetText();
    }

    private static void ShowUpgradeError(string reason)
    {
        InGameText.Instance?.ShowText(reason, 3f, -400f);
        GameAPP.PlaySound(26, 0.5f, 1f);
    }

    private void SetText()
    {
        if (plant == null) return;
        if (des != null)
        {
            string interval = plant.attackSpeed > 0f ? $"{plant.thePlantAttackInterval / plant.attackSpeed:F2} 秒" : "暂停";
            string detail = plant.GetUniqueText();
            des.text = $"血量：{plant.thePlantHealth}/{plant.thePlantMaxHealth}\n伤害：{plant.Damage}\n攻击间隔：{interval}";
            if (!string.IsNullOrEmpty(detail)) des.text += "\n" + detail;
        }

        var pt = (PlantType)plant.thePlantType;
        string branchA = "分支强化 A";
        string branchB = "分支强化 B";
        if (TowerData.TowerUpgradeDescription != null && TowerData.TowerUpgradeDescription.TryGetValue(pt, out var pair))
        {
            branchA = pair.Item1;
            branchB = pair.Item2;
        }
        if (des2 != null)
            des2.text = $"路线1：{branchA}\n路线2：{branchB}";

        SetOption(upgrade1, "基础升级", BasicUpgradeCost);
        SetOption(upgrade2, "路线1", basicCost);
        SetOption(upgrade3, "路线2", basicCost);
        bool canChooseBranch = plant.upgradeType != TowerUpgradeType.BranchA
            && plant.upgradeType != TowerUpgradeType.BranchB;
        if (upgrade2 != null) upgrade2.SetActive(canChooseBranch);
        if (upgrade3 != null) upgrade3.SetActive(canChooseBranch);
    }

    private static void SetOption(GameObject option, string title, int price)
    {
        if (option == null) return;
        var caption = option.transform.Find("Text")?.GetComponent<TextMeshProUGUI>();
        if (caption != null) caption.text = title;
        var cost = FindCost(option.transform);
        if (cost != null) cost.text = price.ToString();
    }

    public void Shoot()
    {
        if (plant != null) plant.Shoot();
        Quit();
    }
    private void Start()
    {
        if (plant != null)
        {
            var pd = PlantDataManager.GetPlantData(plant.thePlantType);
            basicCost = Mathf.RoundToInt(pd.cardPrice);
        }
        else
        {
            basicCost = 100;
        }
        SetText();
        if (shootButton != null) shootButton.SetActive(plant is Tower_doomFume);
    }
    private void Update()
    {
        if (plant == null || plant.thePlantHealth <= 0)
        {
            Quit();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape))
            Quit();
    }
}
