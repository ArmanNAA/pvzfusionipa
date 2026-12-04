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

public class TravelAdvantureMenu : BaseMenu
{
    public CustomButton_enterGame sampleLevel;
    public GameObject samplePage;
    public Page weakPage;
    public Page strongPage;
    public UIButton lastPage;
    public UIButton nextPage;

    public TravelAdvantureMenu()
    {
    }
    protected override void Awake()
    {
        base.Awake();
        InitWeakUltis();
        InitStrongUltis();
        BindNavigation(lastPage, PreviousPage);
        BindNavigation(nextPage, NextPage);
        LookWeak();
    }
    private Transform GetOrCreatePage(Page host, ref int itemCount, ref Transform currentPage)
    {
        const int perPage = 28;
        if (host == null) return null;
        if (currentPage == null || itemCount >= perPage)
        {
            if (samplePage != null)
            {
                var pageGo = Instantiate(samplePage, host.transform, false);
                pageGo.SetActive(host.transform.childCount == 1);
                currentPage = pageGo.transform;
            }
            else if (host.transform.childCount > 0)
            {
                currentPage = host.transform.GetChild(0);
            }
            else
            {
                currentPage = host.transform;
            }
            itemCount = 0;
        }
        itemCount++;
        return currentPage;
    }

    private void InitStrongUltis()
    {
        if (strongPage == null || sampleLevel == null) return;
        sampleLevel.gameObject.SetActive(false);
        if (samplePage != null) samplePage.SetActive(false);
        var completed = GameAPP.config?.travelLevelCompleted_runTime;
        int itemCount = 0;
        Transform currentPage = null;
        foreach (TravelAdvanture val in Lawnf.GetEnumValues<TravelAdvanture>())
        {
            if ((int)val < 1000) continue;
            Transform parent = GetOrCreatePage(strongPage, ref itemCount, ref currentPage);
            var btn = Instantiate(sampleLevel, parent, false);
            btn.gameObject.SetActive(true);
            btn.name = val.ToString();
            string levelName = val.ToString();
            PlantType pt = PlantType.Nothing;
            if (Enum.TryParse<PlantType>(val.ToString(), true, out var parsedPt))
            {
                pt = parsedPt;
                levelName = Lawnf.GetName(pt);
            }
            btn.Init(levelName, pt);
            if (btn.trophy != null) btn.trophy.SetActive(completed != null && completed.Contains(val));
            int lvlNum = (int)val;
            btn.theEvent ??= new UnityEvent();
            btn.theEvent.RemoveAllListeners();
            btn.theEvent.AddListener(() => UIMgr.EnterGame((int)LevelType.TravelAdvanture, lvlNum, gameObject));
        }
        strongPage.Show(0);
    }
    private void InitWeakUltis()
    {
        if (weakPage == null || sampleLevel == null) return;
        sampleLevel.gameObject.SetActive(false);
        if (samplePage != null) samplePage.SetActive(false);
        var completed = GameAPP.config?.travelLevelCompleted_runTime;
        int itemCount = 0;
        Transform currentPage = null;
        foreach (TravelAdvanture val in Lawnf.GetEnumValues<TravelAdvanture>())
        {
            if ((int)val >= 1000 || (int)val <= 0) continue;
            Transform parent = GetOrCreatePage(weakPage, ref itemCount, ref currentPage);
            var btn = Instantiate(sampleLevel, parent, false);
            btn.gameObject.SetActive(true);
            btn.name = val.ToString();
            string levelName = val.ToString();
            PlantType pt = PlantType.Nothing;
            if (Enum.TryParse<PlantType>(val.ToString(), true, out var parsedPt))
            {
                pt = parsedPt;
                levelName = Lawnf.GetName(pt);
            }
            btn.Init(levelName, pt);
            if (btn.trophy != null) btn.trophy.SetActive(completed != null && completed.Contains(val));
            int lvlNum = (int)val;
            btn.theEvent ??= new UnityEvent();
            btn.theEvent.RemoveAllListeners();
            btn.theEvent.AddListener(() => UIMgr.EnterGame((int)LevelType.TravelAdvanture, lvlNum, gameObject));
        }
        weakPage.Show(0);
    }
    public void LookUlti() => ShowBank(strongPage);

    public void LookWeak() => ShowBank(weakPage);

    private Page activePage;

    private void ShowBank(Page page)
    {
        activePage = page;
        if (weakPage != null) weakPage.gameObject.SetActive(page == weakPage);
        if (strongPage != null) strongPage.gameObject.SetActive(page == strongPage);
        RefreshNavigation();
    }

    private static void BindNavigation(UIButton button, UnityAction action)
    {
        if (button == null) return;
        // The prefab arrows point to the weak page. Route each tap through the visible bank.
        button.clickEvent = new UnityEvent();
        button.clickEvent.AddListener(action);
    }

    private void PreviousPage()
    {
        if (activePage == null || activePage.Current == 0) return;
        activePage.LastPage();
        RefreshNavigation();
    }

    private void NextPage()
    {
        if (activePage == null || activePage.Current + 1 >= activePage.transform.childCount) return;
        activePage.NextPage();
        RefreshNavigation();
    }

    private void RefreshNavigation()
    {
        if (lastPage != null)
            lastPage.gameObject.SetActive(activePage != null && activePage.Current > 0);
        if (nextPage != null)
            nextPage.gameObject.SetActive(activePage != null && activePage.Current + 1 < activePage.transform.childCount);
    }
}
