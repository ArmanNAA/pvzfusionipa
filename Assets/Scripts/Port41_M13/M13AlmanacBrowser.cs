using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GameLevel.RogueShooting;
using PlantEvolution;
using UnityEngine;

public sealed class M13AlmanacBrowser : MonoBehaviour
{
    [Serializable] public sealed class DetailsFile { public EvolutionZombieIndex.DetailInfo[] details; }
    [Serializable] public sealed class ZombiesFile { public EvolutionZombieIndex.ZombieInfo[] zombies; }

    private enum Category { Plant, Zombie, Detail, Gods, Evolution, Talent, Shooting }
    private RectTransform controls;
    private static readonly string[] TabLabels = { "Plants", "Zombies", "Mechanics", "Gods", "Evolution", "Talents", "Shooting" };

    private sealed class Row
    {
        public Category category;
        public string title;
        public string body;
        public Func<string> lazyBody;
        public string aliases;
        public Func<Sprite> portrait;
    }

    public static T Read<T>(string path) where T : class
    {
        var asset = Resources.Load<TextAsset>(path);
        return asset != null ? JsonUtility.FromJson<T>(asset.text) : null;
    }

    public static void Attach(Transform menu, Transform canvas)
    {
        if (menu == null || canvas == null || menu.GetComponent<M13AlmanacBrowser>() != null) return;
        var entry = menu.gameObject.AddComponent<M13AlmanacBrowser>();
        var root = EvolutionCardPanel.MakeRect("M13 catalog controls", canvas);
        entry.controls = root;
        root.anchorMin = root.offsetMin = root.offsetMax = Vector2.zero;
        root.anchorMax = Vector2.one;
        EvolutionCardPanel.CreateToggle(root, "图鉴检索", new Vector2(-24f, -24f), () => Open(root));
    }

    private void OnEnable()
    {
        if (controls != null) controls.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (controls != null) controls.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (controls == null) return;
        if (Application.isPlaying) Destroy(controls.gameObject);
        else DestroyImmediate(controls.gameObject);
    }

    public static EvolutionCardPanel Open(Transform owner)
    {
        var rows = BuildRows();
        var categories = new List<int>[TabLabels.Length];
        for (int i = 0; i < categories.Length; i++) categories[i] = new List<int>();
        for (int i = 0; i < rows.Count; i++) categories[(int)rows[i].category].Add(i);
        EvolutionCardPanel panel = null;
        panel = EvolutionCardPanel.Open(owner, "图鉴检索", TabLabels, filter => categories[filter],
            id => rows[id].title,
            id =>
            {
                var row = rows[id];
                panel.ShowDetail(row.title, row.lazyBody?.Invoke() ?? row.body, row.portrait?.Invoke());
            }, id => rows[id].portrait?.Invoke(), "没有匹配的图鉴条目", id => rows[id].aliases);
        return panel;
    }

    public static string PlantSearchAliases(int id)
    {
        string name = Port41ContentBootstrap.TryGetPlantEntry(id, out var data)
            ? data.enumName : Enum.GetName(typeof(MixData.PlantType), id);
        return $"{id.ToString(CultureInfo.InvariantCulture)} {name}";
    }

    public static string ZombieSearchAliases(int id)
    {
        if (id < 0) return string.Empty; // The mechanisms tab has no zombie ID.
        string name = Port41ContentBootstrap.TryGetZombieEntry(id, out var data)
            ? data.enumName : Enum.GetName(typeof(ZombieType), id);
        return $"{id.ToString(CultureInfo.InvariantCulture)} {name}";
    }

    private static Sprite PlantPortrait(int id)
    {
        var prefab = GameAPP.prePlantPrefab[id];
        return prefab != null && prefab.TryGetComponent<SpriteRenderer>(out var renderer) ? renderer.sprite : null;
    }

