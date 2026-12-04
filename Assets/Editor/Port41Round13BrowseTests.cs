using System;
using System.Collections;
using System.Linq;
using GameLevel.RogueShooting;
using PlantEvolution;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

public static class Port41Round13BrowseTests
{
    public static void Run()
    {
        var details = M13AlmanacBrowser.Read<M13AlmanacBrowser.DetailsFile>("DetailStrings")?.details;
        Require(details != null && details.Length == 48 && details.All(row => Present(row.type, row.title, row.text))
            && details.Any(row => row.title.Contains("诸神")),
            "E16 packaged mechanisms include the 诸神 entry and readable fields.");
        var zombies = M13AlmanacBrowser.Read<M13AlmanacBrowser.ZombiesFile>("ZombieStrings")?.zombies;
        Require(zombies != null && zombies.Length == 242 && zombies.All(row => Present(row.name, row.info))
            && zombies.Any(row => row.theZombieType == 339),
            "E16 packaged zombie descriptions actually deserialize.");
        var evolution = PlantEvolutionConfigLoader.LoadConfig().plants;
        Require(evolution.Count == 14 && evolution.All(row => row?.value?.routes?.Count > 0
            && Present(row.key, row.value.basePlant)
            && row.value.routes.All(route => Present(route.routeName) && route.stages != null
                && route.stages.Count > 0 && route.stages.All(stage => Present(stage.plantType)))),
            "E16 real evolution configuration has routes and stages.");
        var talent = M13AlmanacBrowser.Read<TalentDatas>("talent/TalentData")?.talentDatas;
        Require(talent != null && talent.Count == 47
            && talent.Select(row => row.id).Distinct().Count() == talent.Count
            && talent.All(row => Present(row.name, row.description)), "E16 real talent nodes deserialize.");
        var shooting = M13AlmanacBrowser.Read<ShootingAlmanacIndexFile>("ui/data/ShootingAlmanacIndex");
        Require(shooting != null && shooting.schemaVersion == 4 && Present(shooting.sourceHash)
            && shooting.roots?.Length == 21 && shooting.plants?.Length == 121
            && shooting.portraits?.Length == 126 && shooting.entries?.Length == 88
            && shooting.entries.All(entry => Present(entry.id, entry.title, entry.category)),
            "E16 packaged shooting almanac index and entries deserialize.");
        Debug.Log("[E16 BROWSE EDIT PASS] Real JSON schemas cover 48 details, 242 zombie rows, 14 evolution trees, 47 talents and 88 shooting entries.");
    }

    private static bool Present(params string[] values) => values.All(value => !string.IsNullOrWhiteSpace(value));

