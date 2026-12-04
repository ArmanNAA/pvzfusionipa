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

public class PlantDamageMenu : BaseMenu
{
    public RectTransform cardContent;
    public GameObject cardPrefab;
    public Transform cardParent;
    private Board board;
    public DamageReporter damageReporter;

    public PlantDamageMenu()
    {
    }
    protected override void Awake()
    {
        base.Awake();
        if (board == null) board = Board.Instance;
    }
private void InitCards()
    {
        Transform parent = cardParent != null ? cardParent : cardContent;
        if (parent == null || damageReporter?.ReportDic == null) return;
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            var ch = parent.GetChild(i);
            if (ch != null && ch.gameObject != cardPrefab) Destroy(ch.gameObject);
        }
        var sorted = damageReporter.ReportDic.OrderByDescending(kv => kv.Value).ToList();
        long maxDmg = Math.Max(1L, sorted.Count > 0 ? sorted[0].Value : 1L);
        for (int i = 0; i < sorted.Count; i++)
        {
            var kv = sorted[i];
            if (cardPrefab == null) break;
            var go = Instantiate(cardPrefab, parent, false);
            go.SetActive(true);
            var card = go.GetComponentInChildren<TheCard>(true);
            if (card != null) card.SetIcon(kv.Key);
            else go.GetComponentInChildren<CardUI>(true)?.ChangeCardSprite(kv.Key);
            var txt = (card as CardWithDamage)?.totalDamage ?? go.GetComponentInChildren<TextMeshProUGUI>(true);
            if (txt != null)
            {
                double pct = damageReporter.totalDamage > 0 ? (100.0 * kv.Value / damageReporter.totalDamage) : 0.0;
                txt.text = $"{AlmanacMgr.GetPlantName((int)kv.Key)}  {kv.Value:N0} ({pct:0.1}%)";
            }
            var slider = go.GetComponentInChildren<Slider>(true);
            if (slider != null) slider.value = (float)((double)kv.Value / maxDmg);
        }
    }
private void Start()
    {
        if (board == null) board = Board.Instance;
        damageReporter ??= board?.damageReporter;
        InitCards();
    }
}