    private static List<Row> BuildRows()
    {
        var result = new List<Row>();
        foreach (int id in EvolutionCardIndex.GetRegisteredIds())
        {
            AlmanacMgr.TryGetLatestPlantInfo(id, out var info);
            result.Add(new Row
            {
                category = Category.Plant, title = AlmanacMgr.GetPlantName(id),
                aliases = PlantSearchAliases(id),
                lazyBody = () => info != null ? AlmanacMgr.GetDisplayDescription(info) : PlantSearchAliases(id),
                portrait = () => PlantPortrait(id)
            });
        }

        var zombies = Read<ZombiesFile>("ZombieStrings")?.zombies ?? Array.Empty<EvolutionZombieIndex.ZombieInfo>();
        var rootDescriptions = zombies.Where(x => x != null).GroupBy(x => x.theZombieType)
            .ToDictionary(group => group.Key, group => group.First());
        foreach (int id in EvolutionZombieIndex.GetRegisteredIds())
        {
            if (!EnglishLocalizationManager.TryGetZombie(id, out var info))
            {
                if (!rootDescriptions.TryGetValue(id, out info)) EvolutionZombieIndex.TryGetZombie(id, out info);
            }
            result.Add(new Row
            {
                category = Category.Zombie, title = info?.name ?? $"Zombie {id}",
                aliases = ZombieSearchAliases(id), body = Join(info?.info, info?.introduce),
                portrait = () => EvolutionZombieIndex.GetPortrait(id)
            });
        }

        var details = Read<DetailsFile>("DetailStrings")?.details ?? Array.Empty<EvolutionZombieIndex.DetailInfo>();
        foreach (var entry in details)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.title)) continue;
            string bodyText = EnglishLocalizationManager.TryGetDetailText(entry.title, out string enDetail) && !string.IsNullOrEmpty(enDetail)
                ? enDetail : entry.text;
            string displayTitle = EnglishLocalizationManager.Translate(entry.title);
            result.Add(new Row { category = Category.Detail, title = displayTitle, aliases = entry.type, body = bodyText });
            if (entry.title.IndexOf("诸神", StringComparison.Ordinal) >= 0)
                result.Add(new Row { category = Category.Gods, title = displayTitle, aliases = "gods " + entry.type, body = bodyText });
        }

        foreach (var entry in PlantEvolutionConfigLoader.LoadConfig().plants)
        {
            if (entry?.value?.routes == null) continue;
            string basePlant = entry.value.basePlant;
            string title = Enum.TryParse<MixData.PlantType>(basePlant, true, out var id)
                ? AlmanacMgr.GetPlantName((int)id) : basePlant;
            foreach (var route in entry.value.routes)
            {
                if (route?.stages == null) continue;
                result.Add(new Row
                {
                    category = Category.Evolution, title = $"{title} · {route.routeName}",
                    aliases = $"{entry.key} {basePlant} {string.Join(" ", route.stages.Select(stage => stage?.plantType))}",
                    body = string.Join("\n", route.stages.Where(stage => stage != null).Select(stage => stage.plantType))
                });
            }
        }

        var talents = Read<TalentDatas>("talent/TalentData")?.talentDatas;
        if (talents != null)
        {
            foreach (var entry in talents)
            {
                if (entry == null) continue;
                result.Add(new Row
                {
                    category = Category.Talent, title = entry.name, aliases = entry.id.ToString(CultureInfo.InvariantCulture),
                    body = Join(entry.description, $"消耗 {entry.cost}"), portrait = () => PlantPortrait((int)entry.icon)
                });
            }
        }

        var shooting = Read<ShootingAlmanacIndexFile>("ui/data/ShootingAlmanacIndex")?.entries
            ?? Array.Empty<ShootingAlmanacIndexedEntry>();
        foreach (var entry in shooting)
        {
            if (entry == null) continue;
            result.Add(new Row
            {
                category = Category.Shooting, title = entry.title,
                aliases = $"{entry.id} {entry.group} {entry.relatedPlant}", body = Join(entry.description, entry.condition)
            });
        }
        return result;
    }

    private static string Join(string a, string b) => string.IsNullOrWhiteSpace(a) ? b ?? string.Empty
        : string.IsNullOrWhiteSpace(b) ? a : a + "\n\n" + b;
}
