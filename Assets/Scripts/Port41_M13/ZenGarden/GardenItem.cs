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
    public class GardenItem : GardenTool
    {
        internal override bool IsAvailable => FindStock(GardenUI.Data, itemType) != null;
        internal override bool CanUseOn(GardenPlant plant) => IsAvailable && plant != null && plant.data != null
            && (itemType == Item.SuperFertilizer
                ? !plant.preview && !plant.onWheelBarrow && (plant.data.growStage < 2 || plant.data.growthProgress < 100)
                : base.CanUseOn(plant));
        public Item itemType;
        public TextMeshProUGUI countTextMesh;
        public Image icon;
        private int restCount;
        public AnimTool toolPrefab;

        public GardenItem()
        {
        }
        public override void PickUp()
        {
            if (!IsAvailable) return;
            base.PickUp();
        }
        protected override void Update()
        {
            base.Update();
            UpdateCount();
        }

        private void UpdateCount()
        {
            var items = GardenUI.Data?.inventory?.items;
            int count = 0;
            if (items != null)
            {
                foreach (var entry in items)
                {
                    if (entry != null && entry.itemType == itemType)
                        count += Mathf.Max(0, entry.countPerBuy);
                }
            }
            restCount = count;
            if (countTextMesh != null) countTextMesh.text = $"x{restCount}";
            if (icon != null) icon.color = restCount > 0 ? Color.white : new Color(0.5f, 0.5f, 0.5f, 1f);
        }
        public override void Use(GardenPlant plant, Vector2 position = default)
        {
            if (!CanUseOn(plant)) return;
            var garden = GardenUI.Instance;
            var progress = GardenUI.Data;
            var targetData = plant.data;
            var usedItem = itemType;

            void Apply(GardenPlant target, GardenToolType careType)
            {
                if (this == null || target == null || target.data != targetData
                    || !ReferenceEquals(GardenUI.Instance, garden) || GardenUI.Data != progress)
                    return;
                var stock = FindStock(progress, usedItem);
                if (stock == null) return;

                void Consume()
                {
                    stock.countPerBuy--;
                    GameAPP.PlaySound(2);
                    UpdateCount();
                }

                if (usedItem == Item.SuperFertilizer) target.GrowUp(Consume);
                else AnimTool.ApplyCare(target, careType, Consume);
            }

            if (usedItem == Item.SuperFertilizer) Apply(plant, type);
            else UseCare(plant, position, Apply);
        }

        private static ShopItemData FindStock(GardenUnifiedData progress, Item item)
        {
            return progress?.inventory?.items?.Find(entry =>
                entry != null && entry.itemType == item && entry.countPerBuy > 0);
        }
    }
}
