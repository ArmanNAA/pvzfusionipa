using System.IO;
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
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using UI;

namespace ZenGarden
{
    public class GardenData
    {
        public const int MaxPageCount = 64;
        public const int PageColumn = 8;
        public const int PageRow = 4;

        public GardenData()
        {
        }
        public static GardenUnifiedData GetData()
        {
            var profiles = EvolutionSaveProfiles.Current;
            var saves = profiles.ModeSaves;
            var data = saves.LoadZenGarden(out var source);
            if (source != JsonSaveSource.Missing) return data;

            var legacy = profiles.LegacySaves();
            var unified = legacy.Load<GardenUnifiedData>("GardenUnifiedData.json", out var legacySource);
            if (legacySource == JsonSaveSource.Primary || legacySource == JsonSaveSource.Backup)
                data = unified;
            else if (!TryReadLegacyPages(legacy, data))
                return data;

            data.Normalize(saves);
            saves.SaveZenGarden(data);
            return data;
        }

        public static string GetPath(int page)
        {
            return EvolutionSaveProfiles.Current.LegacySaves().FilePath(LegacyPageFile(page));
        }

        public static string GetUnifiedPath()
        {
            return EvolutionModeSaves.Current.ZenGardenPath;
        }

        public static void MigrateToUnifiedData()
        {
            GetData();
        }

        private static bool TryReadLegacyPages(AtomicJsonSaveStore legacy, GardenUnifiedData data)
        {
            var first = legacy.Load<GardenAllData>(LegacyPageFile(0), out var source);
            if (source == JsonSaveSource.Missing) return false;
            bool anyPage = AddLegacyPage(first, source, data);
            for (int page = 1; page < MaxPageCount; page++)
            {
                var legacyPage = legacy.Load<GardenAllData>(LegacyPageFile(page), out source);
                anyPage |= AddLegacyPage(legacyPage, source, data);
            }
            if (anyPage) data.totalPages = MaxPageCount;
            return anyPage;
        }

        private static bool AddLegacyPage(GardenAllData page, JsonSaveSource source, GardenUnifiedData data)
        {
            if (source != JsonSaveSource.Primary && source != JsonSaveSource.Backup) return false;
            if (page.plantData != null)
                data.allPlants.AddRange(page.plantData.Where(plant => plant != null));
            return true;
        }

        private static string LegacyPageFile(int page)
        {
            return page <= 0 ? "GardenData.json" : $"GardenData{page}.json";
        }
    }
}
