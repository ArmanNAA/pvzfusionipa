using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameLevel;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;
using UnityTouch = UnityEngine.Touch;

public static class Port41Round20RealTouchTests
{
    public const string ScenePath = "Assets/Scenes/level0.unity";
    private const int Width = 2048;
    private const int Height = 1536;
    private static readonly Rect Safe = new Rect(42, 30, 1972, 1476);
    private static readonly Vector2 FingerRoll = new Vector2(0, 20);
    private const int Selecting = (int)GameAPP.GameStatus.Selecting;
    private const int Playing = (int)GameAPP.GameStatus.InGame;

    public static void Run()
    {
        Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null, "E23 the shipped launch scene exists.");
        Require(RetinaPointerInput.DragThresholdForDpi(264f) == 37 && RetinaPointerInput.DragThresholdForDpi(0) >= 28,
            "E23 Retina has a 37 pixel drag threshold and unknown DPI has a mobile fallback.");
        var items = Resources.LoadAll<GameObject>("ui/cards/prefab/specialcard");
        Require(items.Length == 19 && items.All(asset => asset.TryGetComponent<SpecialCard>(out var card)
            && Enum.TryParse<FunctionCardType>(asset.name, true, out var named) && named == card.theCardType),
            "E23 every authored special card serializes the type identified by its filename.");
        var info = SpecialCard.GetCard(FunctionCardType.InfoCard);
        Require(info != null && info.theCardType == FunctionCardType.InfoCard && info.transform.childCount >= 4,
            "E23 the real InfoCard is available for the four brushes.");
        Object.DestroyImmediate(info.gameObject);

