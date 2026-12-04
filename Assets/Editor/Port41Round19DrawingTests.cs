using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using GameLevel;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using SceneCatalog = GameLevel.Scene.SceneManager;

public static class Port41Round19DrawingTests
{
    private const int Width = 2048;
    private const int Height = 1536;
    private static readonly Rect Safe = new Rect(58, 33, 1954, 1463);
    private static readonly MethodInfo Route = typeof(Mouse).GetMethod("RouteTouchSample", BindingFlags.Instance | BindingFlags.NonPublic);

    public static void Run()
    {
        var asset = Resources.Load<MaLiangMenu>("ui/prefabs/MaLiangMenu");
        if (asset == null) asset = Resources.Load<GameObject>("ui/prefabs/MaLiangMenu")?.GetComponent<MaLiangMenu>();
        Require(asset != null && asset.Surface != null && asset.parseButton != null &&
            asset.toolButtons.Length == 7 && asset.brushButtons.Length >= 3 && asset.colorButtons.Length >= 24,
            "the real drawing asset owns all seven tools, brush sizes, palette and submission");
        Require(asset.parseButton.onClick.GetPersistentEventCount() > 0 && asset.undoButton != null && asset.redoButton != null
            && asset.colorPicker != null && asset.colorPicker.hueStrip != null && asset.colorPicker.saturationValue != null,
            "the authored submission, drawing history and both color picker views are wired");
        var level = new MaLiangLevelData();
        Require(level.LevelNumber == 197 && level.PreselectCards.SequenceEqual(new[] { (MixData.PlantType)12 })
            && Enum.GetValues(typeof(MaLiangLevelData.MaLiangMode)).Length == 3,
            "Challenge 197 defines Standard, Abstract and Custom");
        Debug.Log("[E22 DRAWING EDIT PASS] Challenge 197 and authored MaLiang controls.");
    }

