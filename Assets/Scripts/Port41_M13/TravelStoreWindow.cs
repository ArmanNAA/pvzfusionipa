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

public class TravelStoreWindow : BaseWindow
{
    public enum BgType
    {
    Day = 0,
    Night = 1,
    Pool = 2,
    }

    public object buff;
    public int cost;
    public bool sold;
    public bool canBuy;
    public bool set;
    public List<TextMeshProUGUI> buttonText = new List<TextMeshProUGUI>();
    public Image background;

    public TravelStoreWindow()
    {
    }
    public void Clear()
    {
        buff = null;
        set = false;
        sold = false;
        canBuy = false;
        cost = 0;
        SetPreviewSprite(null);
        SetDescription(string.Empty);
        UpdateButtonText("无", Color.white);
    }
    private void SetBackground(BgType bgType)
    {
        if (background == null) return;
        background.enabled = true;
        switch (bgType)
        {
            case BgType.Night:
                background.color = new Color32(150, 165, 215, 255);
                break;
            case BgType.Pool:
                background.color = new Color32(155, 215, 225, 255);
                break;
            default:
                background.color = Color.white;
                break;
        }
    }
    public void SetType(object buff)
    {
        this.buff = buff;
        this.set = buff != null;
        this.sold = false;
        if (buff == null)
        {
            Clear();
            return;
        }
        string desc = TravelMgr.Instance != null ? TravelMgr.Instance.GetText(buff) : buff.ToString();
        SetDescription(desc);

        if (buff is UltiBuff)
        {
            SetBackground(BgType.Night);
            cost = Mathf.Max(cost, 1500);
        }
        else
        {
            SetBackground(BgType.Day);
            cost = Mathf.Max(cost, 1000);
        }

        PlantType pt = TravelMgr.GetPlantTypeByAdvBuff(buff);
        SetPreviewSprite(Round17MenuBindings.GetPlantPortrait((int)pt, 0, composite: true));
        int pts = Board.Instance != null ? Mathf.RoundToInt(Board.Instance.thePoints) : 0;
        canBuy = pts >= cost;
        UpdateButtonText($"{cost} 积分", canBuy ? Color.white : new Color32(255, 110, 110, 255));
    }
    public void UpdateButtonText(string text, Color color)
    {
        if (buttonText == null) return;
        for (int i = 0; i < buttonText.Count; i++)
        {
            var tmp = buttonText[i];
            if (tmp == null) continue;
            tmp.text = text ?? string.Empty;
            if (i == 0) tmp.color = color;
        }
    }
}
