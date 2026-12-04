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

public class AdvantureEvolutionMenu : BaseMenu
{
    public PlantType thePlantType;
    public CustomizedPlant customizedPlant;
    public CustomizedPlant rolledCustomizedPlant;
    [Header("原来的植物")]
    public Transform axis;
    public Transform axis2;
    public List<TextMeshProUGUI> plantName = new List<TextMeshProUGUI>();
    public TextMeshProUGUI dataText;
    public GameObject plantObject;
    [Header("超进化植物")]
    public Transform axis_new;
    public Transform axis2_new;
    public List<TextMeshProUGUI> plantName_new = new List<TextMeshProUGUI>();
    public TextMeshProUGUI dataText_new;
    public GameObject plantObject_new;
    public TextMeshProUGUI normalStarCount;
    public TextMeshProUGUI hardStarCount;
    [SerializeField, Min(1)] private int normalRollCost = 1;
    [SerializeField, Min(1)] private int advancedRollCost = 1;
    private AdvantureData rollOwner;

    public AdvantureEvolutionMenu()
    {
    }
    private void ApplyFromDataOrigin(CustomizedPlant data)
    {
        if (data == null) return;
        rolledCustomizedPlant = data;
        UpdateText(data, dataText);
    }
    protected override void Awake()
    {
        base.Awake();
        ClampBackButton();
        rolledCustomizedPlant = null;
        if (thePlantType == PlantType.Nothing)
            thePlantType = PlantType.Peashooter;
        SetPlant(thePlantType);
        RefreshBalances();
    }

    protected override void OnDestroy()
    {
        DestroyPreview(ref plantObject);
        DestroyPreview(ref plantObject_new);
        base.OnDestroy();
    }

    private void ClampBackButton()
    {
        if (!(transform.Find("Goback") is RectTransform goback)) return;
        float halfW = goback.sizeDelta.x * 0.5f * Mathf.Abs(goback.localScale.x);
        float halfH = goback.sizeDelta.y * 0.5f * Mathf.Abs(goback.localScale.y);
        goback.anchoredPosition = new Vector2(
            Mathf.Max(goback.anchoredPosition.x, -960f + halfW + 16f),
            Mathf.Max(goback.anchoredPosition.y, -540f + halfH + 16f));
    }

    private static void DestroyPreview(ref GameObject slot)
    {
        if (slot == null) return;
        var stand = slot.transform.parent != null && slot.transform.parent.name == "Preview stand"
            ? slot.transform.parent.gameObject : slot;
        slot = null;
        if (Application.isPlaying) Destroy(stand);
        else DestroyImmediate(stand);
    }

    private void MountPreview(ref GameObject slot, Transform primary, Transform doubleBox, PlantType pt)
    {
        DestroyPreview(ref slot);
        Transform anchor = (TypeMgr.DoubleBoxPlants((int)pt) ? doubleBox : primary) ?? primary ?? doubleBox;
        if (anchor == null) return;
        var background = anchor.parent != null ? anchor.parent.Find("Background")?.GetComponent<Image>() : null;
        var portrait = Round17MenuBindings.GetPlantPortrait((int)pt);
        Round17MenuBindings.ShowPortrait(anchor, portrait, background);
        Transform host = background != null ? background.transform : anchor;
        slot = host != null ? host.Find("Almanac portrait")?.gameObject : null;
    }

    private static CustomizedPlant ValidStats(CustomizedPlant data) => data != null && data.theHealth > 0 ? data : null;
    private string GetDiffText(float diff, bool reverseColor = false)
    {
        if (Mathf.Approximately(diff, 0f)) return "0";
        return diff > 0f ? $"+{diff:0.#}" : $"{diff:0.#}";
    }
    private CustomizedPlant GetOriginalData() => ReadBaseStats(thePlantType);