    public static IEnumerator RunLive()
    {
        Require(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Metal, "drawing screenshots use the actual Metal renderer");
        MaLiangLocalRequest.WarmUpCoreML();
        using var viewport = IOSDisplayAdapter.UseEditorViewport(Safe, Width, Height);
        var camera = Camera.main;
        Require(camera != null, "drawing fixture starts from the normal world camera");
        var saved = (GameAPP.canvas, GameAPP.canvasUp, GameAPP.board, Board.Instance, GameAPP.theGameStatus,
            GameAPP.theBoardType, GameAPP.theBoardLevel, camera.targetTexture, camera.aspect, camera.rect,
            camera.transform.position, camera.orthographicSize);
        var root = new GameObject("E22 drawing fixture");
        var canvas = new GameObject("E22 drawing canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.transform.SetParent(root.transform, false);
        var layer = canvas.GetComponent<Canvas>();
        layer.renderMode = RenderMode.ScreenSpaceCamera;
        layer.worldCamera = camera;
        layer.planeDistance = 1;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0;
        var previousEvents = EventSystem.current;
        var events = root.AddComponent<EventSystem>();
        EventSystem.current = events;
        float savedTimeScale = Time.timeScale;
        var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        var snapshot = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        var level = new MaLiangLevelData();
        Board board = null;
        try
        {
            Require(target.Create(), "drawing capture target is available");
            camera.targetTexture = target;
            camera.aspect = Width / (float)Height;
            camera.rect = new Rect(0, 0, 1, 1);
            GameAPP.canvas = GameAPP.canvasUp = canvas;
            GameAPP.board = null;
            Board.Instance = null;
            GameAPP.theBoardType = GameAPP.theBoardLevel = -1;
            GameAPP.theGameStatus = 2;
            Require(SceneCatalog.TryCreateBoard(SceneType.Day, out board, out string error), "real lawn: " + error);
            GameAPP.theGameStatus = 3;
            GameObject hud = InitBoard.MountLevelHud(board, canvas.transform);
            Require(hud != null && hud.GetComponent<InGameUI>() != null, "drawing starts in the authored HUD");
            GameAPP.theGameStatus = 0;
            hud.GetComponent<InGameUIMgr>().ShowBattleHud();
            board.theSun = 10000;
            yield return null;

            level.OnAnimUIOver(board);
            var modes = root.GetComponentInChildren<MultipleChoiceMenu>();
            Require(modes != null && modes.OptionCount == 3, "mode picker presents all three choices");
            ClickChoice(modes, "标准模式");
            yield return null;
            var brush = hud.GetComponentsInChildren<SpecialCard>().Single(card => card.theSeedCost == 100);
            Require(!hud.GetComponentsInChildren<EvolutionEntryButton>().Any(button => button.name == "神笔马良"),
                "Standard uses the authored brush rather than an extra HUD opener");
            brush.ClickedEvent();
            var menu = root.GetComponentInChildren<MaLiangMenu>();
            Require(menu != null && UIModalInput.BlocksWorldInput, "real HUD trigger opens the modal drawing canvas");
            yield return null;
            Canvas.ForceUpdateCanvases();

            menu.parseButton.onClick.Invoke();
            Require(menu.Result?.appearance.valid == false, "empty submission is rejected in the actual drawing UI");
            CheckControl(menu.parseButton, camera);
            foreach (var button in menu.toolButtons) CheckControl(button, camera);
            menu.colorPicker.Pick(new Vector2(0, .29f), true);
            menu.colorPicker.Pick(new Vector2(.7f, .8f), false);
            Require(menu.colorPicker.SelectedColor.g > menu.colorPicker.SelectedColor.r
                && ((Color)menu.Surface.Drawing.Color).g > ((Color)menu.Surface.Drawing.Color).r,
                "HSV selection reaches the real drawing ink");

            menu.SetBrush(10);
            Stroke(menu, events, new Vector2(.49f, .58f), new Vector2(.49f, .40f), new Vector2(.48f, .22f));
            menu.SetBrush(14);
            Stroke(menu, events, new Vector2(.30f, .25f), new Vector2(.48f, .22f), new Vector2(.66f, .25f));
            menu.SetBrush(11);
            Stroke(menu, events, new Vector2(.34f, .70f), new Vector2(.24f, .66f), new Vector2(.34f, .60f));
            menu.SetBrush(24);
            Stroke(menu, events, new Vector2(.44f, .64f), new Vector2(.49f, .68f), new Vector2(.54f, .64f),
                new Vector2(.49f, .60f), new Vector2(.49f, .64f));
            menu.SetBrush(18);
            Stroke(menu, events, new Vector2(.55f, .62f), new Vector2(.70f, .62f));
            menu.colorPicker.Pick(new Vector2(0, .29f), true);
            menu.colorPicker.Pick(new Vector2(.15f, .15f), false);
            menu.SetBrush(9);
            Stroke(menu, events, new Vector2(.70f, .66f), new Vector2(.71f, .58f));
            menu.SetBrush(5);
            Stroke(menu, events, new Vector2(.52f, .70f), new Vector2(.53f, .67f));
            Require(menu.Surface.Drawing.Sample(new Vector2(.49f, .64f) * 255f).a > 0,
                "real finger stroke is continuous through the authored canvas");
            Capture(camera, target, snapshot, "maliang-drawn.png");

            menu.parseButton.onClick.Invoke();
            var choices = root.GetComponentInChildren<MultipleChoiceMenu>();
            Require(choices != null && choices.OptionCount == 3 && !menu.gameObject.activeSelf,
                "free drawing presents three actual modal choices and isolates the canvas");
            yield return null;
            Capture(camera, target, snapshot, "maliang-candidates.png");
            var selected = choices.windowOptionPairs.First().Value.title;
            ClickChoice(choices, selected);
            yield return null;
            Require(hud.activeSelf && board.theSun == 9900, "candidate click commits exactly one drawing charge");
            var previousDrops = board.GetComponentsInChildren<DroppedCard>();
            Require(previousDrops.Length == 1 && previousDrops[0].theSeedCost == 0
                && brush.CD < brush.fullCD && GameAPP.theGameStatus == 0 && Time.timeScale > 0,
                "the confirmed brush creates a free lawn drop and resumes the battle");

            // Targeted evaluation uses the real Parse button and a separate one-use drop.
            brush.CD = brush.fullCD;
            brush.ClickedEvent();
            menu = root.GetComponentInChildren<MaLiangMenu>();
            Require(menu != null, "a second drawing opens after modal release");
            menu.TargetPlantType = (MixData.PlantType)0;
            Canvas.ForceUpdateCanvases();
            LoadPeashooterSketch(menu);
            MaLiangRecognitionResult targeted = null;
            menu.OnParsed += result => targeted = result;
            menu.parseButton.onClick.Invoke();
            yield return null;
            var newPackets = board.GetComponentsInChildren<DroppedCard>()
                .Where(card => !previousDrops.Contains(card)).ToArray();
            Require(newPackets.Length == 1, "the targeted draw grants exactly one additional one-use lawn card");
            var packet = newPackets[0];
            Require(packet.theSeedType == 0 && packet.plantAction != null && targeted?.appearance.valid == true && !targeted.isZombie,
                "targeted drawing adds a usable real seed packet with appearance bonuses");
            var baseline = board.createPlant.SetPlant(1, 2, 0, isFreeSet: true)?.GetComponent<Plant>();
            Require(baseline != null, "real baseline plant for stat comparison");
            var mouse = board.GetComponent<Mouse>();
            mouse.ClickOnCard(packet);
            var cell = board.SceneLayout.CellToWorld(2, 2);
            var point = (Vector2)camera.WorldToScreenPoint(cell);
            Press(mouse, point, TouchPhase.Began);
            Press(mouse, point, TouchPhase.Ended);
            var planted = Lawnf.GetPlants(0, board).FirstOrDefault(plant => plant.thePlantColumn == 2 && plant.thePlantRow == 2);
            Require(planted != null && planted.thePlantMaxHealth == baseline.thePlantMaxHealth
                && planted.thePlantSpeed > 0f && (packet == null || !packet.isActiveAndEnabled),
                "the actual lawn-touch placement preserves functional health and speed and consumes the drop");

            // Custom drawings are keyed by species. Keep both real Peashooters
            // and plant a distinct target so the HUD must genuinely offer a choice.
            var sunflower = board.createPlant.SetPlant(3, 2, (int)MixData.PlantType.SunFlower, isFreeSet: true)
                ?.GetComponent<Plant>();
            Require(sunflower != null, "real Sunflower is the alternative Custom drawing target");
            level.OnAnimUIOver(board);
            modes = root.GetComponentInChildren<MultipleChoiceMenu>();
            ClickChoice(modes, "定制模式");
            yield return null;
            var customUi = root.GetComponentsInChildren<UIButton>().SingleOrDefault(button => button.name == "绘制贴图");
            if (customUi != null) customUi.Confirm();
            else root.GetComponentsInChildren<Button>().Single(button => button.name == "绘制贴图").onClick.Invoke();
            var picker = root.GetComponentInChildren<MultipleChoiceMenu>();
            Require(picker != null && picker.OptionCount == 2 &&
                picker.windowOptionPairs.Values.Select(option => option.thePlantType).ToHashSet()
                    .SetEquals(new[] { MixData.PlantType.Peashooter, MixData.PlantType.SunFlower }),
                "Custom HUD offers both real planted species once even when two Peashooters are on the board");
            picker.windowOptionPairs.Single(item => item.Value.thePlantType == MixData.PlantType.Peashooter)
                .Key.clickEvent.Invoke();
            menu = root.GetComponentInChildren<MaLiangMenu>();
            Require(menu != null && !menu.DrawingOnly && menu.TargetPlantType == (MixData.PlantType)0,
                "iPad Custom workflow opens targeted sprite replacement");
            yield return null;
            Canvas.ForceUpdateCanvases();
            LoadPeashooterSketch(menu);
            menu.parseButton.onClick.Invoke();
            yield return null;
            var replacement = baseline.transform.Find("MaLiang sprite")?.GetComponent<SpriteRenderer>();
            Require(replacement != null && replacement.sprite != null && replacement.sprite.texture != null,
                "custom touch submission displays the replacement after the drawing canvas is destroyed");
            Require(planted.transform.Find("MaLiang sprite")?.GetComponent<SpriteRenderer>()?.sprite == replacement.sprite
                && sunflower.transform.Find("MaLiang sprite") == null,
                "both Peashooters share the saved species drawing while Sunflower remains unchanged");
            Debug.Log("[E22 DRAWING LIVE PASS] Authored touch drawing, HSV, three candidate options, targeted packet placement and Custom HUD replacement.");
        }
        finally
        {
            level.Dispose();
            Time.timeScale = savedTimeScale;
            if (board != null) Object.DestroyImmediate(board.gameObject);
            Object.DestroyImmediate(root);
            if (previousEvents != null) EventSystem.current = previousEvents;
            (GameAPP.canvas, GameAPP.canvasUp, GameAPP.board, Board.Instance, GameAPP.theGameStatus,
                GameAPP.theBoardType, GameAPP.theBoardLevel, camera.targetTexture, camera.aspect, camera.rect,
                camera.transform.position, camera.orthographicSize) = saved;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(snapshot);
        }
    }

    private static void LoadPeashooterSketch(MaLiangMenu menu)
    {
        var source = Port41Round21RecognitionTests.DrawPea();
        var texture = menu.Surface.Drawing.Texture;
        var pixels = new Color32[source.Length];
        for (int y = 0; y < texture.height; y++)
            Array.Copy(source, y * texture.width, pixels, (texture.height - y - 1) * texture.width, texture.width);
        texture.SetPixels32(pixels);
        texture.Apply();
    }

    private static void CheckControl(Button button, Camera camera)
    {
        var graphic = button.targetGraphic;
        var rect = graphic.rectTransform;
        var point = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
        Require(graphic.isActiveAndEnabled && graphic.raycastTarget && Safe.Contains(point),
            $"authored control {button.name} is visible inside the asymmetric iPad safe area, at {point}");
    }

    private static void Stroke(MaLiangMenu menu, EventSystem events, params Vector2[] points)
    {
        var surface = menu.Surface;
        var rect = (RectTransform)surface.transform;
        var raycaster = surface.GetComponentInParent<GraphicRaycaster>();
        var camera = raycaster.eventCamera;
        var data = new PointerEventData(events)
        {
            button = PointerEventData.InputButton.Left, pointerId = 17,
            pointerPressRaycast = new RaycastResult { module = raycaster, gameObject = surface.gameObject }
        };
        for (int i = 0; i < points.Length; i++)
        {
            Vector2 local = rect.rect.min + Vector2.Scale(rect.rect.size, points[i]);
            data.position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(local));
            if (i == 0) surface.OnPointerDown(data);
            else surface.OnDrag(data);
        }
        surface.OnPointerUp(data);
    }

    private static void ClickChoice(MultipleChoiceMenu menu, string title)
    {
        Require(menu != null, "the authored multiple-choice overlay is active");
        var window = menu.windowOptionPairs.SingleOrDefault(pair => pair.Value.title == title).Key;
        Require(window != null && UIModalInput.CanReceive(window), "modal choice is selectable: " + title);
        window.clickEvent.Invoke();
    }

    private static void Press(Mouse mouse, Vector2 point, TouchPhase phase)
    {
        Route.Invoke(mouse, new object[] { 49, phase, point, 1, Time.unscaledTime });
    }

    private static void Capture(Camera camera, RenderTexture target, Texture2D pixels, string name)
    {
        string folder = Port41Round19Tests.CaptureDirectory;
        Directory.CreateDirectory(folder);
        var previous = RenderTexture.active;
        try
        {
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
            pixels.Apply(false);
            File.WriteAllBytes(Path.Combine(folder, name), pixels.EncodeToPNG());
        }
        finally { RenderTexture.active = previous; }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("[E22 DRAWING] " + message);
    }
}
