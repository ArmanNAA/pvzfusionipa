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
    [Serializable]
    public class GardenUnifiedData
    {
        public int totalPages = 1;
        public int coinCount;
        public Inventory inventory = new Inventory();
        public List<GardenPlantData> allPlants = new List<GardenPlantData>();
        [NonSerialized] private EvolutionModeSaves localStore;

        public GardenUnifiedData()
        {
        }
        public GardenPlantData CreatePlantData(PlantType thePlantType, int theColumn, int theRow, int page)
        {
            if (allPlants == null) allPlants = new List<GardenPlantData>();
            int p = Mathf.Clamp(page, 0, Mathf.Max(0, GardenData.MaxPageCount - 1));
            totalPages = Mathf.Clamp(Mathf.Max(totalPages, p + 1), 1, GardenData.MaxPageCount);
            var data = new GardenPlantData(theColumn, theRow, thePlantType, p);
            allPlants.Add(data);
            return data;
        }
        public GardenPlant CreatePlantObject(PlantType thePlantType, int theColumn, int theRow, int page, GardenUI manager)
        {
            var data = CreatePlantData(thePlantType, theColumn, theRow, page);
            return data != null ? data.CreatePlant(manager) : null;
        }
        public List<GardenPlantData> GetPlants(int page)
        {
            return allPlants?.FindAll(plant => plant != null && plant.page == page) ?? new List<GardenPlantData>();
        }
        public void LoadPlants(GardenUI manager, int page)
        {
            if (allPlants == null) return;
            var list = GetPlants(page);
            for (int i = 0; i < list.Count; i++)
                list[i]?.CreatePlant(manager);
        }
        public void Save(string reason = null) => TrySave(reason);

        internal bool TrySave(string reason)
        {
            var store = localStore ?? EvolutionModeSaves.Current;
            if (store == null) return false;
            allPlants ??= new List<GardenPlantData>();
            inventory ??= new Inventory();
            bool saved = store.SaveZenGarden(this);
            if (saved && !string.IsNullOrEmpty(reason)) Debug.Log($"[ZenGarden] Saved ({reason})");
            return saved;
        }

        internal void Normalize(EvolutionModeSaves store)
        {
            localStore = store;
            allPlants ??= new List<GardenPlantData>();
            inventory ??= new Inventory();
            inventory.items ??= new List<ShopItemData>();
            totalPages = Mathf.Clamp(totalPages, 1, GardenData.MaxPageCount);
        }
        public bool TryAddPlantData(out GardenPlantData data, Nullable<PlantType> wishType = null, Nullable<int> wishPage = null)
        {
            int p = Mathf.Clamp(wishPage ?? 0, 0, Mathf.Max(0, GardenData.MaxPageCount - 1));
            var existing = GetPlants(p);
            for (int r = 0; r < GardenData.PageRow; r++)
            {
                for (int c = 0; c < GardenData.PageColumn; c++)
                {
                    if (!existing.Exists(e => e.thePlantColumn == c && e.thePlantRow == r))
                    {
                        data = CreatePlantData(wishType ?? (PlantType)0, c, r, p);
                        return true;
                    }
                }
            }
            data = default;
            return false;
        }
    }
}