    private static CustomizedPlant ReadBaseStats(PlantType type)
    {
        var stats = PlantDataManager.GetPlantOriginalData(type);
        if (stats.plantHealth <= 0f) return null;
        return new CustomizedPlant
        {
            thePlantType = type,
            attackDamage = Mathf.RoundToInt(stats.attackDamage),
            theHealth = Mathf.RoundToInt(stats.plantHealth),
            attackInterval = stats.attackInterval,
            cost = Mathf.RoundToInt(stats.cardPrice),
            cd = stats.coolDownTime
        };
    }
    private string GetPercentDiffText(float diff)
    {
        return $"{diff * 100f:+0.#;-0.#;0}%";
    }
    public void RollEvolution() => Roll(false);

    public void RollEvolutionGood() => Roll(true);

    private void Roll(bool advanced)
    {
        var owner = AdvantureConfig.data;
        var original = GetOriginalData();
        if (owner?.plantDevelopData == null || original == null) return;
        var current = owner.plantDevelopData.plants?.Find(p => p != null && p.thePlantType == thePlantType);
        var rolled = new CustomizedPlant();
        rolled.Copy(current ?? original);
        ref int balance = ref (advanced ? ref owner.enpowerStarCount_hard : ref owner.enpowerStarCount);
        int cost = GameAPP.developerMode ? 0 : Mathf.Max(1, advanced ? advancedRollCost : normalRollCost);
        if (balance < cost)
        {
            InGameText.Instance?.ShowText("强化点数不足", 2f, -400f);
            return;
        }
        if (advanced)
        {
            rolled.strikeRate = Mathf.Clamp(rolled.strikeRate + UnityEngine.Random.Range(0f, .1f), 0f, 1f);
            rolled.strikeDamage = Mathf.Clamp(rolled.strikeDamage + UnityEngine.Random.Range(0f, .3f), 0f, 3f);
            rolled.damageMultiplier = Mathf.Clamp(rolled.damageMultiplier + UnityEngine.Random.Range(0f, .15f), 0f, 1.5f);
        }
        else
        {
            rolled.theHealth = Mathf.Clamp(rolled.theHealth + (int)(rolled.theHealth * UnityEngine.Random.Range(0f, .1f)),
                original.theHealth, 10 * original.theHealth);
            rolled.attackDamage = Mathf.Clamp(rolled.attackDamage + (int)(rolled.attackDamage * UnityEngine.Random.Range(0f, .1f)),
                original.attackDamage, 10 * original.attackDamage);
            rolled.attackInterval = Mathf.Clamp(rolled.attackInterval * (1f - UnityEngine.Random.Range(0f, .1f)),
                original.attackInterval * .25f, original.attackInterval);
        }
        // The current menu has two strengthening actions and no separate Save button.
        var previousRoll = rolledCustomizedPlant;
        balance -= cost;
        rolledCustomizedPlant = rolled;
        rollOwner = owner;
        if (!CommitRoll())
        {
            balance += cost;
            rolledCustomizedPlant = previousRoll;
            rollOwner = null;
            return;
        }
        RefreshBalances();
        UseRolledData();
        GameAPP.PlaySound(26);
    }

    private void RefreshBalances()
    {
        var owner = AdvantureConfig.data;
        if (normalStarCount != null) normalStarCount.text = (owner?.enpowerStarCount ?? 0).ToString();
        if (hardStarCount != null) hardStarCount.text = (owner?.enpowerStarCount_hard ?? 0).ToString();
    }

    public void Save() => CommitRoll();

