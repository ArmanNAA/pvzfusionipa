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

public class ConfrimBtn : UIBtn, IPointerClickHandler
{
    public GardenPlant plant;
    public GardenTool gardenTool;
    public bool yes;
    public bool buy;

    public ConfrimBtn()
    {
    }
    public void OnPointerClick(PointerEventData data)
    {
        if (data != null && RetinaPointerInput.IsTap(data, this, data.pressPosition)) Confirm();
    }

    protected override void OnMouseUpAsButton()
    {
        var graphic = GetComponent<Graphic>();
        if (EventSystem.current == null || graphic == null || !graphic.raycastTarget || graphic.canvas == null)
            Confirm();
    }

    private void Confirm()
    {
        if (!isActiveAndEnabled || !UIModalInput.CanReceive(this)) return;
        base.OnMouseUpAsButton();
        if (yes && plant != null)
        {
            var data = GardenUI.Data;
            if (buy)
            {
                const int buyCost = 10000;
                int walletCoins = Math.Max(data != null ? data.coinCount : 0, EvolutionEconomy.GetMoney());
                if (walletCoins < buyCost)
                {
                    InGameText.Instance?.ShowText($"余额不足，购买需要：{buyCost}", 3f, true);
                }
                else if (data == null || !data.TryAddPlantData(out GardenPlantData added,
                    plant.data != null ? (PlantType?)plant.data.thePlantType : null,
                    GardenUI.Instance != null ? (int?)GardenUI.Instance.currentPage : null))
                {
                    InGameText.Instance?.ShowText("购买失败，花园已满", 3f, true);
                }
                else
                {
                    if (data.coinCount >= buyCost) data.coinCount -= buyCost;
                    else EvolutionEconomy.TrySpendMoney(buyCost);

                    PlantType boughtType = plant.data != null ? plant.data.thePlantType : PlantType.Peashooter;
                    data.Save($"购买植物：{Lawnf.GetName((int)boughtType)}");
                    plant.Die();
                    InGameText.Instance?.ShowText(
                        $"购买成功，植物已放在第{added.page + 1}页的第{added.thePlantRow + 1}行{added.thePlantColumn + 1}列格子中",
                        3f, true);
                }
            }
            else
            {
                var ui = GardenUI.Instance;
                if (ui != null) ui.gardenPlants?.Remove(plant);
                Vector3 dropPos = plant.transform.position;
                GardenPlantData pData = plant.data;
                Destroy(plant.gameObject);
                if (data != null && pData != null)
                {
                    data.allPlants?.Remove(pData);
                    data.Save($"出售植物：{Lawnf.GetName((int)pData.thePlantType)}");
                    int stage = pData.growStage;
                    ItemType coinType = stage >= 2 ? ItemType.DiamondCoin : ItemType.GoldCoin;
                    int count = stage >= 2 ? 3 : (stage == 1 ? 6 : 1);
                    SpawnSellCoins(dropPos, coinType, count);
                }
            }
        }

        var menu = GetComponentInParent<BaseMenu>(true);
        if (menu != null) menu.PopMenu();
        else UIResourcesLoader.Pop();
    }

    private static void SpawnSellCoins(Vector3 basePos, ItemType coinType, int count)
    {
        var ui = GardenUI.Instance;
        var data = GardenUI.Data;
        int value = coinType == ItemType.DiamondCoin ? 1000 : (coinType == ItemType.GoldCoin ? 100 : 10);
        var prefab = Resources.Load<GameObject>("garden/GardenCoin");
        for (int i = 0; i < count; i++)
        {
            if (prefab != null)
            {
                var go = Instantiate(prefab, basePos + new Vector3((i - (count - 1) * 0.5f) * 0.25f, 0.35f, 0f),
                    Quaternion.identity, ui != null ? ui.transform : null);
                if (go != null)
                {
                    if (!go.TryGetComponent<MoneyInGarden>(out var money))
                        money = go.AddComponent<MoneyInGarden>();
                    money.theCoinType = coinType;
                    money.treasureCost = value;
                    if (!go.TryGetComponent<DroppedItem>(out var di))
                        di = go.AddComponent<DroppedItem>();
                    di.onClick = _ =>
                    {
                        if (data != null) data.coinCount += value;
                        EvolutionEconomy.AddMoney(value);
                        GameAPP.PlaySound(SoundType.Coin);
                        di.MoveAndDie(ui != null ? ui.coinTarget : null, 12f);
                    };
                    continue;
                }
            }
            if (data != null) data.coinCount += value;
            EvolutionEconomy.AddMoney(value);
        }
    }
}
