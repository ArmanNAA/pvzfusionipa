using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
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

namespace GameLevel.RogueShooting
{
    public static class ShootingAlmanacCatalog
    {
        public const string ResourcePath = "UI/Data/ShootingAlmanacIndex";
        private static readonly Regex PlantTokenRegex = new Regex(@"\[\[plant:(\w+)\]\]", RegexOptions.Compiled);
        private static Dictionary<string, Type> typeCache;

        private static Type ResolveType(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return null;
            if (typeCache == null)
            {
                typeCache = new Dictionary<string, Type>(StringComparer.Ordinal);
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type[] types;
                    try { types = asm.GetTypes(); }
                    catch (ReflectionTypeLoadException ex) { types = ex.Types; }
                    if (types == null) continue;
                    foreach (var t in types)
                    {
                        if (t != null && !string.IsNullOrEmpty(t.FullName) && !typeCache.ContainsKey(t.FullName))
                            typeCache[t.FullName] = t;
                    }
                }
            }
            if (typeCache.TryGetValue(fullName, out var found)) return found;
            return Type.GetType(fullName);
        }

        public static ShootingAlmanacDirectory Build()
        {
            var textAsset = Resources.Load<TextAsset>(ResourcePath)
                ?? Resources.Load<TextAsset>("ui/data/ShootingAlmanacIndex")
                ?? Resources.Load<TextAsset>(ResourcePath.ToLowerInvariant());
            if (textAsset == null)
                throw new InvalidOperationException("Missing Resource: " + ResourcePath);

            var index = JsonUtility.FromJson<ShootingAlmanacIndexFile>(textAsset.text);
            if (index == null || index.schemaVersion != 4 || index.roots == null || index.plants == null || index.portraits == null || index.entries == null)
                throw new InvalidOperationException("Invalid ShootingAlmanacIndex data.");

            var roots = index.roots.Select(ParsePlant).ToList();
            var portraitPaths = new Dictionary<PlantType, string>();
            foreach (var p in index.portraits)
            {
                if (p == null || string.IsNullOrEmpty(p.plant)) continue;
                var pt = ParsePlant(p.plant);
                if (!portraitPaths.ContainsKey(pt))
                    portraitPaths[pt] = p.resourcePath ?? string.Empty;
            }

            var configsByType = new Dictionary<PlantType, BaseConfig>();
            var asmTypes = typeof(ShootingAlmanacCatalog).Assembly;
            Type[] localTypes;
            try { localTypes = asmTypes.GetTypes(); }
            catch (ReflectionTypeLoadException ex) { localTypes = ex.Types; }
            if (localTypes != null)
            {
                foreach (var t in localTypes)
                {
                    if (t != null && !t.IsAbstract && !t.IsInterface && typeof(BaseConfig).IsAssignableFrom(t))
                    {
                        try
                        {
                            if (Activator.CreateInstance(t) is BaseConfig cfg && cfg.PlantType != PlantType.Nothing)
                                configsByType[cfg.PlantType] = cfg;
                        }
                        catch { }
                    }
                }
            }

            var plants = new Dictionary<PlantType, ShootingAlmanacPlant>();
            var upgrades = new Dictionary<PlantType, List<PlantType>>();

            foreach (var item in index.plants)
            {
                if (item == null || string.IsNullOrEmpty(item.plant)) continue;
                var pt = ParsePlant(item.plant);
                Type configType = ResolveType(item.configType);
                configsByType.TryGetValue(pt, out var cfg);

                if (cfg == null && configType != null && !configType.IsAbstract && typeof(BaseConfig).IsAssignableFrom(configType))
                {
                    try { cfg = Activator.CreateInstance(configType) as BaseConfig; }
                    catch { }
                }

                string role = cfg != null ? (cfg.Role ?? string.Empty) : string.Empty;
                var plantBuffs = new List<ShootingAlmanacBuff>();
                var seenIds = new HashSet<string>(StringComparer.Ordinal);
                bool hasUpgrade = false;

                if (item.buffs != null)
                {
                    foreach (var desc in item.buffs)
                    {
                        if (desc == null || string.IsNullOrEmpty(desc.type)) continue;
                        if (string.Equals(desc.type, typeof(UpgradeBuff).FullName, StringComparison.Ordinal) || desc.type == "GameLevel.RogueShooting.UpgradeBuff")
                        {
                            hasUpgrade = true;
                            var args = ReadArguments(desc, 2);
                            if (args.Length >= 2 && args[0] == pt)
                            {
                                if (!upgrades.TryGetValue(pt, out var upList))
                                {
                                    upList = new List<PlantType>();
                                    upgrades[pt] = upList;
                                }
                                if (!upList.Contains(args[1]))
                                    upList.Add(args[1]);
                            }
                            continue;
                        }

                        var buff = CreateBuff(pt, configType, desc);
                        if (buff != null && seenIds.Add(buff.Id))
                            plantBuffs.Add(buff);
                    }
                }

                string plantName = Lawnf.GetName((int)pt);
                if (string.IsNullOrEmpty(plantName)) plantName = pt.ToString();
                portraitPaths.TryGetValue(pt, out var portraitPath);
                plants[pt] = new ShootingAlmanacPlant(pt, plantName, role, !hasUpgrade, plantBuffs, portraitPath ?? string.Empty);
            }

            var routeDict = new Dictionary<PlantType, IReadOnlyList<List<PlantType>>>();
            foreach (var root in roots)
            {
                var rootRoutes = new List<List<PlantType>>();
                var path = new List<PlantType> { root };
                var ancestors = new HashSet<PlantType> { root };
                CollectRoutes(root, upgrades, path, ancestors, rootRoutes);
                routeDict[root] = rootRoutes;
            }

            var categoryDict = new Dictionary<ShootingAlmanacCategory, IReadOnlyList<ShootingAlmanacEntry>>();
            var seenEntryIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var grp in index.entries.GroupBy(e => e != null ? e.category : string.Empty))
            {
                if (!Enum.TryParse<ShootingAlmanacCategory>(grp.Key, out var category) || !Enum.IsDefined(typeof(ShootingAlmanacCategory), category))
                    continue;
                var list = new List<ShootingAlmanacEntry>();
                foreach (var ie in grp)
                {
                    if (ie == null || string.IsNullOrEmpty(ie.id) || !seenEntryIds.Add(ie.id))
                        continue;
                    if (!Enum.TryParse<Quality>(ie.quality, out var quality) || !Enum.IsDefined(typeof(Quality), quality))
                        quality = Quality.Default;
                    PlantType related = TryParsePlant(ie.relatedPlant, out var relatedPlant) ? relatedPlant : PlantType.Nothing;
                    list.Add(new ShootingAlmanacEntry(
                        ie.id,
                        category,
                        ResolveNames(ie.title),
                        ResolveNames(ie.description),
                        ResolveNames(ie.condition),
                        quality,
                        related,
                        ie.showPlantBuffs,
                        ie.group ?? string.Empty,
                        ie.tier));
                }
                categoryDict[category] = list;
            }

