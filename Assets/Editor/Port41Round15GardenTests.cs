using System;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ZenGarden;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;

public static class Port41Round15GardenTests
{
    private static readonly string[] MenuNames =
    {
        "GardenUI", "GardenWorldUI", "GardenBagMenu", "GardenStoreMenu", "GardenProtectionMenu",
        "BigGardenUI", "HoverGardenInterface", "HoverGardenPanel"
    };

    public static void Run()
    {
        var host = new GameObject("E18 Garden Editor canvas", typeof(Canvas));
        try
        {
            foreach (string name in MenuNames)
            {
                var asset = Resources.Load<GameObject>("ui/prefabs/" + name);
                Require(asset != null && asset.GetComponent<BaseMenu>() != null, $"E18 authored garden menu {name}.");
                Require(asset.GetComponentsInChildren<Transform>(true).All(t =>
                    GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0),
                    $"E18 {name} has all scripts.");
                Require(asset.GetComponentsInChildren<TMP_Text>(true).All(t => t.font != null),
                    $"E18 {name} has all TMP fonts.");
                var instance = Object.Instantiate(asset, host.transform, false);
                instance.SetActive(true);
                var rect = (RectTransform)host.transform;
                var adapter = UISafeAreaAdapter.Attach(instance);
                TestViewport(adapter, rect, 2732, 2048, new Rect(0, 30, 2732, 1988));
                TestViewport(adapter, rect, 2048, 1536, new Rect(0, 24, 2048, 1488));
                TestViewport(adapter, rect, 1920, 1080, new Rect(80, 20, 1760, 1040));
                Object.DestroyImmediate(instance);
            }
            foreach (string path in new[]
            {
                "garden/Garden", "garden/biggarden/GardenPrefab", "garden/biggarden/Player",
                "garden/biggarden/fishrod/FishRod", "garden/biggarden/fishrod/FishRodPrefab",
                "garden/GardenPot", "garden/GardenBigPot", "garden/GardenWaterPot", "garden/equip/AutoWater",
                "background/sprites/GardenBattle"
            })
            {
                var prefab = Resources.Load<GameObject>(path);
                Require(prefab != null, $"E18 authored garden resource {path}.");
                Require(prefab.GetComponentsInChildren<Transform>(true).All(t =>
                    GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0),
                    $"E18 resource {path} has its runtime and render bindings.");
            }
            Require(Resources.Load<HoverGardenConfig>("data/HoverGardenConfig") != null, "E18 typed HoverGardenConfig.");
        }
        finally
        {
            Object.DestroyImmediate(host);
        }
        Debug.Log("[E18 GARDEN ASSETS PASS] Eight actual garden menus in 4:3 and 16:9, props, tools, and configuration.");
    }

    private static void TestViewport(UISafeAreaAdapter adapter, RectTransform host, int width, int height, Rect safe)
    {
        host.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        host.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        Require(adapter.ApplyViewport(safe, width, height), $"E18 garden viewport {width} x {height}.");
        if (!adapter.TryGetInteractiveBounds(out Rect bounds)) return;
        var origin = host.rect.min;
        Require(bounds.xMin >= origin.x + safe.xMin - 2 && bounds.xMax <= origin.x + safe.xMax + 2
            && bounds.yMin >= origin.y + safe.yMin - 2 && bounds.yMax <= origin.y + safe.yMax + 2,
            $"E18 {adapter.name} interactive controls inside the {width} × {height} safe area.");
    }

