using System.Collections;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;

public static class Port41Round15Tests
{
    private static readonly string[] ModeMenus =
    {
        "ShootingLevelMenu", "GodShootingMenu", "GodShootingPlantMenu", "PlayerShootingMenu",
        "AlmanacShootingMenu", "GardenUI", "GardenWorldUI", "GardenBagMenu", "GardenStoreMenu",
        "GardenProtectionMenu", "BigGardenUI", "HoverGardenInterface", "HoverGardenPanel"
    };

    private static readonly string[] ModePrefabs =
    {
        "garden/GardenPot", "garden/GardenWaterPot", "garden/GardenBigPot", "garden/biggarden/GardenPrefab",
        "garden/biggarden/fishrod/FishRod", "minipet/prefabs/PetFootball", "minipet/prefabs/PetHorse",
        "minipet/prefabs/PetSnowBoss", "playerprefabs/Player", "playerprefabs/ShootingPlayer",
        "playerprefabs/HealthSlider"
    };

    public static void TestE18()
    {
        TestImportedAssets();
        Port41Round15ShootingTests.Run();
        Port41Round15GardenTests.Run();
        Port41Round15SaveTests.Run();
        Debug.Log("[E18 PASS] Authored shooting and garden assets, touch geometry, and sandbox save recovery.");
    }

    public static IEnumerator RunLive() => Port41Round4PlayRunner.RunSuites(15,
        ("Shooting and garden title entry", TestTitleEntry()),
        ("Two-finger shooting", Port41Round15ShootingTests.RunLive()),
        ("Garden gestures", Port41Round15GardenTests.RunLive()),
        ("Garden save recovery", Port41Round15SaveTests.RunLive()));

    private static void TestImportedAssets()
    {
        foreach (string name in ModeMenus)
            ValidatePrefab("ui/prefabs/" + name);
        foreach (string path in ModePrefabs)
            ValidatePrefab(path);

        var config = Resources.Load<HoverGardenConfig>("data/HoverGardenConfig");
        Require(config != null && HoverGardenConfig.Instance == config && config.maximumSun > 0
            && config.baseHealth > 0 && config.usableColumns > 0 && config.usableColumns <= 9,
            "E18 the real HoverGardenConfig preserves its authored starting values.");
        var loon = Resources.Load<TextAsset>("audio/music/Loon");
        Require(loon != null && loon.bytes.Length > 0
            && AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/audio" }).Length == 131,
            "E18 Loon text and the 131 authored audio clips retain separate imports.");
        Debug.Log("[E18 ASSETS PASS] 13 mode menus, 11 world/pet/player prefabs, HoverGardenConfig, Loon text, and 131 audio clips.");
    }

    private static void ValidatePrefab(string path)
    {
        var prefab = Resources.Load<GameObject>(path);
        Require(prefab != null, $"E18 authored resource {path} must load.");
        foreach (var child in prefab.GetComponentsInChildren<Transform>(true))
            Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0,
                $"E18 {path}/{child.name} has a missing component.");
        foreach (var text in prefab.GetComponentsInChildren<TMP_Text>(true))
            Require(text.font != null && text.fontSharedMaterial != null,
                $"E18 {path}/{text.name} keeps its authored TMP bindings.");
    }

    private static IEnumerator TestTitleEntry()
    {
        var host = new GameObject("E18 title menu canvas", typeof(Canvas), typeof(GraphicRaycaster), typeof(EventSystem));
        host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        EvolutionCardPanel panel = null;
        var camera = Camera.main;
        var savedPosition = camera.transform.position;
        try
        {
            var title = Object.Instantiate(Resources.Load<GameObject>("UI/MainMenu/MainMenuFHD"), host.transform, false);
            UISafeAreaAdapter.Attach(title);
            M15ModeMenuEntry.Attach(title);
            var entry = title.transform.Find("射击与花园")?.GetComponent<Button>();
            Require(entry != null && entry.IsInteractable(), "E18 the authored title offers the M15 mode entry.");
            var pointer = new PointerEventData(host.GetComponent<EventSystem>())
            {
                button = PointerEventData.InputButton.Left, pointerId = 0
            };
            entry.OnPointerClick(pointer);
            yield return null;
            panel = Object.FindObjectOfType<EvolutionCardPanel>();
            Require(panel != null && panel.ResultCount == 4, "E18 the title lists shooting and three garden modes.");
            var card = panel.GetComponentsInChildren<EvolutionCardTile>().FirstOrDefault(tile => tile.BoundId == 0);
            Require(card != null, "E18 the shooting destination has a bound touch card.");
            card.OnPointerDown(pointer);
            card.OnPointerUp(pointer);
            card.OnPointerClick(pointer);
            for (int frame = 0; frame < 3; frame++) yield return null;
            var menu = host.GetComponentInChildren<ShootingLevelMenu>();
            Require(menu != null && !title.activeSelf && UIModalInput.BlocksWorldInput,
                "E18 the actual shooting menu claims world input.");
            menu.PopMenu();
            yield return null;
            Require(title.activeSelf && host.GetComponentInChildren<ShootingLevelMenu>() == null,
                "E18 closing the shooting menu restores the title.");
            Debug.Log("[E18 ENTRY LIVE PASS] Opened and closed the authored shooting menu from MainMenuFHD.");
        }
        finally
        {
            if (panel != null) panel.Close();
            Object.DestroyImmediate(host);
            camera.transform.position = savedPosition;
        }
        yield return null;
    }
}
