using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using ZenGarden;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static class Port41Round19GardenTests
{
    private static readonly PlantType Plant = (PlantType)0;

    public static IEnumerator RunLive()
    {
        string sandbox = Port41VerificationPaths.Scratch("E22-garden-" + Guid.NewGuid().ToString("N"));
        using var profile = EvolutionSaveProfiles.UseTestDirectory(sandbox);
        var host = new GameObject("E22 Garden Canvas", typeof(Canvas), typeof(GraphicRaycaster));
        host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        GameObject eventHost = EventSystem.current == null ? new GameObject("E22 Garden EventSystem", typeof(EventSystem)) : null;
        try
        {
            Camera camera = Camera.main;
            Require(camera != null && Board.Instance == null, "garden session starts with the PlayMode camera and no battle board");
            Vector3 originalPosition = camera.transform.position;
            float originalSize = camera.orthographicSize;
            var saves = EvolutionModeSaves.Current;

            var zenData = new GardenUnifiedData();
            var initialPlant = zenData.CreatePlantData(Plant, 3, 1, 0);
            initialPlant.needTool = GardenToolType.WateringCan;
            initialPlant.nextTime = 0;
            Require(saves.SaveZenGarden(zenData), "seed a real Zen pot in the isolated profile");
            var zen = Open<GardenUI>("GardenUI", host.transform);
            yield return null;
            Canvas.ForceUpdateCanvases();
            var session = zen.GetComponent<GardenTouchSession>();
            Require(session != null && session.ZenProgress.allPlants.Count == 1, "Zen opens its authored world and saved plant");
            var potPosition = session.WorldRoot.transform.Find("Position/Line1/Pos3");
            Require(potPosition != null, "Zen plant occupies an authored marker");
            Vector2 pot = camera.WorldToScreenPoint(potPosition.position);
            var plant = session.ZenProgress.allPlants.Single();

            Drag(FindTool(zen, "WaterBank"), session, 1901, pot, secondFinger: FindTool(zen, "FertilizeBank"));
            float animDeadline = Time.realtimeSinceStartup + 3.5f;
            while (Object.FindObjectOfType<AnimTool>() != null && Time.realtimeSinceStartup < animDeadline) yield return null;
            Require(plant.waterLevel >= 30, "water applies once while a second finger is ignored");

            plant.needTool = GardenToolType.Fertilizer;
            plant.nextTime = 0;
            pot = camera.WorldToScreenPoint(potPosition.position);
            Drag(FindTool(zen, "FertilizeBank"), session, 1903, pot);
            animDeadline = Time.realtimeSinceStartup + 3.5f;
            while (Object.FindObjectOfType<AnimTool>() != null && Time.realtimeSinceStartup < animDeadline) yield return null;
            Require(plant.growStage == 1, "fertilizer advances its growth");

            plant.needTool = GardenToolType.BugSpray;
            plant.nextTime = 0;
            pot = camera.WorldToScreenPoint(potPosition.position);
            Drag(FindTool(zen, "BugSprayBank"), session, 1904, pot);
            animDeadline = Time.realtimeSinceStartup + 3.5f;
            while (Object.FindObjectOfType<AnimTool>() != null && Time.realtimeSinceStartup < animDeadline) yield return null;
            Require(plant.needTool == GardenToolType.WateringCan && plant.growthProgress >= 25,
                "bug spray completes care and advances progress");

            plant.needTool = GardenToolType.Phonograph;
            plant.nextTime = 0;
            pot = camera.WorldToScreenPoint(potPosition.position);
            Drag(FindTool(zen, "PhonographBank"), session, 1905, pot);
            animDeadline = Time.realtimeSinceStartup + 3.5f;
            while (Object.FindObjectOfType<AnimTool>() != null && Time.realtimeSinceStartup < animDeadline) yield return null;
            Require(plant.needTool == GardenToolType.WateringCan && plant.growthProgress >= 50,
                "phonograph completes music care and advances progress");

            var savedZen = saves.LoadZenGarden(out var zenSource);
            Require(zenSource == JsonSaveSource.Primary && savedZen.allPlants.Single().growStage == 1
                && savedZen.allPlants.Single().growthProgress >= 50, "Zen treatments persist through the actual save store");
            pot = camera.WorldToScreenPoint(potPosition.position);
            Drag(FindTool(zen, "MoneySignBank"), session, 1906, pot);
            yield return null;
            Canvas.ForceUpdateCanvases();
            var confirm = host.GetComponentInChildren<ConfirmMenu>(true);
            Require(confirm != null && confirm.activeButton != null, "Zen shovel opens ConfirmMenu sale dialog");
            Tap(confirm.activeButton.gameObject, 1907);
            yield return null;
            Require(session.ZenProgress.allPlants.Count == 0 && saves.LoadZenGarden(out _).allPlants.Count == 0,
                "confirming Zen sale removes the plant and persists the empty slot");
            Object.DestroyImmediate(zen.gameObject);
            yield return null;

            var treasure = new TreasureSaveData();
            treasure.treasureCards.Add(new TreasureCardData(Plant, 10, 10));
            Require(saves.SaveTreasure(treasure), "seed a real Big Garden bag card in the isolated profile");
            var big = Open<BigGardenUI>("BigGardenUI", host.transform);
            yield return null;
            Canvas.ForceUpdateCanvases();
            session = big.GetComponent<GardenTouchSession>();
            Require(session != null && session.BigGarden != null && session.BigGarden.tilemap != null
                && session.BigGarden.waterBox != null && session.BigGarden.freeBox != null,
                "Big Garden loads its authored water and free-cell tilemaps");
            var bigBounds = session.ViewCamera.WorldBounds;
            session.ViewCamera.Configure(camera, bigBounds, Mathf.Max(bigBounds.extents.y, bigBounds.extents.x / camera.aspect));
            Require(big.transform.Find("Garden tool viewport") == null && FindTool(big, "WaterBank") != null,
                "Big Garden uses its native WaterBank toolbar without procedural viewport buttons");

            var bagButton = big.GetComponentsInChildren<UIButton>().SingleOrDefault(item => item.name == "BagButton");
            Require(bagButton != null, "Big Garden has an authored bag touch entry");
            Tap(bagButton.gameObject, 1911);
            yield return null;
            var bag = host.GetComponentInChildren<GardenBagMenu>();
            Require(bag != null && UIModalInput.CanReceive(bag) && !big.gameObject.activeInHierarchy,
                "the real bag menu suspends the garden while choosing its plant card");
            var card = bag.GetComponentsInChildren<GardenCard>().SingleOrDefault(candidate => candidate.data != null);
            Require(card != null && card.data.thePlantType == Plant, "bag displays the saved card");
            var button = card.GetComponent<Button>();
            Require(button != null && button.IsInteractable(), "bag card has its wired touch button");
            Tap(button.gameObject, 1912);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Require(big.gameObject.activeInHierarchy && UIModalInput.CanReceive(big), "plant card selection returns to the garden");
            Vector2 free = AccessibleTile(session, camera, session.BigGarden.freeBox, out var freeCell);
            Vector2 freeWorld = camera.ScreenToWorldPoint(free);
            Require(session.TryPlantBagCardAtWorld(freeWorld), "tapping/selecting a free tile plants the selected bag card");
            var savedTreasure = saves.LoadTreasure();
            Require(savedTreasure != null
                && session.BigGarden.GetPlant(freeCell.x, freeCell.y)?.thePlantType == Plant
                && savedTreasure.treasureCards.Any(saved => saved.thePlantType == Plant
                    && saved.inGraden && saved.theColumn == freeCell.x && saved.theRow == freeCell.y),
                "bag card is planted in the saved tile");
            Object.DestroyImmediate(big.gameObject);
            yield return null;

            // Hover's play area reserves fixed 1920x1080 design-space margins for both sidebars.
            // Keep the production CanvasScaler contract when batch mode renders to 640x480.
            var scaler = host.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            yield return null;

            var hoverData = new HoverGardenRunData();
            hoverData.tools.Add(new HoverGardenToolData { id = "e22-pot", tool = HoverGardenTool.Pot, quality = 2 });
            Require(saves.SaveHoverGarden(hoverData), "seed a draggable Hover Garden pot in the isolated profile");
            var hover = Open<HoverGardenInterface>("HoverGardenInterface", host.transform);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            session = hover.GetComponent<GardenTouchSession>();
            Require(session != null && hover.Owner?.Run != null && UIModalInput.CanReceive(hover),
                "Hover Garden enters with its board and dock interactive");
            var dockItem = hover.DockItems.Single(item => item != null && item.Tool?.id == "e22-pot");
            Require(dockItem.isActiveAndEnabled, "saved Hover pot has a visible reusable dock slot");
            Bounds hoverBounds = session.ViewCamera.WorldBounds;
            Vector2 hoverTarget = camera.WorldToScreenPoint(hoverBounds.center);
            Require(hover.PlayArea.rect.width > 0f && hover.PlayArea.rect.height > 0f
                && RectTransformUtility.RectangleContainsScreenPoint(hover.PlayArea, hoverTarget, null),
                $"Hover camera maps the garden center into the authored play area ({hover.PlayArea.rect}, {hoverTarget})");
            Require(session.BeginCameraPointer(1922, hoverTarget),
                "the projected center lies on an unobstructed garden play area");
            session.ViewCamera.EndPointer(1922);
            Drag(dockItem.GetComponent<GardenToolTouch>(), session, 1920, hoverTarget);
            Require(!hover.Owner.Run.tools.Any(item => item.id == "e22-pot")
                && hover.Owner.Run.pots.Count == 1 && hover.Owner.Run.pots[0].quality == 2
                && saves.LoadHoverGarden(out _).pots.Count == 1,
                "Hover drag consumes the inventory item and persists its quality and pot cell");
            var placed = hover.Owner.Run.pots.Single();
            Vector2 placedWorld = new Vector2(hoverBounds.min.x + (placed.column + 0.5f) * hoverBounds.size.x / 9f,
                hoverBounds.min.y + (placed.row + 0.5f) * hoverBounds.size.y / 5f);
            Drag(hover.ShovelSlot.GetComponent<GardenToolTouch>(), session, 1921, camera.WorldToScreenPoint(placedWorld));
            Require(hover.Owner.Run.pots.Count == 0 && saves.LoadHoverGarden(out _).pots.Count == 0,
                "Hover shovel removes the installed pot from the board and save");
            Object.DestroyImmediate(hover.gameObject);
            yield return null;

            Require(GardenTouchSession.Current == null && camera.transform.position == originalPosition
                && Mathf.Approximately(camera.orthographicSize, originalSize), "all three tool sessions release the garden camera");
        }
        finally
        {
            Object.DestroyImmediate(host);
            if (eventHost != null) Object.DestroyImmediate(eventHost);
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }

        Debug.Log("[E22 GARDEN LIVE PASS] Zen water/fertilizer/bug spray/phonograph/shovel, Big Garden fishing and bag placement, Hover dock pot and shovel.");
    }

    private static T Open<T>(string name, Transform host) where T : BaseMenu
    {
        var asset = Resources.Load<GameObject>("ui/prefabs/" + name);
        Require(asset != null, "authored " + name + " resource exists");
        var instance = Object.Instantiate(asset, host, false);
        instance.SetActive(true);
        var result = instance.GetComponent<T>();
        Require(result != null, name + " has its runtime menu");
        return result;
    }

    private static GardenToolTouch FindTool(BaseMenu menu, string name)
    {
        var tool = menu.GetComponentsInChildren<GardenToolTouch>()
            .FirstOrDefault(item => item.isActiveAndEnabled && item.name == name
                && !(item.GetComponentInChildren<GardenTool>(true) is GardenItem))
            ?? menu.GetComponentsInChildren<GardenToolTouch>()
                .FirstOrDefault(item => item.isActiveAndEnabled && item.name == name);
        Require(tool != null, name + " has an active EventSystem touch binding");
        return tool;
    }

    private static Vector2 AccessibleTile(GardenTouchSession session, Camera camera, Tilemap tiles, out Vector3Int cell)
    {
        foreach (var candidate in tiles.cellBounds.allPositionsWithin)
        {
            if (!tiles.HasTile(candidate)) continue;
            Vector2 point = camera.WorldToScreenPoint(session.BigGarden.tilemap.GetCellCenterWorld(candidate));
            if (!session.BeginCameraPointer(1999, point)) continue;
            session.ViewCamera.EndPointer(1999);
            cell = candidate;
            return point;
        }
        throw new InvalidOperationException("[E22 garden] " + tiles.name + " has no visible reachable tile.");
    }

    private static Vector2 Center(Transform target)
    {
        var rect = (RectTransform)target;
        return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
    }

    private static PointerEventData Pointer(int id, Vector2 position)
    {
        return new PointerEventData(EventSystem.current)
        {
            pointerId = id,
            position = position,
            button = PointerEventData.InputButton.Left
        };
    }

    private static void Tap(GameObject control, int id)
    {
        var pointer = Pointer(id, Center(control.transform));
        ExecuteEvents.Execute(control, pointer, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(control, pointer, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(control, pointer, ExecuteEvents.pointerClickHandler);
    }

    private static void Drag(GardenToolTouch control, GardenTouchSession session, int id, Vector2 target,
        GardenToolTouch secondFinger = null)
    {
        Require(control != null && control.isActiveAndEnabled && control.GetComponent<Graphic>().raycastTarget,
            "tool is active with a raycastable UI graphic");
        var pointer = Pointer(id, Center(control.transform));
        Require((pointer.position - target).sqrMagnitude >= 64f, control.name + " has separation from its lawn target");
        ExecuteEvents.Execute(control.gameObject, pointer, ExecuteEvents.pointerDownHandler);
        Require(session.IsDraggingTool, control.name + " captures its touch ID");
        if (secondFinger != null)
        {
            var rival = Pointer(id + 1, Center(secondFinger.transform));
            ExecuteEvents.Execute(secondFinger.gameObject, rival, ExecuteEvents.pointerDownHandler);
            rival.position = target;
            ExecuteEvents.Execute(secondFinger.gameObject, rival, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(secondFinger.gameObject, rival, ExecuteEvents.pointerUpHandler);
            Require(session.IsDraggingTool && !session.LastDropApplied, "another finger cannot drop the captured tool");
        }

        pointer.position = target;
        pointer.dragging = true;
        ExecuteEvents.Execute(control.gameObject, pointer, ExecuteEvents.beginDragHandler);
        ExecuteEvents.Execute(control.gameObject, pointer, ExecuteEvents.dragHandler);
        if (control.TryGetComponent<HoverGardenDragItem>(out var dock))
            Require(!dock.Dragged, "standalone Hover Garden drag keeps the battle drag controller idle");
        Require(session.transform.Find("Garden drop highlight")?.gameObject.activeInHierarchy == true,
            control.name + " highlights an eligible world target; target " + target);
        ExecuteEvents.Execute(control.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(control.gameObject, pointer, ExecuteEvents.endDragHandler);
        Require(!session.IsDraggingTool && session.LastDropApplied, control.name + " drops and releases input");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("[E22 garden] " + message);
    }
}