    public static IEnumerator RunLive()
    {
        string sandbox = Port41VerificationPaths.Scratch("E18-garden-" + Guid.NewGuid().ToString("N"));
        using var saves = EvolutionSaveProfiles.UseTestDirectory(sandbox);
        var host = new GameObject("E18 Garden PlayMode canvas", typeof(Canvas), typeof(GraphicRaycaster));
        host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        GameObject eventHost = null;
        if (EventSystem.current == null) eventHost = new GameObject("E18 Garden EventSystem", typeof(EventSystem));
        try
        {
            var camera = Camera.main;
            Require(camera != null, "E18 PlayMode Garden camera.");
            var originalPosition = camera.transform.position;
            float originalSize = camera.orthographicSize;

            var zen = Open<GardenUI>("GardenUI", host.transform);
            yield return null;
            var zenSession = zen.GetComponent<GardenTouchSession>();
            Require(zenSession != null && zenSession.WorldRoot != null && zenSession.ViewCamera.IsConfigured
                && UIModalInput.BlocksWorldInput && UIModalInput.CanReceive(zen), "E18 actual zen garden exposes its camera and modal root.");
            Object.DestroyImmediate(zen.gameObject);
            yield return null;

            var big = Open<BigGardenUI>("BigGardenUI", host.transform);
            yield return null;
            Canvas.ForceUpdateCanvases();
            var session = big.GetComponent<GardenTouchSession>();
            Require(session != null && session.BigGarden != null && session.BigGarden.tilemap != null,
                "E18 large garden opens its authored world and tilemap.");
            var view = session.ViewCamera;
            var worldBounds = view.WorldBounds;
            var center = camera.pixelRect.center;
            var firstFinger = center - new Vector2(80, 0);
            var secondFinger = center + new Vector2(80, 0);
            Vector2 beforePan = view.TargetCenter;
            Require(view.BeginPointer(201, firstFinger), "E18 first garden finger is captured.");
            view.MovePointer(201, firstFinger + new Vector2(65, 30));
            Require((view.TargetCenter - beforePan).sqrMagnitude > 0.002f, "E18 one finger pans the actual large garden camera.");
            view.MovePointer(201, firstFinger);
            Require(view.BeginPointer(202, secondFinger) && view.SuppressesPlantTap,
                "E18 second finger begins a pinch and suppresses tool and plant taps.");
            Require(!session.BeginTool(GardenTouchTool.Water, 303, center), "E18 pinch rejects a tool capture.");
            view.MovePointer(202, center + new Vector2(6000, 0));
            Require(Mathf.Approximately(view.TargetZoom, GardenCamera.MaxZoom), "E18 pinch clamps zoom-in.");
            view.MovePointer(202, secondFinger);
            Require(Mathf.Approximately(view.TargetZoom, GardenCamera.MinZoom), "E18 pinch clamps zoom-out.");
            view.EndPointer(202);
            Require(view.SuppressesPlantTap, "E18 the remaining finger cannot trigger a plant tap after the pinch.");
            view.EndPointer(201);
            yield return null;
            Require(!view.SuppressesPlantTap && view.FingerCount == 0, "E18 pointer release clears pinch suppression next frame.");
            float zoom = 5f;
            view.Configure(camera, worldBounds, zoom);
            view.BeginPointer(211, center);
            view.MovePointer(211, center - new Vector2(100000, 100000));
            Vector2 clamped = view.ClampCenter(new Vector2(100000, 100000), view.TargetSize);
            Require((clamped - view.TargetCenter).sqrMagnitude < 0.001f, "E18 one-finger pan clamps to the authored map.");
            view.EndPointer(211);

            view.Configure(camera, worldBounds, zoom);
            var tile = session.BigGarden.tilemap.WorldToCell(view.TargetCenter);
            var equipment = GardenEquipment.SetEquipment(session.BigGarden, new EquipmentData
            {
                theColumn = tile.x, theRow = tile.y, theEquipmentType = EquipmentType.AutoWater, level = 1
            });
            Require(equipment != null && equipment.gameObject.activeInHierarchy, "E18 authored automatic water equipment spawns into the real tilemap.");
            var waterControl = big.GetComponentsInChildren<GardenToolTouch>().FirstOrDefault(x => x.name == "WaterBank");
            Require(waterControl != null, "E18 authored water slot receives EventSystem touch.");
            var pointer = new PointerEventData(EventSystem.current)
            {
                pointerId = 301,
                button = PointerEventData.InputButton.Left,
                position = center - new Vector2(130, 130)
            };
            waterControl.OnPointerDown(pointer);
            Require(session.IsDraggingTool, "E18 pointer down captures the garden tool.");
            pointer.position = camera.WorldToScreenPoint(equipment.transform.position);
            waterControl.OnDrag(pointer);
            Require(session.HighlightedEquipment == equipment && equipment.IsHighlighted,
                "E18 tool drag highlights the real GardenEquipment.");
            equipment.timer = 3;
            waterControl.OnPointerUp(pointer);
            Require(session.LastDropApplied && !session.IsDraggingTool && !equipment.IsHighlighted && equipment.timer <= 0.05f,
                "E18 release triggers garden equipment and restores its highlight.");

            Require(session.BeginTool(GardenTouchTool.Water, 302, center), "E18 captures a second tool gesture.");
            Require(!session.EndTool(302, -Vector2.one * 100) && !session.IsDraggingTool,
                "E18 releasing over an invalid tile cancels without leaving pointer state.");
            Require(view.BeginPointer(305, center), "E18 open-modal boundary starts with a captured finger.");
            var modal = Open<BaseMenu>("GardenProtectionMenu", host.transform);
            Require(view.FingerCount == 0 && !session.BeginTool(GardenTouchTool.Water, 302, center)
                && !UIModalInput.CanReceive(big), "E18 a real nested garden modal cancels and blocks world input.");
            Object.DestroyImmediate(modal.gameObject);
            Object.DestroyImmediate(big.gameObject);
            yield return null;

            Require(Board.Instance == null, "E18 standalone hover garden starts with no previous battle board.");
            var persistedPlant = GameAPP.prePlantPrefab.GetRegisteredIds().First(id =>
                GameAPP.prePlantPrefab[id] != null && GameAPP.prePlantPrefab[id]
                    .GetComponentsInChildren<SpriteRenderer>(true).Any(view =>
                        view.sprite != null && !view.name.Equals("Shadow", StringComparison.OrdinalIgnoreCase)));
            var hoverRun = new HoverGardenRunData();
            hoverRun.pots.Add(new HoverGardenPotData { column = 3, row = 2, quality = 1 });
            hoverRun.plants.Add(new SavePlantData { thePlantColumn = 3, thePlantRow = 2,
                thePlantType = (MixData.PlantType)persistedPlant });
            Require(EvolutionModeSaves.Current.SaveHoverGarden(hoverRun), "E18 store a real registered plant in a persisted hover slot.");
            var hover = Open<HoverGardenInterface>("HoverGardenInterface", host.transform);
            yield return null;
            var hoverSession = hover.GetComponent<GardenTouchSession>();
            Require(hoverSession != null && hoverSession.ViewCamera.IsConfigured,
                "E18 actual hover garden configures its interactive camera.");
            Require(hover.Owner?.Run != null && UIModalInput.CanReceive(hover), "E18 hover save loads and its HUD receives input.");
            Require(hoverSession.WorldRoot.GetComponentsInChildren<SpriteRenderer>().Any(renderer =>
                renderer.name == "Garden saved plant preview" && renderer.sprite != null),
                "E18 saved hover plant loads its actual registered sprite at the authored pot.");
            Object.DestroyImmediate(hover.gameObject);
            yield return null;
            Require(GardenTouchSession.Current == null && camera.transform.position == originalPosition
                && Mathf.Approximately(camera.orthographicSize, originalSize), "E18 closing each garden releases its runtime and returns the original camera.");
        }
        finally
        {
            Object.DestroyImmediate(host);
            if (eventHost != null) Object.DestroyImmediate(eventHost);
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }
        Debug.Log("[E18 GARDEN LIVE PASS] Authored Zen, Big and Hover garden scenes, pan, pinch, live equipment drag, and modal cancellation.");
    }

    private static T Open<T>(string name, Transform host) where T : BaseMenu
    {
        var prefab = Resources.Load<GameObject>("ui/prefabs/" + name);
        Require(prefab != null, $"E18 {name} instance resource.");
        var instance = Object.Instantiate(prefab, host, false);
        instance.SetActive(true);
        var menu = instance.GetComponent<T>();
        Require(menu != null, $"E18 {name} live menu component.");
        return menu;
    }
}
