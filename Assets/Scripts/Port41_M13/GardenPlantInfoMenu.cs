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

public class GardenPlantInfoMenu : BaseMenu
{
    public PlantInfoWindow window;
    public GameObject upgradeButton;
    public GameObject sellButton;
    public GameObject plantButton;

    public GardenPlantInfoMenu()
    {
    }
    public void MovePlantToWareHouse()
    {
        if (window == null || window.plant == null) return;
        if (!TreasureData.WareHouseUnfull)
        {
            InGameText.Instance?.ShowText("仓库已满，请先升级或清理仓库", 3f, -400f);
            GameAPP.PlaySound(SoundType.Buzzer);
            return;
        }
        var gp = window.plant;
        if (gp.data != null)
        {
            gp.data.inGraden = false;
            gp.data.SaveFromGarden(gp);
            TreasureData.GetCard(gp.data);
        }
        if (gp.garden != null) gp.garden.plants.Remove((gp.theColumn, gp.theRow));
        Destroy(gp.gameObject);
        TreasureData.SaveLocalProgress();
        GameAPP.PlaySound(26);
        PopMenu();
    }
    public void Sell()
    {
        if (window == null) return;
        if (window.equipment != null && window.equipment.data != null)
        {
            var eq = window.equipment;
            var info = TreasureData.GetEquipmentCostAndName(eq.data.theEquipmentType);
            int refund = info.Item1 * (eq.data.level switch { 2 => 3, 3 => 6, _ => 1 });
            var inventory = TreasureData.equipmentData;
            int index = inventory?.IndexOf(eq.data) ?? -1;
            if (index < 0) return;
            TreasureData.treasureMoney += refund;
            inventory.RemoveAt(index);
            if (!TreasureData.SaveLocalProgress())
            {
                inventory.Insert(index, eq.data);
                TreasureData.treasureMoney -= refund;
                InGameText.Instance?.ShowText("出售未保存，请重试", 2f, -400f);
                GameAPP.PlaySound(SoundType.Buzzer);
                return;
            }
            eq.garden?.equipments.Remove((eq.data.theColumn, eq.data.theRow));
            Destroy(eq.gameObject);
            GameAPP.PlaySound(SoundType.Coin);
            PopMenu();
            return;
        }
        if (window.plant != null)
        {
            var gp = window.plant;
            int price = TreasureData.GetPlantCost(gp.thePlantType);
            TreasureData.treasureMoney += price;
            if (gp.data != null) TreasureData.treasureCards?.Remove(gp.data);
            gp.garden?.plants.Remove((gp.theColumn, gp.theRow));
            Destroy(gp.gameObject);
            TreasureData.SaveLocalProgress();
            GameAPP.PlaySound(SoundType.Coin);
            PopMenu();
        }
    }
    private void Update()
    {
        bool hasEquipment = window != null && window.equipment != null && window.equipment.data != null;
        bool hasPlant = window != null && window.plant != null;
        if (upgradeButton != null) upgradeButton.SetActive(hasEquipment);
        if (sellButton != null) sellButton.SetActive(hasEquipment || hasPlant);
        if (plantButton != null) plantButton.SetActive(hasPlant);
        if (Interactable && UIModalInput.CanReceive(this) && Input.GetKeyDown(KeyCode.Escape)) PopMenu();
    }

    public void Upgrade()
    {
        if (window == null || !UIModalInput.CanReceive(this)) return;
        var equipment = window.equipment;
        if (equipment == null || equipment.data == null) return;
        var data = equipment.data;
        if (data.level >= 3)
        {
            InGameText.Instance?.ShowText("已满级", 2f, -400f);
            GameAPP.PlaySound(SoundType.Buzzer);
            return;
        }

        var info = TreasureData.GetEquipmentCostAndName(data.theEquipmentType);
        int level = data.level;
        int cost = info.Item1 * (level + 1);
        if (cost <= 0 || UIResourcesLoader.Push(UIType.TreasureConfirmMenu, out TreasureConfirmMenu confirm) == null)
            return;

        confirm.confirmType = ConfirmType.Custom;
        confirm.customText = $"是否以{cost}的价格升级？";
        confirm.customAction = () =>
        {
            if (equipment == null || equipment.data != data || data.level != level) return;
            if (TreasureData.treasureMoney < cost)
            {
                InGameText.Instance?.ShowText("金币不足", 2f, -400f);
                GameAPP.PlaySound(SoundType.Buzzer);
                return;
            }
            TreasureData.treasureMoney -= cost;
            data.level++;
            if (!TreasureData.SaveLocalProgress())
            {
                data.level = level;
                TreasureData.treasureMoney += cost;
                InGameText.Instance?.ShowText("升级未保存，请重试", 2f, -400f);
                GameAPP.PlaySound(SoundType.Buzzer);
                return;
            }
            equipment.period = Mathf.Max(1.5f, equipment.period * 0.85f);
            window.InitText();
            GameAPP.PlaySound(97);
            InGameText.Instance?.ShowText("升级成功", 2.5f, -400f);
        };
    }
}
