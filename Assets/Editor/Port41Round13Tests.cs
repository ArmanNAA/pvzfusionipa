using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

public static class Port41Round13Tests
{
    public static void TestE16()
    {
        Port41Round13FontTests.Run();
        Port41Round13TouchTests.Run();
        Port41Round13BrowseTests.Run();
        var legacy = Resources.Load<TextAsset>("LawnStrings");
        Require(legacy != null && JsonUtility.FromJson<AlmanacMgr.PlantData>(legacy.text).plants.Count == 106,
            "E16 legacy LawnStrings entries remain at 106.");
        Require(Resources.Load<GameObject>(M13ProgressionView.EvolutionPrefabPath) != null
            && Resources.Load<GameObject>(M13ProgressionView.TalentPrefabPath) != null,
            "E16 both authored progression pages must resolve.");
        Debug.Log("[E16 PASS] M13 UI assets, fonts, imported data and interactions.");
    }

    public static IEnumerator RunLive() => Port41Round4PlayRunner.RunSuites(13,
        ("Safe area and input", Port41Round13TouchTests.RunLive()),
        ("Almanac", Port41Round13BrowseTests.RunLive()),
        ("Evolution and talents", ProgressionLive()));

    private static IEnumerator ProgressionLive()
    {
        var shell = new GameObject("E16 progression canvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        shell.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = shell.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        var priorEventSystem = EventSystem.current;
        GameObject addedEventSystem = null;
        if (priorEventSystem == null) addedEventSystem = new GameObject("E16 UI event system", typeof(EventSystem));
        try
        {
            foreach (bool talents in new[] { false, true })
            {
                string path = talents ? M13ProgressionView.TalentPrefabPath : M13ProgressionView.EvolutionPrefabPath;
                var prefab = Resources.Load<GameObject>(path);
                Require(prefab != null, $"E16 missing authored page {path}.");
                var instance = Object.Instantiate(prefab, shell.transform, false);
                var page = M13ProgressionView.Mount(instance, talents);
                Require(page != null && page.Nodes.Count == (talents ? 47 : 100),
                    $"E16 data must bind to real progression nodes on {path}: {page?.Nodes.Count ?? 0}.");
                yield return null;
                Canvas.ForceUpdateCanvases();

                var zoom = page.ZoomView;
                zoom.SetView(new Vector2(90000, -90000), 4f);
                Vector2 limits = zoom.PanLimits;
                Require(Mathf.Approximately(zoom.Zoom, 2f) && zoom.Pan == new Vector2(limits.x, -limits.y),
                    "E16 upper zoom and both scroll bounds.");
                zoom.SetView(new Vector2(-90000, 90000), 0.1f);
                limits = zoom.PanLimits;
                Require(Mathf.Approximately(zoom.Zoom, 0.5f) && zoom.Pan == new Vector2(-limits.x, limits.y),
                    "E16 lower zoom and opposite scroll bounds.");

                zoom.SetView(Vector2.zero, 1f);
                zoom.ZoomAt(1.25f, new Vector2(20f, -20f));
                limits = zoom.PanLimits;
                Require(Mathf.Approximately(zoom.Zoom, 1.25f) &&
                    Vector2.Distance(zoom.Pan, new Vector2(-Mathf.Min(5f, limits.x), Mathf.Min(5f, limits.y))) < 0.01f,
                    "E16 focal zoom preserves the point under the gesture within clamps.");
                zoom.PanBy(new Vector2(90f, 30f));
                Require(Mathf.Abs(zoom.Pan.x) <= limits.x && Mathf.Abs(zoom.Pan.y) <= limits.y,
                    "E16 controller pan remains bounded.");
                Require(UIModalInput.BlocksWorldInput, "E16 live progression page isolates underlying board input.");
                string placeholder = page.DetailText.text;
                var first = page.Nodes[0];
                Color prior = first.targetGraphic.color;
                first.onClick.Invoke();
                Require(!string.IsNullOrWhiteSpace(page.DetailText.text) && page.DetailText.text != placeholder
                    && prior != first.targetGraphic.color, "E16 a real node highlights and updates its details.");
                Object.Destroy(instance);
                yield return null;
                yield return null;
            }
        }
        finally
        {
            Object.DestroyImmediate(shell);
            if (addedEventSystem != null) Object.DestroyImmediate(addedEventSystem);
        }
        Debug.Log("[E16 PROGRESSION LIVE PASS] Authored evolution and talent pages use live data, bounded zoom and modal node selection.");
    }
}
