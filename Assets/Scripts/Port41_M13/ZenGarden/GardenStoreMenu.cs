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

namespace ZenGarden
{
    public class GardenStoreMenu : BaseMenu
    {
        private const int pageSize = 9;
        [Header("预制体")]
        public GardenShopSlot goodsPrefab;
        public GameObject samplePage;
        public TextMeshProUGUI coinCount;

        public GardenStoreMenu()
        {
        }
private ShopDatas GetDatas()
        {
            var ta = Resources.Load<TextAsset>("garden/Goods");
            if (ta != null && !string.IsNullOrWhiteSpace(ta.text))
            {
                try
                {
                    var parsed = JsonUtility.FromJson<ShopDatas>(ta.text);
                    if (parsed != null && parsed.datas != null && parsed.datas.Count > 0) return parsed;
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[GardenStoreMenu] Parse Goods failed: {e.Message}");
                }
            }
            return new ShopDatas
            {
                datas = new List<ShopItemData>
                {
                    new ShopItemData { itemType = Item.Fertilizer_lv2, cost = 1, countPerBuy = 10, description = "高级肥料" },
                    new ShopItemData { itemType = Item.BugSpray_lv2, cost = 1, countPerBuy = 20, description = "高级除草剂" },
                    new ShopItemData { itemType = Item.Phonograph_lv2, cost = 1, countPerBuy = 20, description = "高级唱片机" },
                    new ShopItemData { itemType = Item.SuperFertilizer, cost = 5, countPerBuy = 1, description = "超级肥料" },
                }
            };
        }
private void InitGoodsList()
        {
            var datas = GetDatas();
            if (samplePage != null) samplePage.SetActive(false);
            if (goodsPrefab == null || samplePage == null || datas?.datas == null) return;
            Transform container = samplePage.transform.parent;
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                var child = container.GetChild(i);
                if (child != null && child.gameObject != samplePage)
                    Destroy(child.gameObject);
            }
            // The container is a Page pager that shows one child at a time; each child must be a copy of
            // samplePage (which has the grid layout) holding up to pageSize goods. Putting the goods straight
            // into the container left them ungridded with only one visible.
            Transform page = null, firstPage = null;
            int onPage = pageSize;
            for (int i = 0; i < datas.datas.Count; i++)
            {
                var item = datas.datas[i];
                if (item == null) continue;
                if (onPage >= pageSize)
                {
                    var pageGo = Instantiate(samplePage, container, false);
                    pageGo.name = $"Page{container.childCount - 1}";
                    pageGo.SetActive(true);
                    page = pageGo.transform;
                    if (firstPage == null) firstPage = page;
                    onPage = 0;
                }
                var slot = Instantiate(goodsPrefab, page);
                onPage++;
                slot.gameObject.name = item.itemType.ToString();
                slot.shopItem = item;
                slot.theEvent ??= new UnityEngine.Events.UnityEvent();
                var captured = slot;
                slot.theEvent.AddListener(() => PurchaseGoods(captured));
                slot.gameObject.SetActive(true);
            }
            // Show only the first page we just built (old children are destroyed at end of frame).
            if (firstPage != null)
            {
                for (int i = 0; i < container.childCount; i++)
                {
                    var child = container.GetChild(i);
                    if (child.gameObject != samplePage) child.gameObject.SetActive(child == firstPage);
                }
            }
        }
        public void PurchaseGoods(GardenShopSlot slot)
        {
            if (slot == null || !slot.isActiveAndEnabled || !slot.transform.IsChildOf(transform)
                || !UIModalInput.CanReceive(this)) return;
            var item = slot.shopItem;
            var data = GardenUI.Data;
            if (data == null || item == null || item.cost < 0 || item.countPerBuy <= 0) return;
            if (data.coinCount < item.cost)
            {
                InGameText.Instance?.ShowText("金币不足", 2f, -400f);
                GameAPP.PlaySound(SoundType.Buzzer);
                return;
            }
            int previousCoins = data.coinCount;
            var previousInventory = data.inventory;
            var previousItems = previousInventory?.items;
            var existing = previousItems?.Find(entry => entry != null && entry.itemType == item.itemType);
            int previousCount = existing?.countPerBuy ?? 0;

            data.coinCount -= item.cost;
            data.inventory ??= new Inventory();
            data.inventory.AddItem(item);
            if (!data.TrySave("buy"))
            {
                data.coinCount = previousCoins;
                if (previousInventory != null)
                {
                    if (existing != null) existing.countPerBuy = previousCount;
                    else previousItems?.RemoveAt(previousItems.Count - 1);
                    previousInventory.items = previousItems;
                }
                data.inventory = previousInventory;
                InGameText.Instance?.ShowText("购买未保存，请重试", 2f, -400f);
                GameAPP.PlaySound(SoundType.Buzzer);
                return;
            }
            int owned = data.inventory.items.Where(entry => entry != null && entry.itemType == item.itemType)
                .Sum(entry => entry.countPerBuy);
            slot.CurrentHas = owned;
            InGameText.Instance?.ShowText($"购买成功：{item.description} x{item.countPerBuy}", 2.5f, -400f);
            GameAPP.PlaySound(26);
        }
        private void Start()
        {
            InitGoodsList();
        }
private void Update()
        {
            if (coinCount != null && GardenUI.Data != null)
                coinCount.text = GardenUI.Data.coinCount.ToString();
        }
    }
}
