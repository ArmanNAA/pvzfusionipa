using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;

public static class Port41Round14Tests
{
    private static readonly string[] CraterNames =
    {
        "crater_roof_center", "crater_roof_left", "crater_water_day", "crater_water_night"
    };

    [Serializable]
    private sealed class HelpTopic
    {
        public string title;
        public string body;
    }

    [Serializable]
    private sealed class HelpDocument
    {
        public HelpTopic[] topics;
    }

    public static void TestE17()
    {
        TestImportedModeAssets();
        Port41Round14UiTests.Run();
        Port41Round14SaveTests.Run();
        Port41Round14MemoryTests.Run();
        Debug.Log("[E17 PASS] Real M14 mode UI, grid assets, save recovery and cleanup checks.");
    }

    public static IEnumerator RunLive() => Port41Round4PlayRunner.RunSuites(14,
        ("Title menu navigation", TestModeEntry()),
        ("Mode menus", Port41Round14UiTests.RunLive()),
        ("Mode cleanup", Port41Round14MemoryTests.RunLive()));

    private static IEnumerator TestModeEntry()
    {
        var host = new GameObject("E17 title menu canvas", typeof(Canvas), typeof(GraphicRaycaster), typeof(EventSystem));
        host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        EvolutionCardPanel panel = null;
        Camera camera = Camera.main;
        Vector3 cameraPosition = camera.transform.position;
        try
        {
            var title = Object.Instantiate(Resources.Load<GameObject>("UI/MainMenu/MainMenuFHD"), host.transform, false);
            UISafeAreaAdapter.Attach(title);
            M14ModeMenuEntry.Attach(title);
            var entry = title.transform.Find("模式与存档")?.GetComponent<Button>();
            Require(entry != null && entry.IsInteractable(), "E17 authored title offers the mode entry.");
            var pointer = new PointerEventData(host.GetComponent<EventSystem>())
            {
                button = PointerEventData.InputButton.Left, pointerId = 0
            };
            entry.OnPointerClick(pointer);
            yield return null;
            panel = Object.FindObjectOfType<EvolutionCardPanel>();
            Require(panel != null && panel.ResultCount == 6, "E17 the title mode picker opens six routes including board saves.");
            var travel = panel.GetComponentsInChildren<EvolutionCardTile>().FirstOrDefault(tile => tile.BoundId == 0);
            Require(travel != null, "E17 travel entry is bound to a real scroll card.");
            travel.OnPointerDown(pointer);
            travel.OnPointerUp(pointer);
            travel.OnPointerClick(pointer);
            for (int frame = 0; frame < 3; frame++) yield return null;
            var menu = host.GetComponentInChildren<TravelMenu>();
            Require(menu != null && !title.activeSelf && UIModalInput.BlocksWorldInput,
                "E17 travel entry pushes the real mode menu and captures world input.");
            menu.PopMenu();
            yield return null;
            Require(title.activeSelf && host.GetComponentInChildren<TravelMenu>() == null,
                "E17 closing travel restores the authored title.");
            Debug.Log("[E17 ENTRY LIVE PASS] MainMenuFHD lists six destinations and returns from TravelMenu.");
        }
        finally
        {
            if (panel != null) panel.Close();
            Object.DestroyImmediate(host);
            camera.transform.position = cameraPosition;
        }
        yield return null;
    }

    private static void TestImportedModeAssets()
    {
        var config = Resources.Load<TravelRogueConfig>("data/TravelRogueConfig");
        Require(config != null && TravelRogueConfig.Instance == config && config.stageCount > 0 && config.waveInterval > 0f
            && !string.IsNullOrEmpty(config.firstStage) && !string.IsNullOrEmpty(config.laterStage)
            && Enum.IsDefined(typeof(SceneType), config.scene), "E17 real mode config must retain authored values.");

        var help = Resources.Load<TextAsset>("data/help/LevelCreatorHelp");
        var document = help != null ? JsonUtility.FromJson<HelpDocument>(help.text) : null;
        Require(document?.topics != null && document.topics.Length > 0
            && document.topics.All(t => t != null && !string.IsNullOrWhiteSpace(t.title) && !string.IsNullOrWhiteSpace(t.body)),
            "E17 authored help topics must contain readable titles and bodies.");

        const string grid = "Assets/Resources/griditem/";
        foreach (string name in CraterNames)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{grid}crater/{name}.asset");
            var image = AssetDatabase.LoadAssetAtPath<Texture2D>($"{grid}crater/{name}.png");
            Require(sprite != null && sprite.texture != null && image != null && image.width > 0,
                $"E17 crater art and texture must resolve for {name}.");
        }

        for (int id = 33; id <= 41; id++)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{grid}scarypot/ExtraPot_{id}.asset");
            Require(sprite != null && sprite.texture != null, $"E17 authored pot sprite {id}.");
        }

        var tower = Resources.Load<RuntimeAnimatorController>("griditem/grave/towergrave/TowerGrave");
        Require(tower != null, "E17 read the real tower grave controller through Resources.");
        var legacy = Resources.Load<TextAsset>("LawnStrings");
        Require(legacy != null && JsonUtility.FromJson<AlmanacMgr.PlantData>(legacy.text).plants.Count == 106,
            "E17 legacy LawnStrings must retain 106 plants.");
        Debug.Log("[E17 ASSETS PASS] Actual TravelRogueConfig, LevelCreatorHelp, and all 18 grid assets.");
    }
}
