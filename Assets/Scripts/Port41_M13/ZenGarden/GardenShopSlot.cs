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
    public class GardenShopSlot : TheButton
    {
        public ShopItemData shopItem;
        public Image icon;
        public TextMeshProUGUI title;
        private string baseText;
        private int _currentHasCount;

        public int CurrentHas
        {
            get => _currentHasCount;
            set
            {
                _currentHasCount = Mathf.Max(0, value);
                if (title != null)
                {
                    string prefix = !string.IsNullOrEmpty(baseText) ? baseText : (shopItem != null ? shopItem.description : string.Empty);
                    title.text = $"{prefix}\n当前持有: {_currentHasCount}";
                }
            }
        }

        public GardenShopSlot()
        {
        }
private void Start()
        {
            if (shopItem == null) return;
            baseText = $"{shopItem.description} ({shopItem.cost} 币 x{shopItem.countPerBuy})";
            if (icon != null)
            {
                Sprite s = shopItem.itemType switch
                {
                    Item.Fertilizer_lv2 => Resources.Load<Sprite>("garden/gardensprites/goodsicon/Fertilizer_lv2"),
                    Item.BugSpray_lv2 => Resources.Load<Sprite>("garden/gardensprites/goodsicon/BugSpray_lv2"),
                    Item.Phonograph_lv2 => Resources.Load<Sprite>("garden/gardensprites/goodsicon/Phonograph_lv2"),
                    Item.SuperFertilizer => Resources.Load<Sprite>("garden/gardensprites/goodsicon/SuperFertilizer"),
                    _ => null
                };
                if (s != null) UIExtend.SetIcon(icon, s);
            }
            var data = GardenUI.Data;
            int owned = data?.inventory?.items?.Where(x => x != null && x.itemType == shopItem.itemType).Sum(x => x.countPerBuy) ?? 0;
            CurrentHas = owned;
        }
    }
}
