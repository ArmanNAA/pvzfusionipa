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

public class AdvantureStarMenu : BaseMenu
{
    public static AdvantureStarMenu Instance;
    public static List<TalentData> talentDatas;
    public RectTransform talents;
    public TextMeshProUGUI restStar;
    private readonly List<TalentNode> talentNodes = new List<TalentNode>();

    public AdvantureStarMenu()
    {
    }
    protected override void Awake()
    {
        base.Awake();
        Instance = this;
        ClampEdgeButtons();
    }

    private void ClampEdgeButtons()
    {
        float footerTop = -540f;
        foreach (string childName in new[] { "Goback", "ResetAward" })
        {
            if (!(transform.Find(childName) is RectTransform rect)) continue;
            if (Mathf.Abs(rect.localScale.x - 1f) < 0.01f && rect.sizeDelta.y >= 180f)
                rect.localScale *= 0.68f;
            float halfW = rect.sizeDelta.x * 0.5f * Mathf.Abs(rect.localScale.x);
            float halfH = rect.sizeDelta.y * 0.5f * Mathf.Abs(rect.localScale.y);
            rect.anchoredPosition = new Vector2(
                Mathf.Clamp(rect.anchoredPosition.x, -960f + halfW + 16f, 960f - halfW - 16f),
                Mathf.Clamp(rect.anchoredPosition.y, -540f + halfH + 12f, 540f - halfH - 12f));
            footerTop = Mathf.Max(footerTop, rect.anchoredPosition.y + halfH);
        }
        if (transform.Find("Mask") is RectTransform maskRect)
        {
            float top = maskRect.anchoredPosition.y + maskRect.sizeDelta.y * 0.5f;
            float bottom = Mathf.Max(maskRect.anchoredPosition.y - maskRect.sizeDelta.y * 0.5f, footerTop + 8f);
            if (top > bottom + 200f)
            {
                maskRect.anchoredPosition = new Vector2(maskRect.anchoredPosition.x, (top + bottom) * 0.5f);
                maskRect.sizeDelta = new Vector2(maskRect.sizeDelta.x, top - bottom);
            }
        }
    }
    protected override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }
    private void GetNodes()
    {
        talentNodes.Clear();
        if (talents != null)
        {
            foreach (var child in Lawnf.GetChilds(talents))
            {
                if (child != null && child.TryGetComponent<TalentNode>(out var node))
                    talentNodes.Add(node);
            }
        }
        if (talentDatas == null)
        {
            var reg = TalentRegistry.LoadAll();
            talentDatas = reg?.talentDatas ?? new List<TalentData>();
        }
        foreach (var node in talentNodes)
        {
            if (node == null) continue;
            var td = talentDatas.FirstOrDefault(t => t != null && t.id == node.id);
            td?.Load(node);
        }
    }
    private void InitTalents()
    {
        var data = AdvantureConfig.data;
        foreach (var node in talentNodes)
        {
            if (node == null) continue;
            node.Init();
            node.CheckLock();
            if (node.trophy != null)
            {
                bool active = data?.talents != null && data.talents.Contains(node.TalentType);
                node.trophy.SetActive(active);
            }
        }
        UpdateStarText();
    }
    public void ResetAward()
    {
        if (AdvantureConfig.data != null)
        {
            AdvantureConfig.data.talents?.Clear();
            AdvantureConfig.data._talents?.Clear();
        }
        InitTalents();
        SaveInfo.Instance?.SavePlayerData();
    }
    private void Start()
    {
        GetNodes();
        InitTalents();
    }
    public void UpdateStarText()
    {
        if (restStar == null) return;
        int rest = AdvantureConfig.data != null ? AdvantureConfig.data.RestStar : 0;
        restStar.text = $"剩余星辉：{rest}";
    }
}