            return new ShootingAlmanacDirectory(roots, plants, routeDict, portraitPaths, categoryDict);
        }

        private static void CollectRoutes(PlantType plant, Dictionary<PlantType, List<PlantType>> upgrades, List<PlantType> path, HashSet<PlantType> ancestors, List<List<PlantType>> routes)
        {
            if (!upgrades.TryGetValue(plant, out var children) || children == null || children.Count == 0)
            {
                routes.Add(new List<PlantType>(path));
                return;
            }

            foreach (var next in children)
            {
                if (!ancestors.Add(next))
                    continue;
                path.Add(next);
                CollectRoutes(next, upgrades, path, ancestors, routes);
                path.RemoveAt(path.Count - 1);
                ancestors.Remove(next);
            }
        }

        private static ShootingAlmanacBuff CreateBuff(PlantType owner, Type configType, ShootingAlmanacIndexedBuff descriptor)
        {
            string typeName = descriptor.type ?? string.Empty;
            var conditions = new List<string>();
            string title = typeName.Split('+', '.').LastOrDefault() ?? typeName;
            string description = ResolveNames(descriptor.descriptionOverride ?? string.Empty);
            Quality quality = Quality.Default;
            int maxCount = descriptor.maxCount > 0 ? descriptor.maxCount : 1;
            bool passive = false;

            if (string.Equals(typeName, "GameLevel.RogueShooting.DamageBuff", StringComparison.Ordinal))
            {
                var args = ReadArguments(descriptor, 1);
                var target = args.Length > 0 ? args[0] : owner;
                float pct = 30f;
                var f = typeof(DamageBuff).GetField("BaseDamage", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (f != null && f.IsLiteral && f.GetRawConstantValue() is float fv) pct = fv * 100f;
                title = "强化：力量";
                if (string.IsNullOrEmpty(description))
                    description = string.Format("{0}获得{1:F0}%独立伤害增幅（普通品质基准，实际增幅随品质变化）。", Lawnf.GetName((int)target), pct);
                maxCount = descriptor.maxCount > 0 ? descriptor.maxCount : 10;
            }
            else if (string.Equals(typeName, "GameLevel.RogueShooting.SpeedBuff", StringComparison.Ordinal))
            {
                var args = ReadArguments(descriptor, 1);
                var target = args.Length > 0 ? args[0] : owner;
                float pct = 20f;
                var f = typeof(SpeedBuff).GetField("BaseSpeed", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (f != null && f.IsLiteral && f.GetRawConstantValue() is float fv) pct = fv * 100f;
                title = "强化：速度";
                if (string.IsNullOrEmpty(description))
                    description = string.Format("{0}获得{1:F0}%速度增幅（普通品质基准，实际增幅随品质变化）。", Lawnf.GetName((int)target), pct);
                maxCount = descriptor.maxCount > 0 ? descriptor.maxCount : 50;
                if (target == (PlantType)965)
                    conditions.Add("已拥有窝瓜南瓜后可出现，速度增幅作用于窝瓜南瓜。");
            }
            else
            {
                Type buffType = ResolveType(typeName);
                if (buffType == null && configType != null)
                {
                    int plusIdx = typeName.LastIndexOf('+');
                    if (plusIdx >= 0)
                        buffType = configType.GetNestedType(typeName.Substring(plusIdx + 1), BindingFlags.Public | BindingFlags.NonPublic);
                }

                BaseBuff instance = null;
                if (buffType != null && !buffType.IsAbstract)
                {
                    try
                    {
                        if (typeof(StarUpBuff).IsAssignableFrom(buffType))
                        {
                            var args = ReadArguments(descriptor, 1);
                            instance = new StarUpBuff(args.Length > 0 ? args[0] : owner);
                        }
                        else if (buffType.GetConstructor(Type.EmptyTypes) != null)
                        {
                            instance = Activator.CreateInstance(buffType, true) as BaseBuff;
                        }
                        else
                        {
                            var ctors = buffType.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                            var p1 = ctors.FirstOrDefault(c => c.GetParameters().Length == 1 && c.GetParameters()[0].ParameterType == typeof(PlantType));
                            if (p1 != null)
                            {
                                var args = ReadArguments(descriptor, 1);
                                instance = p1.Invoke(new object[] { args.Length > 0 ? args[0] : owner }) as BaseBuff;
                            }
                        }
                    }
                    catch { }
                }

                if (instance != null)
                {
                    title = string.IsNullOrEmpty(instance.Title) ? title : instance.Title;
                    if (string.IsNullOrEmpty(description))
                        description = ResolveNames(instance.Description ?? string.Empty);
                    quality = instance.Rarity;
                    maxCount = descriptor.maxCount > 0 ? descriptor.maxCount : instance.MaxCount;
                    passive = instance.Passive;

                    if (instance is CurseBuff)
                        conditions.Add("仅炼狱模式可出现。");
                    if (owner == (PlantType)913 && string.Equals(buffType.Name, "SuperBuff", StringComparison.Ordinal))
                        conditions.Add("首轮地图为沙滩时，需进入后续轮回才可出现。");
                    if ((owner == (PlantType)306 || owner == (PlantType)914) && string.Equals(title, "质变：蒜毒骤发", StringComparison.Ordinal))
                        conditions.Add("尚未获得旅行词条“蒜毒骤发”时可出现。");
                    if (owner == (PlantType)965 && string.Equals(buffType.Name, "SuperBuff", StringComparison.Ordinal))
                        conditions.Add("尚未拥有窝瓜南瓜时可出现。");
                    if (title.Contains("质变"))
                        conditions.Add("同一植物只能选择一个质变词条。");
                }
            }

            string argJoin = descriptor.arguments != null && descriptor.arguments.Length > 0
                ? string.Join(",", descriptor.arguments)
                : string.Empty;
            string buffId = string.Format("{0}:{1}:{2}", (int)owner, typeName, argJoin);
            return new ShootingAlmanacBuff(
                buffId,
                owner,
                title ?? string.Empty,
                description ?? string.Empty,
                quality,
                maxCount,
                string.Join("\n", conditions),
                passive);
        }

                                        private static PlantType ParsePlant(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidOperationException("PlantType name is empty");
            if (TryParsePlant(name, out var plant))
            {
                if (Enum.IsDefined(typeof(PlantType), plant))
                    return plant;
            }
            throw new InvalidOperationException("Unknown PlantType: " + name);
        }

        private static bool TryParsePlant(string name, out PlantType plant)
        {
            return Enum.TryParse(name, out plant) && Enum.IsDefined(typeof(PlantType), plant);
        }

        private static PlantType[] ReadArguments(ShootingAlmanacIndexedBuff descriptor, int count)
        {
            if (descriptor == null || descriptor.arguments == null || descriptor.arguments.Length != count)
                return Array.Empty<PlantType>();
            var arguments = new PlantType[count];
            // Some authored buffs target a synergy token. Their display description is
            // still valid, while the token does not represent a plant or upgrade route.
            for (int i = 0; i < count; i++)
                if (!TryParsePlant(descriptor.arguments[i], out arguments[i])) return Array.Empty<PlantType>();
            return arguments;
        }

        private static string ResolveNames(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return PlantTokenRegex.Replace(text, m =>
            {
                if (Enum.TryParse<PlantType>(m.Groups[1].Value, out var pt))
                {
                    var name = Lawnf.GetName((int)pt);
                    if (!string.IsNullOrEmpty(name)) return name;
                }
                return m.Groups[1].Value;
            });
        }
    }
}