    public static IEnumerator RunLive()
    {
        var actualPrefab = Resources.Load<GameObject>("UI/Almanac/Almanac");
        Require(actualPrefab != null, "E16 the actual registered almanac prefab must load.");
        var view = Object.Instantiate(actualPrefab);
        var host = new GameObject("E16 canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        GameObject events = EventSystem.current == null ? new GameObject("E16 events", typeof(EventSystem)) : null;
        EvolutionCardPanel panel = null;
        try
        {
            M13AlmanacBrowser.Attach(view.transform, host.transform);
            var entry = host.transform.Find("M13 catalog controls/图鉴检索").GetComponent<Button>();
            Require(entry != null, "E16 the authored almanac exposes the catalog entry.");
            entry.onClick.Invoke();
            panel = Object.FindObjectOfType<EvolutionCardPanel>();
            Require(panel != null && EvolutionCardPanel.IsOpen, "E16 opens the real catalog UI.");
            yield return null;
            Canvas.ForceUpdateCanvases();

            var roster = EvolutionCardIndex.GetRegisteredIds();
            Require(roster.Count >= 653 && panel.ResultCount == roster.Count, "E16 the plant tab lists all registered evolved plants.");
            var scroll = panel.GetComponentInChildren<ScrollRect>();
            var initial = panel.GetComponentsInChildren<EvolutionCardTile>();
            Require(initial.Length > 0 && panel.AllocatedTileCount <= 48 && scroll.content.rect.height > scroll.viewport.rect.height,
                "E16 the 600+ entry catalog uses a bounded card pool.");

            var first = initial[0];
            int previousBinding = first.BoundId;
            var caption = first.transform.Find("Caption").GetComponent<TMP_Text>();
            string previousText = caption.text;
            scroll.verticalNormalizedPosition = 0f;
            scroll.onValueChanged.Invoke(scroll.normalizedPosition);
            yield return null;
            Require(first.gameObject.activeInHierarchy && first.BoundId != previousBinding && caption.text != previousText
                && caption.text == AlmanacMgr.GetPlantName(roster[first.BoundId])
                && panel.AllocatedTileCount <= 48,
                "E16 the same pooled node rebinds its ID and label at the opposite end.");
            var last = panel.GetComponentsInChildren<EvolutionCardTile>().Last();
            Require(last.BoundId == roster.Count - 1, "E16 the final real plant record is reachable.");

            var search = panel.GetComponentInChildren<TMP_InputField>();
            Require(search != null, "E16 requires a real TMP search field.");
            VerifySearch(panel, search, roster, "5008");
            string english = M13AlmanacBrowser.PlantSearchAliases(5008).Split(' ').Last().ToUpperInvariant();
            Require(english.Length > 2 && !char.IsDigit(english[0]), "E16 flagship English alias exists in the current manifest.");
            VerifySearch(panel, search, roster, english);
            VerifySearch(panel, search, roster, AlmanacMgr.GetPlantName(5008));
            search.text = "E16-ZZZ，不存在";
            Require(panel.ResultCount == 0 && panel.GetComponentsInChildren<EvolutionCardTile>().Length == 0,
                "E16 an unmatched filter produces no active tile.");
            search.text = string.Empty;
            Require(panel.ResultCount == roster.Count, "E16 clearing search restores the tab.");

            panel.transform.Find("SafeArea/图鉴检索/Filters/诸神").GetComponent<Button>().onClick.Invoke();
            Require(panel.ResultCount > 0, "E16 actual 诸神 rows are listed.");
            var gods = panel.GetComponentsInChildren<EvolutionCardTile>().First();
            string heading = gods.transform.Find("Caption").GetComponent<TMP_Text>().text;
            Click(gods);
            var detail = panel.transform.Find("SafeArea/Detail");
            Require(detail != null && detail.gameObject.activeInHierarchy
                && detail.Find("Title").GetComponent<TMP_Text>().text == heading,
                "E16 a real pointer tap opens the correct detail.");
            panel.transform.Find("Backdrop").GetComponent<Button>().onClick.Invoke();
            Require(!detail.gameObject.activeSelf && EvolutionCardPanel.IsOpen,
                "E16 tapping blank background dismisses detail and keeps the current index.");
            Debug.Log("[E16 BROWSE LIVE PASS] Real almanac, 653+ records, <=48 pooled cards, three search inputs, 诸神 tab and tap dismissal.");
        }
        finally
        {
            if (panel != null) panel.Close();
            Object.DestroyImmediate(view);
            Object.DestroyImmediate(host);
            if (events != null) Object.DestroyImmediate(events);
        }
    }

    private static void VerifySearch(EvolutionCardPanel panel, TMP_InputField search,
        System.Collections.Generic.List<int> roster, string keyword)
    {
        int expected = roster.Count(id => Includes(AlmanacMgr.GetPlantName(id), keyword) ||
            Includes(M13AlmanacBrowser.PlantSearchAliases(id), keyword));
        Require(expected > 0 && expected < roster.Count, "E16 search test query narrows real source data.");
        search.text = keyword;
        Require(panel.ResultCount == expected && panel.ResultCount < roster.Count && panel.AllocatedTileCount <= 48,
            $"E16 '{keyword}' search returns exactly the matching records.");
        foreach (var tile in panel.GetComponentsInChildren<EvolutionCardTile>())
        {
            int id = roster[tile.BoundId];
            var caption = tile.transform.Find("Caption").GetComponent<TMP_Text>().text;
            Require(caption == AlmanacMgr.GetPlantName(id) &&
                (Includes(caption, keyword) || Includes(M13AlmanacBrowser.PlantSearchAliases(id), keyword)),
                "E16 no stale label, ID or excluded tile survives rebinding.");
        }
    }

    private static bool Includes(string text, string keyword) =>
        text.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;

    private static void Click(EvolutionCardTile tile)
    {
        var click = new PointerEventData(EventSystem.current)
        {
            button = PointerEventData.InputButton.Left, pointerId = 10, position = new Vector2(52f, 39f)
        };
        tile.OnPointerDown(click);
        tile.OnPointerUp(click);
        tile.OnPointerClick(click);
    }
}
