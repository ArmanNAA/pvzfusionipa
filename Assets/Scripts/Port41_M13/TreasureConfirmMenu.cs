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

public class TreasureConfirmMenu : BaseMenu
{
    public TreasureCard card;
    public List<TextMeshProUGUI> description = new List<TextMeshProUGUI>();
    public GameObject CollectionButton;
    public ConfirmType confirmType;
    public Action customAction;
    public string customText;
    private int cost;

    public TreasureConfirmMenu()
    {
    }
    private bool Buy()
    {
        if (card == null || !TreasureData.TryBuyCard(card.PlantType, card.Durability, card.MaxDurability, cost))
        {
            SetText(!TreasureData.WareHouseUnfull ? "仓库已满，请先升级仓库！" :
                TreasureData.treasureMoney < cost ? "秘境币不足！" : "购买未保存，请重试。");
            GameAPP.PlaySound(26);
            return false;
        }
        return true;
    }
    public void CollectPlant()
    {
        if (card == null) return;
        TreasureData.collectedPlants ??= new HashSet<PlantType>();
        if (!TreasureData.collectedPlants.Add(card.PlantType))
            TreasureData.collectedPlants.Remove(card.PlantType);
        SaveInfo.Instance?.SavePlayerData();
        TreasureData.SaveLocalProgress();
        SetText($"收藏状态已更新：{Lawnf.GetName(card.PlantType)}");
    }
    public void Confirm()
    {
        if (!UIModalInput.CanReceive(this)) return;
        switch (confirmType)
        {
            case ConfirmType.Buy:
                if (!Buy()) return;
                break;
            case ConfirmType.Sell:
                card?.Sell();
                break;
            case ConfirmType.Reset:
                if (!TreasureData.ResetLevel())
                {
                    SetText("秘境进度未能重置，请重试。");
                    GameAPP.PlaySound(26);
                    return;
                }
                SaveInfo.Instance?.SavePlayerData();
                break;
            case ConfirmType.Custom:
                customAction?.Invoke();
                break;
        }
        GameAPP.PlaySound(9);
        PopMenu();
    }
    private void SetText(string text)
    {
        if (description == null) return;
        foreach (var d in description)
        {
            if (d != null) d.text = text ?? string.Empty;
        }
    }
    private void Start()
    {
        cost = card == null ? 0 : confirmType == ConfirmType.Sell ? card.RealCost : card.cost;
        if (!string.IsNullOrEmpty(customText))
            SetText(customText);
        else if (card != null)
            SetText($"{Lawnf.GetName(card.PlantType)}\n耐久：{card.Durability}/{card.MaxDurability}\n价格：{cost}");
        if (CollectionButton != null)
            CollectionButton.SetActive(card != null);
    }
}
