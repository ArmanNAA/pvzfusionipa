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

public class TreasureSettleMenu : BaseMenu
{
    public GameObject samplePage;
    public Transform library;
    private bool hasResult;
    public bool Escaped { get; private set; }
    public bool Saved { get; private set; }
    public void SetResult(bool escaped, bool saved)
    {
        hasResult = true;
        Escaped = escaped;
        Saved = saved;
    }

    public override void OnExit()
    {
        if (hasResult) Time.timeScale = Mathf.Max(.1f, GameAPP.gameSpeed);
    }

    public override void PopMenu()
    {
        if (poped) return;
        base.PopMenu();
        if (!hasResult) return;
        UIMgr.EnterMainMenu();
        FindObjectOfType<MainMenu>()?.EnterTreasureMenu();
    }

    public TreasureSettleMenu()
    {
    }
    public void LastPage() => MovePage(-1);
    public void NextPage() => MovePage(1);

    private int page;
    private readonly List<GameObject> rows = new List<GameObject>();
    private const int PageSize = 14;

    private void MovePage(int delta)
    {
        page = Mathf.Clamp(page + delta, 0, Mathf.Max(0, (rows.Count - 1) / PageSize));
        for (int i = 0; i < rows.Count; i++)
            rows[i].SetActive(i / PageSize == page);
    }

    private void InitCards()
    {
        if (samplePage == null || library == null) return;
        samplePage.SetActive(true);
        var list = TreasureManager.Instance != null ? TreasureManager.Instance.cardData : null;
        if (list == null) return;
        foreach (var cd in list)
        {
            if (cd == null) continue;
            var card = TreasureCard.Spawn(samplePage.transform);
            if (card == null) break;
            cd.Load(card);
            rows.Add(card.gameObject);
        }
        MovePage(0);
    }
    private void Start()
    {
        InitCards();
        var status = transform.Find("Background/Name")?.GetComponent<TMP_Text>();
        if (status != null) status.text = Escaped ? (Saved ? "撤离成功" : "撤离成功 / 存档失败") : "撤离失败";
        var money = transform.GetComponentsInChildren<TMP_Text>(true)
            .FirstOrDefault(label => label.gameObject.name == "Money");
        if (money != null) money.text = TreasureData.treasureMoney.ToString();
    }
}
