using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameLevel.Abyss;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;
using static Port41EngineeringTests;

public static class Port41Round14UiTests
{
    private const string Prefabs = "ui/prefabs/";

    private static readonly string[] Assets =
    {
        "TravelMenu", "MultipleChoiceMenu", "MultipleChoiceMenu3", "TravelBuffMenu", "TravelLookMenu",
        "TravelStore", "AbyssMenu", "AbyssStorageMenu", "TowerMenu", "TowerUpgradeMenu",
        "TreasureMainMenu", "TreasureWarehouseMenu", "PlayerSaveMenu"
    };

    public static void Run()
    {
        foreach (string name in Assets)
        {
            var asset = Resources.Load<GameObject>(Prefabs + name);
            Require(asset != null && asset.GetComponent<BaseMenu>() != null, $"E17 authored mode menu {name}.");
            foreach (var child in asset.GetComponentsInChildren<Transform>(true))
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0,
                    $"E17 missing script in {name}/{child.name}.");
            foreach (var text in asset.GetComponentsInChildren<TMP_Text>(true))
                Require(text.font != null && text.fontSharedMaterial != null,
                    $"E17 missing font or font material in {name}/{text.name}.");

            CheckBounds(asset, 2732, 2048);
            CheckBounds(asset, 2048, 1536);
            CheckBounds(asset, 1920, 1080);
        }

