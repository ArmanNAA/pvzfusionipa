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

public class TravelRefresh : UIButton
{
    private int refreshTimes;
    public TextMeshProUGUI text;
    public TextMeshProUGUI text_shadow;

    public TravelRefresh()
    {
    }
    private void Awake()
    {
        if (TravelMgr.Instance != null)
            refreshTimes = Math.Max(0, 1 + (TravelMgr.Instance.data != null ? TravelMgr.Instance.data.extraRefreshCount : 0));
        else
            refreshTimes = 1;
        UpdateText();
    }
    public void ModifyRefrashTimes(int value)
    {
        refreshTimes = Mathf.Max(0, refreshTimes + value);
        UpdateText();
    }
    public override void OnClicked()
    {
        if (refreshTimes <= 0)
        {
            if (isActiveAndEnabled && Interactable && UIModalInput.CanReceive(this))
                InGameText.EnsureToastHost()?.ShowText("刷新次数已用完", 2.5f, -400f);
            return;
        }
        if (!TryActivate()) return;
        GameAPP.PlaySound(1);
        ModifyRefrashTimes(-1);
    }

    public void SetRefrashTimes(int value)
    {
        refreshTimes = Mathf.Max(0, value);
        UpdateText();
    }
    private void UpdateText()
    {
        string s = $"刷新({refreshTimes})";
        if (text != null) text.text = s;
        if (text_shadow != null) text_shadow.text = s;
    }
}
