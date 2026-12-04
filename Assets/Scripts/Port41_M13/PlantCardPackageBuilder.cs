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

public class PlantCardPackageBuilder : MonoBehaviour
{
    private const int CardInOnePage = 63;
    [Header("预制体？")]
    public Page sampleGroup;
    public UIButton sampleButton;
    [Header("按钮")]
    public UIButton lastPage;
    public UIButton nextPage;
    [Header("文本")]
    public TextMeshProUGUI text;
    private readonly Dictionary<string, Page> groups = new Dictionary<string, Page>();
    private Page currentShow;

    public PlantCardPackageBuilder()
    {
    }
    private void Awake()
    {
        var all = Lawnf.GetAllPlantTypes();
        if (all != null)
        {
            RegisterGroup("全部植物", all);
            RegisterGroup("基础植物", all.Where(p => Lawnf.IsBasicPlant((int)p)).ToList());
            RegisterGroup("融合植物", all.Where(p => Lawnf.IsSecondPlant((int)p)).ToList());
            RegisterGroup("超级植物", all.Where(p => Lawnf.IsSuperPlant((int)p)).ToList());
            RegisterGroup("究极植物", all.Where(p => Lawnf.IsUltiPlant((int)p)).ToList());
        }
        if (lastPage != null)
        {
            lastPage.clickEvent ??= new UnityEvent();
            lastPage.clickEvent.RemoveAllListeners();
            lastPage.clickEvent.AddListener(LastPage);
        }
        if (nextPage != null)
        {
            nextPage.clickEvent ??= new UnityEvent();
            nextPage.clickEvent.RemoveAllListeners();
            nextPage.clickEvent.AddListener(NextPage);
        }
    }
    private void LastPage()
    {
        currentShow?.LastPage();
        UpdateText();
    }
    private void Look(string name)
    {
        if (string.IsNullOrEmpty(name) || !groups.TryGetValue(name, out var target) || target == null) return;
        foreach (var kv in groups)
        {
            if (kv.Value != null)
                kv.Value.gameObject.SetActive(kv.Key == name);
        }
        currentShow = target;
        target.Show(0);
        UpdateText();
    }
    private void NextPage()
    {
        currentShow?.NextPage();
        UpdateText();
    }
    private void RegisterButton(string name)
    {
        if (sampleButton == null || string.IsNullOrEmpty(name)) return;
        if (sampleButton != nextPage && sampleButton != lastPage)
            sampleButton.gameObject.SetActive(false);
        var btn = Instantiate(sampleButton, sampleButton.transform.parent, false);
        btn.gameObject.SetActive(true);
        btn.name = name;
        var label = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null) label.text = name;
        btn.clickEvent ??= new UnityEvent();
        btn.clickEvent.RemoveAllListeners();
        btn.clickEvent.AddListener(() => Look(name));
    }
    private void RegisterGroup(string name, List<PlantType> plants)
    {
        if (string.IsNullOrEmpty(name) || sampleGroup == null || plants == null) return;
        sampleGroup.gameObject.SetActive(false);
        var page = Instantiate(sampleGroup, sampleGroup.transform.parent, false);
        page.name = $"Group_{name}";
        page.gameObject.SetActive(false);
        Transform subTemplate = page.transform.childCount > 0 ? page.transform.GetChild(0) : null;
        int pageCount = Math.Max(1, Mathf.CeilToInt(plants.Count / (float)CardInOnePage));
        for (int p = 0; p < pageCount; p++)
        {
            Transform pageRoot;
            if (subTemplate != null)
            {
                pageRoot = p == 0 ? subTemplate : Instantiate(subTemplate, page.transform, false);
                pageRoot.gameObject.SetActive(p == 0);
            }
            else
            {
                var go = new GameObject($"Page_{p}", typeof(RectTransform));
                go.transform.SetParent(page.transform, false);
                go.SetActive(p == 0);
                pageRoot = go.transform;
            }
        }
        for (int i = 0; i < plants.Count; i++)
        {
            var cardGo = new GameObject($"Card_{plants[i]}", typeof(RectTransform), typeof(Image), typeof(CardUI));
            cardGo.transform.SetParent(page.transform.GetChild(i / CardInOnePage), false);
            var card = cardGo.GetComponent<CardUI>();
            card.theSeedType = (int)plants[i];
            card.thePlantType = plants[i];
            var pd = PlantDataManager.GetPlantData((int)plants[i]);
            card.theSeedCost = pd.cardPrice > 0f ? (int)pd.cardPrice : 100;
            card.fullCD = pd.coolDownTime > 0f ? pd.coolDownTime : 7.5f;
            card.ChangeCardSprite(plants[i]);
        }
        groups[name] = page;
        RegisterButton(name);
    }
    private void Start()
    {
        if (groups.Count > 0)
            Look(groups.Keys.First());
    }
    private void UpdateText()
    {
        if (text == null || currentShow == null) return;
        text.text = $"{currentShow.Current + 1}/{currentShow.transform.childCount}";
    }
}