        Require(Mathf.Approximately(UISafeAreaAdapter.TouchTargetPixels(264f), 88f),
            "E17 Retina minimum hit target is 44 points.");
    }

    private static void CheckBounds(GameObject prefab, int width, int height)
    {
        var root = new GameObject("E17 viewport", typeof(RectTransform), typeof(Canvas));
        root.SetActive(false);
        root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var parent = root.GetComponent<RectTransform>();
        parent.sizeDelta = new Vector2(1920f, 1920f / width * height);
        try
        {
            var instance = Object.Instantiate(prefab, root.transform, false);
            var adapter = UISafeAreaAdapter.Attach(instance);
            var safeArea = new Rect(36, 24, width - 72, height - 72);
            Require(adapter.ApplyViewport(safeArea, width, height), $"E17 apply safe area on {prefab.name}.");
            if (!adapter.TryGetInteractiveBounds(out Rect bounds)) return;
            Vector2 min = parent.rect.min + Vector2.Scale(parent.rect.size,
                new Vector2(safeArea.xMin / width, safeArea.yMin / height));
            Vector2 max = parent.rect.min + Vector2.Scale(parent.rect.size,
                new Vector2(safeArea.xMax / width, safeArea.yMax / height));
            Require(bounds.xMin >= min.x - 1f && bounds.yMin >= min.y - 1f
                && bounds.xMax <= max.x + 1f && bounds.yMax <= max.y + 1f,
                $"E17 {prefab.name} authored controls stay in {width}×{height} safe area: {bounds}, {min}–{max}.");
        }
        finally { Object.DestroyImmediate(root); }
    }

    public static IEnumerator RunLive()
    {
        string sandbox = Port41VerificationPaths.Scratch("E17ModeUi-" + Guid.NewGuid().ToString("N"));
        using var scope = EvolutionSaveProfiles.UseTestDirectory(sandbox);
        var root = new GameObject("E17 authored mode menus", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        GameObject addedEvents = null;
        if (EventSystem.current == null) addedEvents = new GameObject("E17 event system", typeof(EventSystem));
        try
        {
            Port41ContentBootstrap.ForceRegisterInEditorOrTests();
            var ids = EvolutionCardIndex.GetRegisteredIds();
            Require(ids.Count >= 600, "E17 exercises the real imported plant registration.");
            var entries = ids.Select(id => ModeInventorySources.Plant((PlantType)id,
                id >= 1000 ? "融合" : "基础", id >= 1000 ? "高阶" : "通用")).ToList();

            var abyss = new AbyssData { currentPlants = ids.Select(id => (PlantType)id).ToList() };
            Require(EvolutionModeSaves.Current.SaveAbyss(abyss), "E17 seeds real test-sandbox Abyss inventory.");
            var treasure = new TreasureSaveData
            {
                treasureCards = ids.Select(id => new TreasureCardData((PlantType)id, 12, 20)
                    { thePlantType = (PlantType)id, durability = 12, maxDurability = 20 }).ToList()
            };
            Require(EvolutionModeSaves.Current.SaveTreasure(treasure), "E17 seeds real test-sandbox treasure inventory.");

            foreach (var menuName in Assets)
            {
                var menu = Open<BaseMenu>(menuName, root.transform);
                Require(menu.GetComponent<UISafeAreaAdapter>() != null && menu.GetComponent<UIModalInput>() != null
                    && UIModalInput.BlocksWorldInput && UIModalInput.CanReceive(menu),
                    $"E17 live safe area and modal input are mounted for {menuName}.");
                Object.DestroyImmediate(menu.gameObject);
            }
            Require(UIModalInput.BlocksWorldInput, "E17 closing a modal also consumes the release frame.");
            yield return null;
            Require(!UIModalInput.BlocksWorldInput, "E17 modal input returns to the board on the following frame.");

            var list = Open<TravelLookMenu>("TravelLookMenu", root.transform);
            list.SetEntries(entries);
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return null;
            var windows = list.GetComponentsInChildren<TravelLookBuff>(true);
            Require(list.ResultCount == entries.Count && windows.Length > 0,
                "E17 authored travel menu binds 600+ real rows into its native buff windows.");
            int firstCount = list.ResultCount;
            list.NextPage();
            list.LookBuff("融合");
            Require(list.ResultCount > 0 && list.ResultCount < firstCount,
                "E17 category filter slices 600+ bound rows in TravelLookMenu.");
            list.LookBuff("");
            list.SetEntries(ModeInventorySources.Travel(TravelRogueConfig.Instance));
            int nativeTotal = list.ResultCount;
            list.LookBuff("进阶词条");
            Require(list.ResultCount > 0 && list.ResultCount < nativeTotal,
                "E17 travel category filters slice the native TravelLookMenu list.");
            list.LookBuff("");
            list.LastPage();
            Object.DestroyImmediate(list.gameObject);
            yield return null;

            var panelHost = new GameObject("E17 panel host", typeof(RectTransform));
            var panelHostRect = panelHost.GetComponent<RectTransform>();
            panelHostRect.SetParent(root.transform, false);
            panelHostRect.anchorMin = Vector2.zero;
            panelHostRect.anchorMax = Vector2.one;
            panelHostRect.offsetMin = Vector2.zero;
            panelHostRect.offsetMax = Vector2.zero;
            var panel = ModeInventoryPanel.Mount(panelHostRect, new Vector2(0.05f, 0.1f), new Vector2(0.95f, 0.9f));
            panel.SetEntries(entries);
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return null;
            Require(panel.ResultCount == entries.Count && panel.PageCount > 1 && panel.Tiles.Count > 0
                && panel.Tiles.Count <= ModeInventoryPanel.PoolLimit, "E17 pool remains bounded with 600+ real rows.");
            int tileCount = panel.Tiles.Count;
            var tile = panel.Tiles[0];
            var first = tile.Entry;
            panel.ScrollTo(0);
            yield return null;
            Require(tile == panel.Tiles[0] && tile.Entry != first && tile.Caption == tile.Entry.Title
                && panel.Tiles.Count == tileCount, "E17 scrolling rebinds an existing tile and updates its text.");
            panel.MovePage(1);
            Require(panel.Page == 1 && panel.Tiles[0].Entry == entries[ModeInventoryPanel.PageSize],
                "E17 next page binds the correct source offset.");
            panel.SetFilter("融合", "高阶");
            int count = entries.Count(entry => entry.Category == "融合" && entry.Rarity == "高阶");
            Require(count > 0 && count < entries.Count && panel.ResultCount == count && panel.Page == 0,
                "E17 category and rarity filters work together and reset the pager.");
            string keyword = entries.First(entry => entry.Category == "融合").Id;
            panel.SetSearch(keyword);
            int expected = entries.Count(entry => entry.Category == "融合" && entry.Rarity == "高阶"
                && new[] { entry.Id, entry.Title, entry.Description }
                    .Any(value => value.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0));
            Require(expected > 0 && panel.ResultCount == expected, "E17 search matches real ID and text on the filtered page.");

            var pointer = Touch();
            tile.OnPointerDown(pointer);
            pointer.position = new Vector2(100, 100);
            tile.OnPointerUp(pointer);
            tile.OnPointerClick(pointer);
            Require(panel.Selected == null, "E17 scrolling does not select a card.");
            pointer = Touch();
            tile.OnPointerDown(pointer);
            tile.OnPointerUp(pointer);
            tile.OnPointerClick(pointer);
            Require(panel.Selected == tile.Entry, "E17 short touch selects the recycled entry.");
            tile.OnPointerDown(Touch());
            float until = Time.realtimeSinceStartup + 2f;
            while (!panel.DetailsVisible && Time.realtimeSinceStartup < until) yield return null;
            var tooltip = Object.FindObjectOfType<TravelRogueTooltip>();
            Require(panel.DetailsVisible && tooltip != null && tooltip.gameObject.activeInHierarchy
                && tooltip.transform.Find("Title") != null && tooltip.transform.Find("Viewport") != null,
                "E17 long touch opens an anchored tooltip over the recycled list.");
            tooltip.Hide();
            Require(!panel.DetailsVisible, "E17 dismissing the tooltip hides details.");
            Object.DestroyImmediate(panelHost);
            yield return null;

            var storage = Open<AbyssStorageMenu>("AbyssStorageMenu", root.transform);
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return null;
            var storageRoot = storage.content != null ? storage.content : storage.transform;
            var abyssCards = storageRoot.GetComponentsInChildren<TheCard>(true).Where(c => c != null && c.gameObject.activeInHierarchy).ToArray();
            Require(abyssCards.Length == ids.Count, "E17 authored Abyss storage reads saved plant inventory.");
            Object.DestroyImmediate(storage.gameObject);
            yield return null;

            var warehouse = Open<TreasureWarehouseMenu>("TreasureWarehouseMenu", root.transform);
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return null;
            Require(warehouse.ResultCount == ids.Count && warehouse.cards.Count > 0,
                "E17 authored warehouse loads real saved cards into its paged grid.");
            Object.DestroyImmediate(warehouse.gameObject);
            yield return null;

            TestChoice(root.transform, entries);
        }
        finally
        {
            Object.DestroyImmediate(root);
            if (addedEvents != null) Object.DestroyImmediate(addedEvents);
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }
        Debug.Log("[E17 MODE UI LIVE PASS] Authored mode menus, choices, bounded storage, and touch modal routing.");
    }

    private static T Open<T>(string name, Transform parent) where T : BaseMenu
    {
        var prefab = Resources.Load<GameObject>(Prefabs + name);
        var instance = Object.Instantiate(prefab, parent, false);
        instance.SetActive(true);
        return instance.GetComponent<T>();
    }

    private static PointerEventData Touch() => new PointerEventData(EventSystem.current)
    {
        button = PointerEventData.InputButton.Left, pointerId = 17, position = new Vector2(32, 32)
    };

    private static void TestChoice(Transform parent, List<ModeInventoryPanel.Entry> entries)
    {
        var choice = Open<MultipleChoiceMenu3>("MultipleChoiceMenu3", parent);
        int optionActivation = -1;
        bool commandInvoked = false;
        var options = entries.Take(12).Select((entry, i) => new MultipleChoiceMenu3.Option
        {
            title = entry.Title, text = entry.Description, category = entry.Category, showPreview = false,
            quality = i == 6 ? 3 : 1, click = () => optionActivation = i
        }).ToList();
        choice.SetContent("E17", "实际卡槽", options, new List<MultipleChoiceMenu3.Command>
        {
            new MultipleChoiceMenu3.Command("确认", () => commandInvoked = true, slot: "ShopNext")
        });
        Require(choice.Title == "E17" && choice.PageCount == 3 && choice.Windows[0].title.text == options[0].title,
            "E17 actual option windows render the first page.");
        var openSlot = choice.GetComponentsInChildren<TheButton>().FirstOrDefault(button => button.transform.parent.name == "ShopNext");
        Require(openSlot != null, "E17 authored named command slot remains serialized and binds a real control.");
        var press = Touch();
        openSlot.OnPointerDown(press);
        openSlot.OnPointerUp(press);
        openSlot.OnPointerClick(press);
        Require(commandInvoked, "E17 named command slot receives the actual iOS pointer sequence.");

        choice.TurnPage();
        Require(choice.Windows[0].title.text == options[5].title, "E17 option slots rebind on page change.");
        press = Touch();
        var card = choice.Windows[0];
        card.OnPointerDown(press);
        card.OnPointerUp(press);
        card.OnPointerClick(press);
        Require(optionActivation == 5, "E17 authored option window invokes its current page callback.");

        choice.SetFilter(options[6].title, options[6].category, 3);
        Require(choice.FilteredOptionCount == 1 && choice.Page == 0 && choice.Windows[0].title.text == options[6].title,
            "E17 choice keyword, category, and rarity filters bind the expected card.");
        choice.SetOptionSold(6, true);
        choice.ClickOption(6);
        Require(optionActivation == 5 && choice.Windows[0].introduce.text == "已售出", "E17 sold card cannot activate.");
        var nextModal = Open<TravelBuffMenu>("TravelBuffMenu", parent);
        choice.ClickOption(0);
        Require(optionActivation == 5 && !UIModalInput.CanReceive(choice) && UIModalInput.CanReceive(nextModal),
            "E17 nested authored dialog owns input over the lower option dialog.");
    }
}
