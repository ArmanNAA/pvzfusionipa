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

public class TravelInvestMenu : BaseMenu
{
    public List<TravelBuffOptionButton> options = new List<TravelBuffOptionButton>();
    public List<GameObject> refreshButton = new List<GameObject>();
    private IReadOnlyList<MultipleChoiceMenu3.Option> rogueChoices;

    internal void BindRogueChoices(IReadOnlyList<MultipleChoiceMenu3.Option> choices)
    {
        rogueChoices = choices;
        for (int i = 0; i < options.Count; i++)
        {
            var slot = options[i];
            bool visible = i < choices.Count;
            if (slot != null)
            {
                slot.gameObject.SetActive(visible);
                slot.Interactable = visible && choices[i].enabled && !choices[i].sold && choices[i].click != null;
                if (visible && slot.introduce != null)
                {
                    slot.introduce.enableAutoSizing = true;
                    slot.introduce.fontSizeMin = 18f;
                    slot.introduce.text = choices[i].title + "\n" + choices[i].text;
                }
            }
            if (i < refreshButton.Count && refreshButton[i] != null)
                refreshButton[i].SetActive(visible && choices[i].secondaryEnabled && choices[i].secondaryClick != null);
        }
    }

    public TravelInvestMenu()
    {
    }
    protected override void Awake()
    {
        base.Awake();
    }
    public void Quit()
    {
        CursorChange.SetDefaultCursor();
        PopMenu();
    }
    public void RefreshBuff(TravelBuffOptionButton option)
    {
        if (option == null || !option.isActiveAndEnabled || !UIModalInput.CanReceive(this)) return;
        int idx = options?.IndexOf(option) ?? -1;
        if (idx < 0) return;
        if (rogueChoices != null)
        {
            if (idx >= rogueChoices.Count || !rogueChoices[idx].secondaryEnabled) return;
            var refresh = rogueChoices[idx].secondaryClick;
            if (refresh == null) return;
            Quit();
            refresh();
            return;
        }
        if (TravelMgr.Instance == null || !option.set || refreshButton == null
            || idx >= refreshButton.Count || refreshButton[idx] == null || !refreshButton[idx].activeInHierarchy) return;

        var data = TravelMgr.Instance.data;
        var owned = new HashSet<InvestBuff>();
        if (data?.investBuffs != null) foreach (var b in data.investBuffs) owned.Add(b);
        if (data?.investmentBuffs != null) foreach (var b in data.investmentBuffs) owned.Add(b);

        var candidates = Lawnf.GetEnumValues<InvestBuff>()
            .Where(b => !owned.Contains(b) && !options.Any(o => o != null && o.buff is InvestBuff ob && ob == b))
            .ToList();
        if (candidates.Count == 0) return;
        var picked = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        option.SetBuff(picked, true);
        refreshButton[idx].SetActive(false);
        CursorChange.SetDefaultCursor();
        GameAPP.PlaySound(14);
    }
    private void RefreshOptions()
    {
        if (options == null || options.Count == 0) return;
        var mgr = TravelMgr.Instance;
        var owned = new HashSet<InvestBuff>();
        if (mgr?.data?.investBuffs != null) foreach (var b in mgr.data.investBuffs) owned.Add(b);
        if (mgr?.data?.investmentBuffs != null) foreach (var b in mgr.data.investmentBuffs) owned.Add(b);

        var candidates = Lawnf.GetEnumValues<InvestBuff>().Where(b => !owned.Contains(b)).ToList();
        if (candidates.Count == 0) candidates = Lawnf.GetEnumValues<InvestBuff>().ToList();

        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            var tmp = candidates[i];
            candidates[i] = candidates[j];
            candidates[j] = tmp;
        }

        for (int i = 0; i < options.Count; i++)
        {
            var slot = options[i];
            if (slot == null) continue;
            bool available = i < candidates.Count;
            slot.Interactable = available;
            if (available)
                slot.SetBuff(candidates[i], false);
            else
                slot.Clear();
            if (refreshButton != null && i < refreshButton.Count && refreshButton[i] != null)
                refreshButton[i].SetActive(available && candidates.Count > options.Count);
        }
    }
    public void SelectBuff(TravelBuffOptionButton option)
    {
        if (option == null || !option.isActiveAndEnabled || !option.Interactable || !UIModalInput.CanReceive(this)) return;
        int index = options?.IndexOf(option) ?? -1;
        if (index < 0) return;
        if (rogueChoices != null)
        {
            if (index >= rogueChoices.Count || !rogueChoices[index].enabled || rogueChoices[index].sold) return;
            var selected = rogueChoices[index].click;
            if (selected == null) return;
            Quit();
            selected();
            return;
        }
        if (!option.set || !(option.buff is InvestBuff ib) || TravelMgr.Instance == null) return;
        string desc = TravelMgr.Instance.GetText(ib);
        TravelMgr.Instance.GetInvestBuff(ib);
        if (!string.IsNullOrEmpty(desc))
            InGameText.Instance?.ShowText($"获得投资词条：{desc}", 3f, -400f);
        GameAPP.PlaySound(5);
        Quit();
    }
    private void Start()
    {
        if (rogueChoices == null) RefreshOptions();
    }
}