    private bool CommitRoll()
    {
        var develop = PlantDevelopData.Instance;
        if (rolledCustomizedPlant == null || rollOwner == null || rollOwner != AdvantureConfig.data || develop == null)
            return false;
        var saved = new CustomizedPlant();
        saved.Copy(rolledCustomizedPlant);
        var previous = develop.plants?.ToList() ?? new List<CustomizedPlant>();
        develop.plants ??= new List<CustomizedPlant>();
        develop.CustomizePlant(saved);
        if (!EvolutionModeSaves.Current.SaveStarAdventure(rollOwner))
        {
            develop.plants = previous;
            PlantDataManager.ReloadProfile();
            InGameText.Instance?.ShowText("无法保存强化结果，请重试", 2f, -400f);
            return false;
        }
        SaveInfo.Instance?.SavePlayerData();
        customizedPlant = saved;
        rollOwner = null;
        return true;
    }
    private void SetPlant(PlantType thePlantType)
    {
        this.thePlantType = thePlantType;
        var baseData = GetOriginalData();
        var existing = AdvantureConfig.data?.plantDevelopData?.plants?.FirstOrDefault(p => p != null && p.thePlantType == thePlantType);
        if (existing != null)
        {
            customizedPlant = new CustomizedPlant();
            customizedPlant.Copy(existing);
        }
        else
        {
            customizedPlant = baseData;
        }
        MountPreview(ref plantObject, axis, axis2, thePlantType);
        string name = Lawnf.GetName((int)thePlantType);
        if (string.IsNullOrEmpty(name)) name = AlmanacMgr.GetPlantName((int)thePlantType);
        foreach (var label in plantName)
            if (label != null) label.text = name;
        if (dataText != null && dataText != dataText_new && baseData != null)
            UpdateText(customizedPlant, dataText);
        SetPlant2(thePlantType);
    }
    private void SetPlant2(PlantType thePlantType)
    {
        MountPreview(ref plantObject_new, axis_new, axis2_new, thePlantType);
        string name = Lawnf.GetName((int)thePlantType);
        if (string.IsNullOrEmpty(name)) name = AlmanacMgr.GetPlantName((int)thePlantType);
        foreach (var label in plantName_new)
            if (label != null) label.text = name;
        UpdateText(ValidStats(rolledCustomizedPlant) ?? ValidStats(customizedPlant) ?? GetOriginalData(), dataText_new ?? dataText);
    }
    public void BindStage(PlantType root, PlantType type, StageConfig stage)
    {
        rollOwner = null;
        rolledCustomizedPlant = null;
        SetPlant(root);
        SetPlant2(type);
        if (stage == null) return;
        rolledCustomizedPlant = new CustomizedPlant
        {
            thePlantType = type,
            attackDamage = Mathf.RoundToInt(stage.attackDamage),
            theHealth = Mathf.RoundToInt(stage.maxHealth),
            attackInterval = stage.attackInterval
        };
        UpdateText(rolledCustomizedPlant, dataText_new ?? dataText);
    }
    private void UpdateText(CustomizedPlant data, TextMeshProUGUI textMesh)
    {
        if (textMesh == null || data == null) return;
        var origin = ReadBaseStats(data.thePlantType) ?? data;
        int dmgDiff = data.attackDamage - origin.attackDamage;
        int hpDiff = data.theHealth - origin.theHealth;
        float ivDiff = data.attackInterval - origin.attackInterval;
        string dStr = dmgDiff != 0 ? $" ({GetDiffText(dmgDiff)})" : string.Empty;
        string hStr = hpDiff != 0 ? $" ({GetDiffText(hpDiff)})" : string.Empty;
        string iStr = !Mathf.Approximately(ivDiff, 0f) ? $" ({GetPercentDiffText(ivDiff / Mathf.Max(0.1f, origin.attackInterval))})" : string.Empty;
        string empowerment = data.empowerments?.Count > 0 ? string.Join("、", data.empowerments) : "无";
        textMesh.text = $"伤害 {data.attackDamage}{dStr}\n生命 {data.theHealth}{hStr}\n攻击间隔 {data.attackInterval:0.##}{iStr}"
            + $"\n暴击率 {data.strikeRate:P1} ({GetPercentDiffText(data.strikeRate - origin.strikeRate)})"
            + $"\n暴击伤害 {data.strikeDamage:P1} ({GetPercentDiffText(data.strikeDamage - origin.strikeDamage)})"
            + $"\n伤害加成 {data.damageMultiplier:P1} ({GetPercentDiffText(data.damageMultiplier - origin.damageMultiplier)})"
            + $"\n价格 {data.cost} ({GetDiffText(data.cost - origin.cost)})  冷却 {data.cd:0.##}秒 ({GetDiffText(data.cd - origin.cd)})"
            + $"\n赋能 {empowerment}";
    }
    public void UseRolledData()
    {
        if (ValidStats(rolledCustomizedPlant) != null) UpdateText(rolledCustomizedPlant, dataText_new ?? dataText);
    }
}