        var bare = new GameObject("E23 generated card", typeof(RectTransform), typeof(Image), typeof(CardUI));
        try
        {
            var card = bare.GetComponent<CardUI>();
            var graphic = bare.GetComponent<Image>();
            graphic.raycastPadding = Vector4.one * -24f;
            UISafeAreaAdapter.EnsureTouchTarget(graphic);
            Require(graphic.raycastPadding == Vector4.zero, "E23 even a generated packet retains its own hit bounds.");
            card.PickUp();
            Require(card.isPickUp, "E23 a generated card without children still picks up.");
            card.PutDown();
            Require(!card.isPickUp, "E23 a generated card without children still puts down.");
        }
        finally { Object.DestroyImmediate(bare); }
        Debug.Log("[E23 PASS] Launch scene, Retina threshold, 19 authored special types, and generated card child safety.");
    }

    public static IEnumerator RunLive() => Flatten(VerifyRealScene(false));

    internal static IEnumerator RunLetterbox() => Flatten(VerifyRealScene(true));

    private static IEnumerator VerifyRealScene(bool letterbox)
    {
        Require(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Metal, "E23 screenshots require Metal.");
        Require(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == ScenePath,
            "E23 actually opens Assets/Scenes/level0.unity.");
        yield return WaitFor(() => Active<MainMenu>() != null, "the launch scene GameAPP starts the title");
        var eventSystem = EventSystem.current;
        var module = eventSystem.GetComponent<StandaloneInputModule>();
        var camera = Camera.main;
        foreach (var host in new[] { GameAPP.canvas, GameAPP.canvasUp })
        {
            var canvas = host.GetComponent<Canvas>();
            Require(canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera == camera
                && host.TryGetComponent<GraphicRaycaster>(out _), "E23 uses both scene camera canvases and real raycasters.");
        }
        Require(module != null && module.isActiveAndEnabled && camera != null, "E23 the native scene input module is active.");
        var input = eventSystem.gameObject.AddComponent<Port41Round20TouchInput>();
        var previousInput = module.inputOverride;
        bool previousFocus = eventSystem.isFocused;
        var previousTarget = camera.targetTexture;
        float previousAspect = camera.aspect;
        var previousRect = camera.rect;
        Rect safe = letterbox ? new Rect(0, 30, Width, Height - 60) : Safe;
        using var viewport = IOSDisplayAdapter.UseEditorViewport(safe, Width, Height, dpi: 264f, letterbox: letterbox);
        var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { name = "E23 launch scene Retina capture" };
        var pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        try
        {
            Require(target.Create(), "E23 allocates an actual 2048 by 1536 camera buffer.");
            camera.targetTexture = target;
            camera.aspect = Width / (float)Height;
            camera.rect = new Rect(0, 0, 1, 1);
            module.inputOverride = input;
            // A batch editor window cannot receive OS foreground focus. Give the actual
            // scene EventSystem the same notification it receives on an unlocked iPad.
            eventSystem.SendMessage("OnApplicationFocus", true);
            yield return null;
            yield return null;
            Require(camera.pixelWidth == Width && camera.pixelHeight == (letterbox ? 1152 : Height) && eventSystem.pixelDragThreshold == 37,
                $"E23 real camera/input are Retina ({camera.pixelWidth}×{camera.pixelHeight}, drag={eventSystem.pixelDragThreshold}).");
            Debug.Log("[E23 REAL SCENE] level0.unity, 2048×1536 camera canvases, 264 DPI, StandaloneInputModule touch feed.");

            if (letterbox) yield return Port41Round21VisionLetterboxTests.VerifyDisplays(camera, target, pixels);
            var campaigns = Port41Round4PlayRunner.RunSuites(letterbox ? 21 : 20,
                ("Classic Adventure", Flatten(Adventure(input, camera, target, pixels))),
                ("Challenge 197 MaLiang", Flatten(MaLiang(input, camera, target, pixels))));
            if (Port41Round22ModeTests.Running)
            {
                yield return Port41Round4PlayRunner.RunSuites(22,
                    ("Classic Adventure and MaLiang", Flatten(campaigns)),
                    ("Letterboxed Abyss and AutoChess", Flatten(Port41Round21VisionLetterboxTests.VerifySecondaryModes(camera, target, pixels))),
                    ("Wide-map camera and input", Flatten(Port41Round21WideMapTests.RunLive(camera))),
                    ("Visual row targets and battle framing", Flatten(Port41Round22BBoardTests.RunLive(camera, input,
                        file => Capture(camera, target, pixels, file.EndsWith(".png", StringComparison.Ordinal) ? file : file + ".png")))),
                    ("Operational and arcade sweep", Flatten(Port41Round22ModeTests.Sweep(camera, target, pixels))));
            }
            else
            {
                yield return campaigns;
                if (letterbox)
                {
                    yield return Port41Round21VisionLetterboxTests.VerifySecondaryModes(camera, target, pixels);
                    yield return Port41Round21WideMapTests.RunLive(camera);
                }
            }
        }
        finally
        {
            module.inputOverride = previousInput;
            eventSystem.SendMessage("OnApplicationFocus", previousFocus);
            Object.DestroyImmediate(input);
            camera.targetTexture = previousTarget;
            if (letterbox && GameAPP.gameAPP.GetComponent<IOSDisplayAdapter>().ClearCamera is Camera clear
                && clear.targetTexture == target) clear.targetTexture = previousTarget;
            camera.aspect = previousAspect;
            camera.rect = previousRect;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(pixels);
        }
    }

    private static IEnumerator Adventure(Port41Round20TouchInput input, Camera camera, RenderTexture target, Texture2D pixels)
    {
        var menu = Active<MainMenu>();
        var entry = Named(menu, "AdvantureLevels");
        yield return WaitFor(() => Raycast(At(entry, camera)).FirstOrDefault().gameObject?.transform.IsChildOf(entry) == true,
            "the title's Adventure button is first in its camera raycast");
        Debug.Log($"[E23 INPUT] adventure entry at {At(entry, camera)}, ray={string.Join("/", Raycast(At(entry, camera)).Select(hit => hit.gameObject.name))}, focused={EventSystem.current.isFocused}, module={EventSystem.current.currentInputModule}.");
        yield return Tap(input, At(entry, camera));
        yield return WaitFor(() => GameAPP.canvas.GetComponentsInChildren<BaseMenu>().Any(item => item.name == "ClassicAdvantureMenu" && item.isActiveAndEnabled),
            "the title's Adventure button opens the 45-level Classic Adventure selector");
        var classicMenu = GameAPP.canvas.GetComponentsInChildren<BaseMenu>().Single(item => item.name == "ClassicAdvantureMenu" && item.isActiveAndEnabled);
        var classicLv1 = classicMenu.GetComponentsInChildren<Advanture_Btn>(true).Single(button => button.levelType == 0 && button.buttonNumber == 1);
        yield return Tap(input, At(classicLv1.transform, camera));
        yield return WaitFor(() => Board.Instance != null && GameAPP.theBoardType == (int)LevelType.Advanture,
            "selecting Lv1 in Classic Adventure selector launches Classic Adventure");
        // The 4.1 AdvantureMenu lists Starlight levels. The original Adventure
        // progression (type 0) has its own authored category in Challenge.
        bool prevAdv9 = GameAPP.advLevelCompleted[9];
        BaseMenu menuRoot = null;
        try
        {
            GameAPP.advLevelCompleted[9] = true;
            UIMgr.EnterMainMenu();
            yield return WaitFor(() => Active<MainMenu>() != null && Port41Round29MenuTests.TitleIsIdle(Active<MainMenu>()),
                "the restored title settles with Challenge unlocked");
            var challenge = Active<MainMenu>();
            yield return Tap(input, At(Named(challenge, "ChallengeLevels"), camera));
            yield return WaitFor(() => GameAPP.canvas.GetComponentsInChildren<BaseMenu>().Any(item => item.name == "ChallengeMenu"),
                "the real Challenge menu opens from the title");
            menuRoot = GameAPP.canvas.GetComponentsInChildren<BaseMenu>().SingleOrDefault(item => item.name == "ChallengeMenu");
            Require(menuRoot != null, "E23 the real Challenge menu owns the Classic Adventure levels.");
        }
        finally { GameAPP.advLevelCompleted[9] = prevAdv9; }
        var first = menuRoot.GetComponentsInChildren<Advanture_Btn>(true).Single(button => button.levelType == 0 && button.buttonNumber == 1);
        var classic = menuRoot.GetComponentsInChildren<FirstBtns>().Single(button =>
            button.pageToOpen != null && first.transform.IsChildOf(button.pageToOpen.transform));
        yield return Tap(input, At(classic.transform, camera));
        yield return Tap(input, At(first.transform, camera));
        yield return WaitFor(() => GameAPP.theGameStatus == Selecting, "Adventure 1 finishes the actual intro pan");
        Require(GameAPP.theBoardType == 0 && GameAPP.theBoardLevel == 1 && InitBoard.Instance != null,
            "E23 starts Adventure 1 through its normal scene route.");
        var hud = Active<InGameUIMgr>();
        yield return null;
        var seedLib = hud.GetComponentInChildren<SeedLibrary>(true);
        Require(seedLib != null && seedLib.cardPagesContainer != null
            && Named(hud, "SampleGridViewport") == null && seedLib.transform.Find("CardLibraryTabs") == null,
            "E23 the authored SeedLibrary renders natively without SampleGridViewport or surrogate tabs.");
        var cards = seedLib.cardPagesContainer.GetComponentsInChildren<CardUI>(true);
        Require(cards.Length >= 40 && cards.All(card => card.transform.childCount >= 4),
            $"E23 the main library has >= 40 authored packets with their child visuals; count={cards.Length}.");

        int audited = 0;
        var activeCards = cards.Where(card => card.gameObject.activeInHierarchy).ToArray();
        Require(activeCards.Length >= 40, $"E23 the active SeedLibrary page has >= 40 packets; active={activeCards.Length}.");
        foreach (var card in activeCards)
        {
            var center = At(card.transform, camera);
            RequireCardHit(card, center);
            audited++;
        }
        Require(audited == activeCards.Length, $"E23 every active packet center is uniquely reachable across the library page, {audited}/{activeCards.Length}.");
        if (IOSDisplayAdapter.UsesLetterbox)
        {
            var zombieInfo = Named(hud, "LookZombieInfo").GetComponent<Image>();
            Require(zombieInfo.sprite != null && zombieInfo.sprite.name.StartsWith("SeedChooser_Button2", StringComparison.Ordinal),
                $"E24 '查看关卡出怪' uses the wooden sprite ({zombieInfo.sprite?.name}).");
        }
        Capture(camera, target, pixels, "01-adventure-selection.png");

        var probe = activeCards.LastOrDefault(card => card.CanSelectFromLibrary && card.theSeedType > 1);
        Require(probe != null, "E23 a late authored SeedLibrary card is available for rolled selection.");
        yield return Tap(input, At(probe.transform, camera), RollWithin(probe.transform, camera));
        Require(hud.cardOnBank.Contains(probe.gameObject), "E23 a 20px tap selects a packet from the SeedLibrary.");
        yield return Tap(input, At(probe.transform, camera), RollWithin(probe.transform, camera));
        Require(!hud.cardOnBank.Contains(probe.gameObject), "E23 the same packet can be removed in selection.");

        var pea = cards.First(card => card.theSeedType == 0 && !card.isExtra);
        var sun = cards.First(card => card.theSeedType == 1 && !card.isExtra);
        yield return SelectLibraryCard(input, seedLib, pea, camera);
        yield return SelectLibraryCard(input, seedLib, sun, camera);
        Require(hud.cardOnBank[0] == pea.gameObject && hud.cardOnBank[1] == sun.gameObject,
            "E23 rolled SeedLibrary taps preserve the selected order.");
        for (int i = 0; i < 2; i++)
            RequireCardHit(hud.cardOnBank[i].GetComponent<CardUI>(), At(hud.cardOnBank[i].transform, camera));
        yield return StartBattle(input, hud, camera);
        var board = Board.Instance;
        var mouse = board.GetComponent<Mouse>();

        yield return Tap(input, At(pea.transform, camera), RollWithin(pea.transform, camera));
        Require(mouse.theCardOnMouse == pea && pea.isPickUp, "E23 a rolled battle tap holds the exact seed0 packet.");
        yield return Tap(input, At(sun.transform, camera), RollWithin(sun.transform, camera));
        Require(mouse.theCardOnMouse == sun && !pea.isPickUp, "E23 seed1 replaces the held seed0.");
        yield return Tap(input, At(sun.transform, camera), RollWithin(sun.transform, camera));
        Require(mouse.theCardOnMouse == null && mouse.theItemOnMouse == null && !sun.isPickUp,
            "E23 touching the same held card cancels it.");
        int before = board.theSun;
        yield return Tap(input, At(pea.transform, camera), RollWithin(pea.transform, camera));
        yield return Tap(input, Cell(camera, board, 2, 2));
        Require(AtCell(board, 2, 2, 0) != null && board.theSun == before - pea.theSeedCost
            && pea.CD < pea.fullCD && mouse.theItemOnMouse == null, "E23 tap-to-plant creates the pea, pays sun and starts its cooldown.");
        before = board.theSun;
        yield return Gesture(input, At(sun.transform, camera), Cell(camera, board, 3, 2), 10);
        Require(AtCell(board, 3, 2, 1) != null && board.theSun == before - sun.theSeedCost
            && sun.CD < sun.fullCD && mouse.theItemOnMouse == null, "E23 dragging seed1 creates the sunflower and commits its cost and cooldown.");
        if (IOSDisplayAdapter.UsesLetterbox)
            yield return VerifyLetterboxBattle(input, camera, board, pea, sun);
        Capture(camera, target, pixels, "02-adventure-planted.png");
        Debug.Log($"[E23 ADVENTURE PASS] {audited} exact library raycasts, rolled selection, scroll, switch/cancel, tap and drag planted on real level0.");
    }

    private static IEnumerator MaLiang(Port41Round20TouchInput input, Camera camera, RenderTexture target, Texture2D pixels)
    {
        bool deep = IOSDisplayAdapter.UsesLetterbox && Port41Round22ModeTests.Running;
        int[] costs = { 100, 300, 1000, 5000 };
        float[] cooldowns = { 3f, 7.5f, 30f, 50f };
        string[] labels = { "木头", "白银", "黄金", "钻石" };

        for (int mode = 0; mode < 2; mode++)
        {
            bool abstractMode = mode == 1;
            yield return EnterMaLiang(input, camera);
            var board = Board.Instance;
            var mouse = board.GetComponent<Mouse>();
            yield return PickChoice(input, Active<MultipleChoiceMenu>(), camera, abstractMode ? "抽象模式" : "标准模式");
            var hud = Active<InGameUIMgr>();
            Require(hud != null, "R22B picking the mode restores the actual HUD.");
            Require(GameAPP.theGameStatus == Playing && Time.timeScale > 0, "R22B brush gameplay starts unpaused.");
            var bank = hud.cardOnBank.Where(slot => slot != null).Select(slot => slot.GetComponent<CardUI>()).ToArray();
            var lily = bank.OfType<CardUI>().SingleOrDefault(c => !(c is SpecialCard) && c.theSeedType == 12);
            var brushes = bank.OfType<SpecialCard>().OrderBy(c => c.theSeedCost).ToArray();
            Require(bank.Length == 5 && lily != null && lily.theSeedCost == 25 && brushes.Length == 4
                && !hud.GetComponentsInChildren<UnityEngine.UI.Button>().Any(b => b.name == "神笔马良"),
                "R22B MaLiang starts with Lily Pad and its four brushes and no redundant HUD opener. "
                    + string.Join(", ", bank.Select(card => card == null ? "missing CardUI"
                        : $"{card.name}[seed={card.theSeedType},cost={card.theSeedCost},cd={card.CD},active={card.isActiveAndEnabled}]"))
                    + $"; redundant={hud.GetComponentsInChildren<Button>().Count(button => button.name == "神笔马良")}.");
            for (int i = 0; i < brushes.Length; i++)
            {
                var brush = brushes[i];
                Require(brush.theCardType == FunctionCardType.InfoCard && brush.theSeedCost == costs[i]
                    && Mathf.Approximately(brush.fullCD, cooldowns[i]) && Mathf.Approximately(brush.CD, cooldowns[i])
                    && brush.GetComponentsInChildren<TMPro.TMP_Text>(true).Any(t => t.text == labels[i] + "\n神笔"),
                    $"R22B {labels[i]} displays its authored name, cost and cooldown.");
                RequireCardHit(brush, At(brush.transform, camera));
            }
            float gameSpeed = Time.timeScale;
            if (!abstractMode)
            {
                Capture(camera, target, pixels, "03-maliang-paintbrushes.png");
                board.theSun = 99;
                var cheap = brushes[0];
                yield return Tap(input, At(cheap.transform, camera), RollWithin(cheap.transform, camera));
                Require(Active<MaLiangMenu>() == null && board.theSun == 99
                    && Mathf.Approximately(cheap.CD, cheap.fullCD) && GameAPP.theGameStatus == Playing,
                    "R22B an unaffordable brush neither opens a prompt nor starts a cooldown.");
                board.theSun = 5300;
                yield return null;
                foreach (var brush in brushes)
                {
                    yield return Tap(input, At(brush.transform, camera), RollWithin(brush.transform, camera));
                    var cancel = Active<MaLiangMenu>();
                    Require(cancel != null && Time.timeScale == 0f && GameAPP.theGameStatus == 1
                        && Mathf.Approximately(brush.CD, brush.fullCD), "R22B opening a brush pauses without committing its cooldown.");
                    var close = Named(cancel, "关闭");
                    yield return Tap(input, At(close, camera), RollWithin(close, camera));
                    Require(Active<MaLiangMenu>() == null && board.theSun == 5300 && Mathf.Approximately(brush.CD, brush.fullCD)
                        && Mathf.Approximately(Time.timeScale, gameSpeed) && GameAPP.theGameStatus == Playing,
                        "R22B brush cancellation restores timing, sun and cooldown.");
                }
                yield return Tap(input, At(lily.transform, camera), RollWithin(lily.transform, camera));
                yield return Tap(input, Cell(camera, board, 4, 2));
                Require(AtCell(board, 4, 2, 12) != null, "R22B the preselected Lily Pad actually plants on the pool.");
            }
            else board.theSun = 1000;

            for (int kind = 0; kind < (abstractMode && deep ? 2 : 1); kind++)
            {
                bool sunflower = kind == 1;
                int wanted = sunflower ? 1 : 0;
                var brush = brushes[kind];
                int before = board.theSun;
                long rss = Port41Round22CoreMLTests.ResidentBytes();
                yield return Tap(input, At(brush.transform, camera), RollWithin(brush.transform, camera));
                var drawing = Active<MaLiangMenu>();
                Require(drawing != null && UIModalInput.BlocksWorldInput && mouse.theItemOnMouse == null
                    && Time.timeScale == 0f && GameAPP.theGameStatus == 1, "R22B a rolled brush touch opens and pauses the real drawing canvas.");
                if (IOSDisplayAdapter.UsesLetterbox)
                    Require(drawing.GetComponentInParent<Canvas>().rootCanvas.sortingLayerName == "UI",
                        "E24 the drawing tools render above the lawn sprites.");
                if (deep && !abstractMode)
                {
                    Require(drawing.colorButtons?.Length == 24, "E25 the drawing menu has 24 palette swatches.");
                    foreach (var swatch in drawing.colorButtons)
                    {
                        var graphic = swatch.targetGraphic;
                        Vector2 point = At(graphic.transform, camera);
                        var hit = Raycast(point).FirstOrDefault();
                        Require(hit.gameObject != null && hit.gameObject.GetComponentInParent<Button>() == swatch,
                            $"E25 {swatch.name} owns its center.");
                        yield return Tap(input, point, RollWithin(graphic.transform, camera));
                        Require(drawing.Surface.Drawing.Color.Equals((Color32)graphic.color), $"E25 {swatch.name} sets the brush color.");
                    }
                    yield return Port41Round22CoreMLTests.ProbeScene(board, drawing,
                        () => Tap(input, At(drawing.parseButton.transform, camera), RollWithin(drawing.parseButton.transform, camera)), rss);
                }
                if (sunflower) SetSketchPixels(drawing, Port41Round21RecognitionTests.DrawSunflower());
                else yield return DrawSketch(input, drawing, camera);
                if (!abstractMode) Capture(camera, target, pixels, "04-maliang-drawing.png");
                yield return Tap(input, At(drawing.parseButton.transform, camera), RollWithin(drawing.parseButton.transform, camera));
                var chooser = Active<MultipleChoiceMenu>();
                var result = drawing.Result;
                Require(result?.appearance.valid == true && chooser != null && chooser.OptionCount == 3
                    && board.theSun == before && Mathf.Approximately(brush.CD, brush.fullCD),
                    "R22B Parse shows three choices before paying sun or beginning cooldown.");
                if (IOSDisplayAdapter.UsesLetterbox)
                    Require(drawing.LastDetectionUsedVision, "E24 Level 197 uses Apple Vision/CoreML and hybrid scoring.");
                if (deep && !sunflower) Port41Round22CoreMLTests.VerifyLiveRecognition(drawing, result);
                if (deep && sunflower) Require(drawing.LastDetectionUsedCoreML, "R22B the Sunflower drawing uses CoreML.");
                var candidate = result.GetTopCandidates(3).FirstOrDefault(match => !match.isZombie && match.type == wanted);
                Require(candidate != null && !string.IsNullOrEmpty(candidate.name), $"R22B plant {wanted} appears among the actual candidates.");
                yield return WaitFor(() => OptionsSettled(chooser), "the candidate card flip settles");
                if (!abstractMode) Capture(camera, target, pixels, "05-maliang-candidates.png");
                yield return PickChoice(input, chooser, camera, candidate.name);
                var drop = board.GetComponentsInChildren<DroppedCard>().SingleOrDefault(card => card.theSeedType == wanted);
                Require(drop != null && drop.theSeedCost == 0 && drop.plantAction != null
                    && hud.cardOnBank.Count(slot => slot != null) == 5 && board.theSun == before - brush.theSeedCost
                    && brush.CD < brush.fullCD && GameAPP.theGameStatus == Playing && Mathf.Approximately(Time.timeScale, gameSpeed),
                    "R22B an accepted drawing commits the brush once and drops a free single-use seed beside the lawn.");
                yield return null;
                var collider = drop.GetComponent<Collider2D>();
                Vector2 pickup = camera.WorldToScreenPoint(collider != null ? collider.bounds.center : drop.transform.position);
                yield return Tap(input, pickup);
                Require(mouse.theCardOnMouse == drop, "R22B a real lawn tap picks up the dropped seed.");
                int column = sunflower ? 5 : 4;
                yield return Tap(input, Cell(camera, board, column, 1));
                var planted = AtCell(board, column, 1, wanted);
                Require(planted != null && planted.thePlantSpeed > 0 && planted.thePlantHealth > 1
                    && mouse.theItemOnMouse == null && (drop == null || !drop.isActiveAndEnabled),
                    "R22B the drawn plant is healthy, can act and consumes the one-time seed.");
                var overlay = planted.transform.Find("MaLiang sprite")?.GetComponent<SpriteRenderer>();
                Require((overlay?.sprite != null) == abstractMode && AlwaysAnimated(planted),
                    "R22B only Abstract swaps visuals and the drawn plant animator stays active.");
                if (abstractMode)
                    Require(overlay.enabled && !overlay.forceRenderingOff && overlay.bounds.size.y > .5f,
                        "R22B the replacement draws at a visible world scale despite the prefab's small transform.");
                if (deep)
                    yield return VerifyDrawnPlantActs(board, planted, sunflower);
                if (!abstractMode) Capture(camera, target, pixels, "06-maliang-recognition-planted.png");
                if (deep && abstractMode) Capture(camera, target, pixels, sunflower ? "22b-abstract-sunflower.png" : "22b-abstract-peashooter.png");
            }

            if (deep && abstractMode)
                yield return VerifyZombieReward(input, camera, board, brushes[0]);
        }

        yield return EnterMaLiang(input, camera);
        var customBoard = Board.Instance;
        yield return PickChoice(input, Active<MultipleChoiceMenu>(), camera, "定制模式");
        var customHud = Active<InGameUIMgr>();
        Require(customHud != null, "R22B choosing Custom restores the actual HUD.");
        var presents = customHud.cardOnBank.Where(slot => slot != null).Select(slot => slot.GetComponent<CardUI>()).ToArray();
        Require(presents.Length == 14 && presents.All(c => c != null && c.theSeedType == 256),
            "R22B Custom clears the previous bank and supplies fourteen actual Present cards.");
        customBoard.theSun = 1000;
        customBoard.theMoney = 100;
        yield return null;
        var present = presents[0];
        yield return Tap(input, At(present.transform, camera), RollWithin(present.transform, camera));
        yield return Tap(input, Cell(camera, customBoard, 3, 1));
        Plant customPlant = null;
        yield return WaitFor(() =>
        {
            customPlant = Lawnf.GetPlants(-1, customBoard, alloc: true).FirstOrDefault(plant =>
                plant != null && plant.thePlantColumn == 3 && plant.thePlantRow == 1 && plant.thePlantType != 256);
            return customPlant != null;
        }, "the touch-planted Present opens into an actual random plant");
        float limitedSpeed = customPlant.thePlantSpeed;
        Require(limitedSpeed > 0 && limitedSpeed <= .025f && AlwaysAnimated(customPlant)
            && Mathf.Approximately(customPlant.GetDamageMultiplier(), .01f)
            && customPlant.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled && r.forceRenderingOff),
            "R22B the undrawn gift plant is visually hidden and slowed to 1% without disabling animation.");
        var custom = Named(customHud, "绘制贴图");
        Require(custom != null && custom.gameObject.activeInHierarchy, "R22B the Custom HUD exposes the touch trigger.");
        var targetType = (MixData.PlantType)customPlant.thePlantType;
        Vector2 drawingButtonPoint = At(custom, camera);
        var drawingButtonHit = Raycast(drawingButtonPoint).FirstOrDefault().gameObject;
        Require(Active<InGameUI>().MoneyBank.activeInHierarchy && drawingButtonHit != null
            && drawingButtonHit.transform.IsChildOf(custom),
            $"R22B the drawing button owns its center while the wallet is visible (hit={drawingButtonHit?.name}).");
        yield return Tap(input, drawingButtonPoint, RollWithin(custom, camera));
        // Gifts may create more than one distinct plant. In that case the
        // drawing button shows the real type picker before targeted scoring.
        if (Active<MaLiangMenu>() == null && Active<MultipleChoiceMenu>() is MultipleChoiceMenu targets)
            yield return PickChoice(input, targets, camera, AlmanacMgr.GetPlantName((int)targetType));
        var customDrawing = Active<MaLiangMenu>();
        Require(customDrawing != null && !customDrawing.DrawingOnly && customDrawing.TargetPlantType == targetType
            && Time.timeScale == 0f,
            $"R22B Custom opens actual targeted scoring for {targetType} (active={customDrawing != null}, "
            + $"target={customDrawing?.TargetPlantType}, timeScale={Time.timeScale}, hit={drawingButtonHit?.name}, "
            + $"modal={UIModalInput.BlocksWorldInput}, plantInGrid={AtCell(customBoard, 3, 1, (int)targetType) != null}).");
        yield return DrawSketch(input, customDrawing, camera);
        MaLiangRecognitionResult targetedResult = null;
        bool usedCoreML = false;
        customDrawing.OnParsed += result =>
        {
            targetedResult = result;
            usedCoreML = customDrawing.LastDetectionUsedCoreML;
        };
        yield return Tap(input, At(customDrawing.parseButton.transform, camera), RollWithin(customDrawing.parseButton.transform, camera));
        if (deep) Port41Round22CoreMLTests.VerifyTarget(targetedResult, usedCoreML, targetType);
        Require(customPlant.transform.Find("MaLiang sprite")?.GetComponent<SpriteRenderer>()?.sprite != null
            && customPlant.thePlantSpeed > limitedSpeed && customPlant.GetDamageMultiplier() > .01f
            && AlwaysAnimated(customPlant) && GameAPP.theGameStatus == Playing
            && Time.timeScale > 0f, "R22B targeted submission replaces the drawing and restores usable stats and battle timing.");
        if (deep) yield return new WaitForSecondsRealtime(.75f); // Let the gift effect clear before the visual proof.
        Capture(camera, target, pixels, "07-maliang-custom-plant.png");
        Debug.Log("[E23 MALIANG PASS] Real Challenge 197 modes, four brushes, accepted and cancelled drawings, one-time lawn cards and targeted Custom replacement.");
        if (deep) Debug.Log("[E25 R22B MALIANG PASS] Standard and Abstract Peashooter fire, Abstract Sunflower produces sun, and Custom Present scoring works.");
    }

    private static IEnumerator VerifyZombieReward(Port41Round20TouchInput input, Camera camera, Board board, SpecialCard brush)
    {
        yield return WaitFor(() => brush.CD >= brush.fullCD, "the wooden brush recharges with battle time");
        yield return Tap(input, At(brush.transform, camera), RollWithin(brush.transform, camera));
        var drawing = Active<MaLiangMenu>();
        Require(drawing != null, "R22B the recharged brush opens for a zombie drawing.");
        SetSketchPixels(drawing, Port41Round21RecognitionTests.DrawConeZombie());
        yield return Tap(input, At(drawing.parseButton.transform, camera), RollWithin(drawing.parseButton.transform, camera));
        var result = drawing.Result;
        var cone = result?.GetTopCandidates(3).FirstOrDefault(candidate =>
            candidate.isZombie && candidate.zombieType == ZombieType.ConeZombie);
        Require(drawing.LastDetectionUsedCoreML && cone != null,
            "R22B the hybrid pipeline also offers the indexed cone zombie.");
        yield return PickChoice(input, Active<MultipleChoiceMenu>(), camera, cone.name);
        var reward = board.GetComponentsInChildren<IZECard>().SingleOrDefault(card => card.isMindControlled);
        Require(reward != null && reward.theZombieType == (int)ZombieType.ConeZombie && reward.theZombieCost == 0,
            "R22B the selected cone is a free mind-control world pickup.");
        var hit = reward.GetComponent<Collider2D>();
        yield return Tap(input, camera.WorldToScreenPoint(hit != null ? hit.bounds.center : reward.transform.position));
        Require(board.GetComponent<Mouse>().theIZECardOnMouse == reward, "R22B real touch acquires the zombie reward.");
        yield return Tap(input, Cell(camera, board, 2, 4));
        var zombie = board.zombieArray.Where(node => node != null).Select(node => node.GetComponent<Zombie>())
            .SingleOrDefault(unit => unit != null && unit.isMindControlled && unit.theZombieType == (int)ZombieType.ConeZombie);
        Require(zombie != null && zombie.transform.Find("MaLiang sprite") != null
            && (reward == null || !reward.isActiveAndEnabled),
            "R22B the free placement consumes its zombie card and applies the Abstract drawing.");
        Debug.Log("[E25B ZOMBIE LIVE PASS] Indexed cone selected and placed by touch as a one-time Abstract reward.");
    }

    private static void SetSketchPixels(MaLiangMenu drawing, Color32[] topDown)
    {
        var texture = drawing.Surface.Drawing.Texture;
        int side = texture.width;
        var bottomUp = new Color32[topDown.Length];
        Color32 paper = topDown[0];
        for (int y = 0; y < texture.height; y++)
        for (int x = 0; x < side; x++)
        {
            Color32 ink = topDown[y * side + x];
            bottomUp[(texture.height - y - 1) * side + x] = ink.Equals(paper) ? default : ink;
        }
        texture.SetPixels32(bottomUp);
        texture.Apply();
    }

    private static bool AlwaysAnimated(Plant plant)
    {
        var animators = plant.GetComponentsInChildren<Animator>(true);
        return animators.Length > 0 && animators.All(anim => anim.cullingMode == AnimatorCullingMode.AlwaysAnimate);
    }

    private static IEnumerator VerifyDrawnPlantActs(Board board, Plant plant, bool sunflower)
    {
        if (sunflower)
        {
            var existingCoins = new HashSet<GameObject>(board.coinArray.Where(coin => coin != null));
            plant.thePlantProduceCountDown = 0f;
            yield return WaitFor(() => board.coinArray.Any(coin => coin != null && !existingCoins.Contains(coin)
                && coin.TryGetComponent<Coin>(out var sun) && sun.theCoinType == 0
                && Mathf.Abs(coin.transform.position.x - plant.transform.position.x) < .4f),
                "the living drawn Sunflower produces a real sun coin in its column");
            yield break;
        }
        var target = board.createZombie.SetZombie(0, plant.thePlantRow, (int)ZombieType.NormalZombie, 5f);
        Require(target != null, "R22B a target stands in the drawn Peashooter's row.");
        plant.thePlantAttackCountDown = 0f;
        yield return WaitFor(() => board.bulletArray.Any(bullet => bullet != null && bullet.theBulletDamage > 0),
            "the drawn Peashooter's actual Animator shoots a damaging bullet");
    }

    private static IEnumerator EnterMaLiang(Port41Round20TouchInput input, Camera camera)
    {
        bool prevAdv45 = GameAPP.advLevelCompleted[45];
        try
        {
            GameAPP.advLevelCompleted[45] = true;
            UIMgr.EnterMainMenu();
            yield return WaitFor(() => Active<MainMenu>() != null && Port41Round29MenuTests.TitleIsIdle(Active<MainMenu>()),
                "the restored title settles before touching HotLevel");
            if (IOSDisplayAdapter.UsesLetterbox && Port41Round22ModeTests.Running)
                Port41Round22CoreMLTests.RequireUnloaded("after returning to the real MainMenu");
            yield return Tap(input, At(Named(Active<MainMenu>(), "HotLevel"), camera));
            yield return WaitFor(() => GameAPP.canvas.GetComponentsInChildren<BaseMenu>().Any(menu => menu.name == "HotLevelMenu"),
                "the real HotLevelMenu opens from the title");
        }
        finally { GameAPP.advLevelCompleted[45] = prevAdv45; }
        var hot = GameAPP.canvas.GetComponentsInChildren<BaseMenu>().Single(menu => menu.name == "HotLevelMenu");
        var maLiangBtn = hot.GetComponentsInChildren<Advanture_Btn>(true)
            .Single(btn => btn.levelType == (int)LevelType.Challenge && btn.buttonNumber == 197);
        yield return Tap(input, At(maLiangBtn.transform, camera), FingerRoll);
        yield return WaitFor(() => Active<MultipleChoiceMenu>() != null,
            "Challenge 197 completes the intro and opens its mode choice without seed selection");
        Require(GameAPP.theBoardType == (int)LevelType.Challenge && GameAPP.theBoardLevel == 197
            && LevelManager.TryGetLevelData(out var level) && level is MaLiangLevelData
            && level.PreselectCards.SequenceEqual(new[] { (MixData.PlantType)12 })
            && Active<MultipleChoiceMenu>().OptionCount == 3, "R22B routes to the registered Challenge 197 with the fixed Lily Pad deck.");
    }

    private static IEnumerator VerifyLetterboxBattle(Port41Round20TouchInput input, Camera camera, Board board,
        CardUI pea, CardUI sunflower)
    {
        Require(!BoardViewportController.CanPan(camera), "E24 a normal Adventure lawn has no pan capture.");
        Require(Mathf.Abs(camera.transform.position.y) < .0001f && Mathf.Abs(camera.orthographicSize - 5f) < .0001f,
            $"R22B the real Adventure lawn preserves its authored vertical framing. y={camera.transform.position.y}, size={camera.orthographicSize}.");
        var hud = Active<InGameUIMgr>();
        var menuRect = (RectTransform)hud.IngameMenu.transform;
        Require(menuRect.sizeDelta == new Vector2(125, 52),
            "E24 the authored top-right pause button retains its hit target.");
        VerifyCleanBattleHud(hud, camera, camera.pixelRect, "E24");
        Require(!RectPixels(menuRect, camera).Overlaps(RectPixels((RectTransform)hud.SlowTrigger.transform, camera)),
            "E24 pause and speed controls do not overlap.");

        for (int row = 0; row < board.roadNum; row++)
            Require(camera.pixelRect.Contains(Cell(camera, board, 3, row)), $"E24 lawn row {row} is reachable.");
        Vector3 baseline = camera.transform.position;
        float ortho = camera.orthographicSize;
        Rect frame = camera.rect;
        float maximum = 0f;
        int frames = 0;
        void Sample()
        {
            frames++;
            maximum = Mathf.Max(maximum, Vector3.Distance(camera.transform.position, baseline), Mathf.Abs(camera.orthographicSize - ortho));
            Require(camera.rect == frame, "E24 the camera viewport remains stationary throughout actual contacts.");
        }
        IEnumerator Track(IEnumerator gesture)
        {
            using var steps = Flatten(gesture) as IDisposable;
            var runner = (IEnumerator)steps;
            while (runner.MoveNext())
            {
                Sample();
                yield return null;
            }
            Sample();
        }
        for (int frameIndex = 0; frameIndex < 32; frameIndex++) { Sample(); yield return null; }

        pea.CD = pea.fullCD;
        sunflower.CD = sunflower.fullCD;
        pea.isAvailable = sunflower.isAvailable = true;
        int count = board.plantArray.Count(plant => plant != null);
        var mouse = board.GetComponent<Mouse>();
        yield return Track(Tap(input, At(pea.transform, camera), FingerRoll));
        Require(mouse.theCardOnMouse == pea, "E24 the exact bank packet raycasts inside the viewport.");
        foreach (float y in new[] { 24f, Height - 24f })
        {
            var bar = new Vector2(Width * .52f, y);
            Require(!IOSDisplayAdapter.ContainsGameplayPoint(camera, bar)
                && !TouchSkillRouter.IsPointerOverUI(400, bar, out _), "E24 the black bar contains neither a lawn position nor a HUD hit.");
            yield return Track(Tap(input, bar));
            Require(mouse.theCardOnMouse == pea && board.plantArray.Count(plant => plant != null) == count,
                "E24 a black-bar tap neither plants nor cancels the held seed.");
        }
        yield return Track(Tap(input, Cell(camera, board, 3, 0)));
        yield return Track(Gesture(input, At(sunflower.transform, camera), Cell(camera, board, 4, board.roadNum - 1), 12));
        Require(AtCell(board, 3, 0, 0) != null && AtCell(board, 4, board.roadNum - 1, 1) != null,
            "E24 authentic top-row tap and bottom-row drag both plant with the 16:9 offset.");
        for (int frameIndex = 0; frameIndex < 32; frameIndex++) { Sample(); yield return null; }
        Require(maximum < .0001f, $"E24 camera position/size max planting deviation {maximum:F8} over {frames} frames.");

        var spawn = board.createZombie.SetZombie(0, 2, (int)ZombieType.NormalZombie);
        var zombie = spawn != null ? spawn.GetComponent<Zombie>() : null;
        Require(zombie != null && zombie.shadow != null, "E24 the actual standard spawner produces a visible zombie.");
        float left = camera.ViewportToWorldPoint(Vector3.zero).x;
        float right = camera.ViewportToWorldPoint(new Vector3(1, .5f, 0)).x;
        float entrance = zombie.shadow.transform.position.x;
        Require(entrance <= right && entrance >= left && camera.pixelRect.Contains(camera.WorldToScreenPoint(zombie.shadow.transform.position)),
            $"E24 spawned zombie at X={entrance:F3} is immediately within [{left:F3}, {right:F3}].");
        Require(board.mowerArray.Any(mower => mower != null) && board.mowerArray
            .Where(mower => mower != null).All(mower => mower.transform.position.x >= left && mower.transform.position.x <= right),
            "E24 the actual left mower lanes stay in view.");
        yield return null;
        Debug.Log($"[E24 PLANTING PASS] {frames} tracked frames, maximum camera delta {maximum:F8}; top/bottom planting, both bars rejected; spawn X={entrance:F3} in [{left:F3},{right:F3}].");
    }

    private static IEnumerator StartBattle(Port41Round20TouchInput input, InGameUIMgr hud, Camera camera)
    {
        var start = Named(hud, "StartGameButton");
        Require(start != null && start.gameObject.activeInHierarchy, "E23 the authored start control is visible.");
        yield return Tap(input, At(start, camera), RollWithin(start, camera));
        yield return WaitFor(() => GameAPP.theGameStatus == Playing, "the Start button plays the real Ready Set Plant transition");
        yield return null;
    }

    private static IEnumerator SelectLibraryCard(Port41Round20TouchInput input, SeedLibrary library, CardUI card, Camera camera)
    {
        if (!card.gameObject.activeInHierarchy && card.transform.parent != null && card.transform.parent.parent != null)
        {
            library.ShowCards(card.transform.parent.parent.name);
            library.page?.Show(card.transform.parent.GetSiblingIndex());
            Canvas.ForceUpdateCanvases();
        }
        yield return null;
        Require(card.gameObject.activeInHierarchy, $"E23 seed {card.theSeedType} is visible in SeedLibrary.");
        var center = At(card.transform, camera);
        RequireCardHit(card, center);
        yield return Tap(input, center, RollWithin(card.transform, camera));
        Require(card.isSelected, $"E23 rolled tap selects seed {card.theSeedType}.");
    }

    private static IEnumerator PickChoice(Port41Round20TouchInput input, MultipleChoiceMenu chooser, Camera camera, string title)
    {
        Require(chooser != null, $"E23 chooser for {title} exists.");
        yield return WaitFor(() => OptionsSettled(chooser), $"the {title} card animation settles");
        var option = chooser.windowOptionPairs.SingleOrDefault(pair => pair.Value.title == title).Key;
        Require(option != null, $"E23 option {title} is visible.");
        var graphic = option.HitGraphic;
        Require(graphic != null, $"E23 option {title} has an actual hit graphic.");
        Vector2 point = At(graphic.transform, camera);
        Require(Raycast(point).FirstOrDefault().gameObject?.transform.IsChildOf(option.transform) == true,
            $"E23 the current camera ray reaches the {title} choice first.");
        yield return Tap(input, point, RollWithin(graphic.transform, camera));
        Require(chooser == null || !chooser.isActiveAndEnabled, $"E23 20px pointer roll commits {title}.");
    }

    private static bool OptionsSettled(MultipleChoiceMenu menu)
    {
        if (menu == null || !menu.isActiveAndEnabled) return false;
        return menu.GetComponentsInChildren<Animator>().All(animator =>
        {
            if (!animator.enabled || animator.runtimeAnimatorController == null || animator.layerCount == 0) return true;
            var state = animator.GetCurrentAnimatorStateInfo(0);
            return state.length > 0 && (state.loop || state.normalizedTime >= .98f);
        });
    }

    private static IEnumerator DrawSketch(Port41Round20TouchInput input, MaLiangMenu menu, Camera camera)
    {
        var surface = (RectTransform)menu.Surface.transform;
        var leaf = new Color32(82, 156, 40, 255);
        var darkLeaf = new Color32(48, 111, 42, 255);
        var green = new Color32(130, 188, 43, 255);
        var ink = new Color32(26, 30, 24, 255);
        var paper = new Color32(255, 255, 255, 255);

        void UseStroke(Color32 color, int radius)
        {
            if (IOSDisplayAdapter.UsesLetterbox && menu.colorPicker != null)
                menu.colorPicker.SetColor(color);
            menu.Surface.Drawing.Color = color;
            menu.SetBrush(radius);
        }

        // Stem and twin base leaves
        UseStroke(leaf, 10);
        yield return Gesture(input, At(surface, camera, .47f, .59f), At(surface, camera, .51f, .20f), 12);
        UseStroke(darkLeaf, 14);
        yield return Gesture(input, At(surface, camera, .32f, .28f), At(surface, camera, .49f, .28f), 8);
        UseStroke(leaf, 13);
        yield return Gesture(input, At(surface, camera, .48f, .21f), At(surface, camera, .66f, .21f), 8);

        // Round pea head (dense cross strokes within Radius<=24), snout, and back leaf
        UseStroke(green, 24);
        yield return Gesture(input, At(surface, camera, .40f, .67f), At(surface, camera, .48f, .59f), 6);
        yield return Gesture(input, At(surface, camera, .40f, .59f), At(surface, camera, .48f, .67f), 6);
        UseStroke(green, 20);
        yield return Gesture(input, At(surface, camera, .49f, .64f), At(surface, camera, .65f, .64f), 8);
        UseStroke(leaf, 11);
        yield return Gesture(input, At(surface, camera, .27f, .65f), At(surface, camera, .34f, .62f), 4);

        // Dark snout opening & eye with paper highlight
        UseStroke(darkLeaf, 11);
        yield return Gesture(input, At(surface, camera, .71f, .60f), At(surface, camera, .71f, .68f), 4);
        UseStroke(ink, 7);
        yield return Gesture(input, At(surface, camera, .71f, .61f), At(surface, camera, .71f, .67f), 3);
        UseStroke(ink, 6);
        yield return Tap(input, At(surface, camera, .52f, .67f));
        UseStroke(paper, 2);
        yield return Tap(input, At(surface, camera, .53f, .68f));

        Require(menu.Surface.Drawing.Sample(new Vector2(.49f, .64f) * 255f).a > 0,
            "E23 native touch drag events feed the authored drawing tool and connect intermediate pixels.");
    }

    private static IEnumerator Tap(Port41Round20TouchInput input, Vector2 center, Vector2 roll = default)
    {
        Require(center.x > 0 && center.x < Width && center.y > 0 && center.y < Height, $"E23 tap is inside the Retina view: {center}.");
        yield return Gesture(input, center, center + roll, 1);
    }

    private static IEnumerator Gesture(Port41Round20TouchInput input, Vector2 start, Vector2 end, int samples)
    {
        input.Begin(start);
        yield return null;
        for (int i = 1; i <= samples; i++)
        {
            input.Move(Vector2.Lerp(start, end, i / (float)samples));
            yield return null;
        }
        input.End(end);
        yield return null;
        input.Release();
        yield return null;
    }

    private static IEnumerator WaitFor(Func<bool> condition, string description)
    {
        double until = Time.realtimeSinceStartupAsDouble + 16d;
        while (!condition() && Time.realtimeSinceStartupAsDouble < until) yield return null;
        Require(condition(), $"E23 {description}, status={GameAPP.theGameStatus}, level={GameAPP.theBoardLevel}.");
    }

    private static IEnumerator Flatten(IEnumerator core)
    {
        var pending = new Stack<IEnumerator>();
        pending.Push(core);
        try
        {
            while (pending.Count != 0)
            {
                var step = pending.Peek();
                if (!step.MoveNext())
                {
                    (pending.Pop() as IDisposable)?.Dispose();
                    continue;
                }
                if (step.Current is IEnumerator inner) pending.Push(inner);
                else yield return null;
            }
        }
        finally
        {
            while (pending.Count != 0) (pending.Pop() as IDisposable)?.Dispose();
        }
    }

    private static T Active<T>() where T : Component =>
        GameAPP.canvas.GetComponentInChildren<T>() ?? GameAPP.canvasUp.GetComponentInChildren<T>();

    private static Transform Named(Component root, string name) =>
        root.GetComponentsInChildren<Transform>(true).FirstOrDefault(item => item.name == name);

    private static Vector2 At(Transform target, Camera camera, float x = .5f, float y = .5f)
    {
        Require(target is RectTransform, $"E23 has a camera-facing RectTransform for {target?.name}.");
        var rect = (RectTransform)target;
        return RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(Rect.NormalizedToPoint(rect.rect, new Vector2(x, y))));
    }

    private static Rect RectPixels(RectTransform rect, Camera camera)
    {
        var min = At(rect, camera, 0, 0);
        var max = At(rect, camera, 1, 1);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    internal static void VerifyCleanBattleHud(InGameUIMgr hud, Camera camera, Rect viewport, string gate)
    {
        Canvas.ForceUpdateCanvases();
        bool IsRetiredEntry(string label) => label == "演进模式" || label == "演进选卡";
        foreach (var canvas in new[] { GameAPP.canvas, GameAPP.canvasUp }.Distinct().Where(canvas => canvas != null))
            Require(!canvas.GetComponentsInChildren<Transform>().Any(control => IsRetiredEntry(control.name))
                && !canvas.GetComponentsInChildren<TMPro.TMP_Text>().Any(label =>
                    label.isActiveAndEnabled && IsRetiredEntry(label.text)),
                $"{gate} the battle HUD has no floating mode or selection entry.");

        Require(hud.ZombieNum != null && hud.ZombieNum.activeInHierarchy,
            $"{gate} the authored zombie count is visible.");
        Rect countBounds = RectPixels((RectTransform)hud.ZombieNum.transform, camera);
        Require(viewport.Contains(countBounds.center), $"{gate} the zombie count stays inside the game viewport.");
        var buttons = new[] { hud.IngameMenu, hud.SlowTrigger, hud.BackToMenu, hud.ShovelBank, hud.GloveBank,
            Named(hud, "HammerBank")?.gameObject, Named(hud, "WheelBank")?.gameObject };
        foreach (var button in buttons.Where(control => control != null && control.activeInHierarchy))
        {
            var bounds = RectPixels((RectTransform)button.transform, camera);
            Require(viewport.Contains(bounds.center), $"{gate} {button.name} stays inside the game viewport.");
            Require(!countBounds.Overlaps(bounds), $"{gate} the zombie count stays clear of {button.name}.");
        }
    }

    private static bool FullyInside(CardUI card, RectTransform viewport, Camera camera)
    {
        var rect = RectPixels((RectTransform)card.transform, camera);
        var bounds = RectPixels(viewport, camera);
        return bounds.Contains(rect.center) && bounds.Contains(rect.center + FingerRoll);
    }

    private static Vector2 RollWithin(Transform target, Camera camera)
    {
        Rect rect = RectPixels((RectTransform)target, camera);
        return rect.height >= rect.width ? FingerRoll : new Vector2(20, 0);
    }

    private static void RequireCardHit(CardUI card, Vector2 center)
    {
        var hits = Raycast(center);
        var competitors = hits.Select(hit => hit.gameObject.GetComponentInParent<CardUI>())
            .Where(other => other != null && other != card).Distinct().Select(other => other.name);
        Require(hits.Count != 0 && hits[0].gameObject == card.gameObject && !competitors.Any(),
            $"E23 exact raycast at {card.name} ({center}), first={hits.FirstOrDefault().gameObject?.name}, neighbors={string.Join(",", competitors)}.");
    }

    private static List<RaycastResult> Raycast(Vector2 point)
    {
        var events = EventSystem.current;
        var hits = new List<RaycastResult>();
        events.RaycastAll(new PointerEventData(events) { position = point, pointerId = 301 }, hits);
        return hits;
    }

    private static Vector2 Cell(Camera camera, Board board, int col, int row)
    {
        var point = board.SceneLayout != null
            ? board.SceneLayout.VisualCellCenter(col, row)
            : new Vector2(board.GetComponent<Mouse>().GetBoxXFromColumn(col),
                3.70f - (row + .5f) * (board.roadNum == 6 ? 1.45f : 1.67f));
        return camera.WorldToScreenPoint(point);
    }

    private static Plant AtCell(Board board, int col, int row, int id) =>
        board.plantArray.Where(node => node != null).Select(node => node.GetComponent<Plant>())
            .FirstOrDefault(plant => plant != null && plant.thePlantColumn == col && plant.thePlantRow == row && plant.thePlantType == id);

    private static void Capture(Camera camera, RenderTexture target, Texture2D pixels, string file)
    {
        if (IOSDisplayAdapter.UsesLetterbox)
        {
            Port41Round21VisionLetterboxTests.Capture(camera, target, pixels, file);
            return;
        }
        string folder = Environment.GetEnvironmentVariable("PORT41_E23_CAPTURE_ROOT")
            ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../Codex_Runs/R20_Screenshots"));
        Directory.CreateDirectory(folder);
        Canvas.ForceUpdateCanvases();
        camera.Render();
        var previous = RenderTexture.active;
        try
        {
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            pixels.Apply(false);
            Require(pixels.GetPixel(Width / 2, Height / 2) != pixels.GetPixel(0, 0), "E23 the real scene capture is not a uniform frame.");
            File.WriteAllBytes(Path.Combine(folder, file), pixels.EncodeToPNG());
            Debug.Log($"[E23 SCREENSHOT] {file}");
        }
        finally { RenderTexture.active = previous; }
    }
}

public sealed class Port41Round20TouchInput : BaseInput
{
    private int nextId = 300;
    private UnityTouch sample;
    private bool present;

    public override bool touchSupported => true;
    public override int touchCount => present ? 1 : 0;
    public override bool mousePresent => false;
    public override UnityTouch GetTouch(int index) => sample;

    public void Begin(Vector2 point)
    {
        sample = new UnityTouch { fingerId = ++nextId, position = point, rawPosition = point, phase = TouchPhase.Began,
            type = TouchType.Direct, tapCount = 1, deltaTime = Time.unscaledDeltaTime };
        present = true;
    }

    public void Move(Vector2 point) => Set(point, TouchPhase.Moved);
    public void End(Vector2 point) => Set(point, TouchPhase.Ended);
    public void Release() => present = false;

    private void Set(Vector2 point, TouchPhase phase)
    {
        sample.deltaPosition = point - sample.position;
        sample.deltaTime = Time.unscaledDeltaTime;
        sample.position = sample.rawPosition = point;
        sample.phase = phase;
    }
}
