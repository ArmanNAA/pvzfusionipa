using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GameLevel.RogueShooting;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;
using SceneFactory = GameLevel.Scene.SceneManager;

public static class Port41Round18VisualTests
{
    private const int Width = 2048;
    private const int Height = 1536;
    private static readonly Rect Safe = new Rect(68, 23, 1939, 1481);

    private enum Surface
    {
        Prefab, Title, Adventure, Choice, Odds, Shooting, ShootingShop, Chess, Evolution, Eve,
        Talent, HoverResearch, Mini, Board, ZombieBoard, LegacyBoard, Billiard, Rhythm, ScaryPot
    }

    private sealed class Shot
    {
        public readonly int Group;
        public readonly string Name;
        public readonly Surface Kind;
        public readonly string Source;
        public readonly M16ModeMenuEntry.Mode Mini;

        public Shot(int group, string name, string resource) : this(group, name, Surface.Prefab, resource) { }

        public Shot(int group, string name, Surface kind, string source, M16ModeMenuEntry.Mode mini = default)
        {
            Group = group;
            Name = name;
            Kind = kind;
            Source = source;
            Mini = mini;
        }
    }

    private static readonly Shot[] Shots =
    {
        new Shot(1, "main", Surface.Title, "UIMgr.EnterMainMenu → ui/prefabs/MainMenu"),
        new Shot(1, "legacy-main", "ui/mainmenu/MainMenuFHD"),
        new Shot(1, "options", "ui/prefabs/OptionMenu"),
        new Shot(2, "adventure", Surface.Adventure, "UIMgr.EnterAdvantureMenu → ui/prefabs/AdvantureMenu"),
        new Shot(2, "challenge", "ui/prefabs/ChallengeMenu"),
        new Shot(2, "explore", "ui/prefabs/ExploreMenu"),
        new Shot(2, "survival", "ui/prefabs/SurvivalMenu"),
        new Shot(3, "abyss", "ui/prefabs/AbyssMenu"),
        new Shot(3, "abyss-lottery", "ui/prefabs/AbyssLotteryMenu"),
        new Shot(3, "abyss-warehouse", "ui/prefabs/AbyssStorageMenu"),
        new Shot(4, "travel", "ui/prefabs/TravelMenu"),
        new Shot(4, "travel-shop", Surface.Choice, "ui/prefabs/MultipleChoiceMenu3 + published plant data"),
        new Shot(4, "travel-odds-modal", Surface.Odds, "ui/prefabs/MultipleChoiceMenu3 + TravelRogueShopOddsPopup.Show"),
        new Shot(5, "tower", "ui/prefabs/TowerMenu"),
        new Shot(5, "eve-buffs", Surface.Eve, "EveManager.WantSelect → ui/prefabs/EveBuffMenu"),
        new Shot(6, "shooting", Surface.Shooting, "ShootingManager.TryBeginTouchSession → production touch HUD"),
        new Shot(6, "shooting-loadout", Surface.ShootingShop, "ShootingManager.OpenLoadout → production modal"),
        new Shot(6, "shooting-almanac", "ui/prefabs/AlmanacShootingMenu"),
        new Shot(7, "zen-garden", "ui/prefabs/GardenUI"),
        new Shot(7, "hover-garden", "ui/prefabs/HoverGardenInterface"),
        new Shot(7, "hover-research", Surface.HoverResearch, "HoverGardenInterface research button → HoverGardenPanel"),
        new Shot(8, "autochess-shop", Surface.Chess, "M16ModeMenuEntry.TryLaunch(AutoChess) → AutoChessUI"),
        new Shot(9, "plant-evolution", Surface.Evolution, "ui/prefabs/AdvantureEvolutionMenu + M13ProgressionView.Mount"),
        new Shot(9, "talent-tree", Surface.Talent, "ui/prefabs/AdvantureStarMenu + M13ProgressionView.Mount"),
        new Shot(10, "almanac", "ui/prefabs/AlmanacMenu"),
        new Shot(10, "plant-almanac", "ui/prefabs/AlmanacPlantMenu"),
        new Shot(10, "zombie-almanac", "ui/prefabs/AlmanacZombieMenu"),
        new Shot(11, "fruit", Surface.Mini, "M16ModeMenuEntry.TryLaunch(Fruit)", M16ModeMenuEntry.Mode.Fruit),
        new Shot(11, "zuma", Surface.Mini, "M16ModeMenuEntry.TryLaunch(Zuma)", M16ModeMenuEntry.Mode.Zuma),
        new Shot(11, "jigsaw", Surface.Mini, "M16ModeMenuEntry.TryLaunch(Jigsaw)", M16ModeMenuEntry.Mode.Jigsaw),
        new Shot(11, "minesweeper", Surface.Mini, "M16ModeMenuEntry.TryLaunch(Minesweeper)", M16ModeMenuEntry.Mode.Minesweeper),
        new Shot(11, "bejeweled", Surface.Mini, "M16ModeMenuEntry.TryLaunch(Bejeweled)", M16ModeMenuEntry.Mode.Bejeweled),
        new Shot(11, "2048", Surface.Mini, "M16ModeMenuEntry.TryLaunch(Game2048)", M16ModeMenuEntry.Mode.Game2048),
        new Shot(11, "snake", Surface.Mini, "M16ModeMenuEntry.TryLaunch(Snake)", M16ModeMenuEntry.Mode.Snake),
        new Shot(11, "scratch", Surface.Mini, "M16ModeMenuEntry.TryLaunch(Scratch)", M16ModeMenuEntry.Mode.Scratch),
        new Shot(11, "hualun", "ui/prefabs/HuaLunHUD"),
        new Shot(11, "billiard", Surface.Billiard, "BilliardBallDay → authored BilliardManager"),
        new Shot(11, "rhythm-battle", Surface.Rhythm, "LongMap_rhy → RhythmGameLevelData and actual lane controls"),
        new Shot(11, "pvp-scary-pot", Surface.ScaryPot, "PVPScaryPot → PVP.OnBoardStart and normal HUD"),
        new Shot(11, "rhythm-chart", "ui/prefabs/RhythmGameChartEditorUI"),
        new Shot(12, "plant-hud", Surface.Board, "Day_6 → InitBoard.MountLevelHud"),
        new Shot(12, "zombie-hud", Surface.ZombieBoard, "Day → InitBoard.MountLevelHud (IZ)"),
        new Shot(12, "legacy-hud", Surface.LegacyBoard, "Day → ui/ingamemenu/InGameUIFHD")
    };

    [Serializable]
    private sealed class ShotResult
    {
        public int group;
        public string name, source, file, error;
        public int activeCanvases, interactiveCandidates, reachableControls, sampledColors;
        public int editorScreenWidth, editorScreenHeight;
        public string[] reachable;
    }

    [Serializable]
    private sealed class Manifest
    {
        public string phase;
        public int width = Width, height = Height;
        public Rect safeArea = Safe;
        public string capture = "Metal camera to an explicit iPad render target with a shared scoped SafeArea; overlay canvases use camera rendering for readback.";
        public List<ShotResult> shots = new List<ShotResult>();
    }

    public static IEnumerator RunLive()
    {
        Require(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Metal, "E21 visual capture requires the actual Metal renderer.");
        string phase = Environment.GetEnvironmentVariable("PORT41_R18_CAPTURE_PHASE") == "before" ? "before" : "after";
        string captureRoot = Environment.GetEnvironmentVariable("PORT41_E21_CAPTURE_ROOT")
            ?? Path.Combine(Application.dataPath, "../../Codex_Runs/R18_Screenshots");
        string folder = Path.GetFullPath(Path.Combine(captureRoot, phase));
        Directory.CreateDirectory(folder);
        return Capture(Shots, folder, phase, true);
    }

    public static IEnumerator RunRound19Views()
    {
        var names = new HashSet<string>
        {
            "options", "abyss-warehouse", "eve-buffs", "shooting-almanac", "shooting-loadout",
            "shooting", "hover-garden", "plant-almanac", "zombie-almanac", "jigsaw"
        };
        var selected = Shots.Where(shot => names.Contains(shot.Name)).ToArray();
        Require(selected.Length == names.Count, "E22 lists every Round 18 view with a reported visual defect.");
        string folder = Port41Round19Tests.CaptureDirectory;
        Directory.CreateDirectory(folder);
        return Capture(selected, folder, "after", false);
    }

    private static IEnumerator Capture(Shot[] shots, string folder, string phase, bool fullInventory)
    {
        Require(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Metal, "iPad visual capture requires the actual Metal renderer.");
        var manifest = new Manifest { phase = phase };
        var camera = Camera.main;
        Require(camera != null, "E21 uses the PlayMode world camera.");
        TrySetGameViewSize();
        using var viewport = IOSDisplayAdapter.UseEditorViewport(Safe, Width, Height);
        var retained = new HashSet<GameObject>(UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects());
        var saved = (GameAPP.canvas, GameAPP.canvasUp, GameAPP.gameAPP, GameAPP.board, GameAPP.theGameStatus,
            GameAPP.theBoardType, GameAPP.theBoardLevel, GameAPP.gameSpeed, Time.timeScale);
        var originalPosition = camera.transform.position;
        var originalRotation = camera.transform.rotation;
        var originalSize = camera.orthographicSize;
        var originalAspect = camera.aspect;
        var originalRect = camera.rect;
        var originalTarget = camera.targetTexture;
        var originalClip = camera.farClipPlane;
        var originalBackground = camera.backgroundColor;
        var originalClear = camera.clearFlags;
        var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32)
        {
            name = "E21 iPad visual framebuffer", antiAliasing = 1
        };
        var pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        string sandbox = Port41VerificationPaths.Scratch("E21-visual-" + Guid.NewGuid().ToString("N"));
        using var saves = EvolutionSaveProfiles.UseTestDirectory(sandbox, _ => { });
        using var chess = AutoChess.AutoChessSaveSystem.UseTestSaveDirectory(Path.Combine(sandbox, "Chess"));

        try
        {
            Require(target.Create(), "E21 can allocate the Metal snapshot target.");
            camera.targetTexture = target;
            camera.aspect = (float)Width / Height;
            camera.farClipPlane = Mathf.Max(300f, originalClip);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(28, 32, 34, 255);
            GameAPP.gameSpeed = 1;
            yield return null;
            foreach (var shot in shots)
            {
                var result = new ShotResult { group = shot.Group, name = shot.Name, source = shot.Source };
                manifest.shots.Add(result);
                Action close = null;
                try
                {
                    camera.transform.SetPositionAndRotation(originalPosition, originalRotation);
                    camera.orthographicSize = originalSize;
                    camera.rect = new Rect(0, 0, 1, 1);
                    GameAPP.board = null;
                    Board.Instance = null;
                    GameAPP.theBoardLevel = GameAPP.theBoardType = -1;
                    GameAPP.theGameStatus = (int)GameAPP.GameStatus.OutGame;
                    Time.timeScale = 1;
                    var host = new GameObject("E21 screenshot fixture");
                    GameAPP.canvas = MakeCanvas(host.transform, "Scene canvas", camera, 0);
                    GameAPP.canvasUp = MakeCanvas(host.transform, "Scene upper canvas", camera, 30);
                    GameAPP.gameAPP = new GameObject("E21 audio", typeof(AudioSource));
                    GameAPP.gameAPP.transform.SetParent(host.transform);
                    var events = host.AddComponent<EventSystem>();
                    Action late = null;
                    try { Open(shot, out close, out late); }
                    catch (Exception error) { result.error = error.Message; }
                    yield return null;
                    yield return null;
                    if (late != null)
                    {
                        try { late(); }
                        catch (Exception error) { result.error = error.Message; }
                        yield return null;
                        yield return null;
                    }
                    double entryDeadline = Time.realtimeSinceStartupAsDouble + 0.65;
                    while (Time.realtimeSinceStartupAsDouble < entryDeadline && EntryAnimationPlaying())
                        yield return null;

                    try
                    {
                        var canvases = Object.FindObjectsOfType<Canvas>()
                            .Where(canvas => canvas.isRootCanvas && canvas.gameObject.activeInHierarchy).ToArray();
                        result.activeCanvases = canvases.Length;
                        foreach (var canvas in canvases) PrepareCanvas(canvas, camera);
                        Canvas.ForceUpdateCanvases();
                        // Screen-space render mode changes the projection of generated button anchors.
                        // Run the same subscribers as on a real display change after that projection settles.
                        var listeners = typeof(IOSDisplayAdapter).GetField(nameof(IOSDisplayAdapter.SafeAreaChanged),
                            BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) as Action;
                        listeners?.Invoke();
                        foreach (var adapter in Object.FindObjectsOfType<UISafeAreaAdapter>())
                            if (adapter.isActiveAndEnabled) adapter.ApplyViewport(Safe, Width, Height);
                        Canvas.ForceUpdateCanvases();
                        result.editorScreenWidth = Screen.width;
                        result.editorScreenHeight = Screen.height;
                        AuditHits(events, result);
                        result.sampledColors = ReadPixels(camera, target, pixels);
                        result.file = $"{shot.Group:00}-{shot.Name}.png";
                        File.WriteAllBytes(Path.Combine(folder, result.file), pixels.EncodeToPNG());
                        Debug.Log($"[E21 CAPTURE] {phase}/{result.file} hits={result.reachableControls}/{result.interactiveCandidates} colors={result.sampledColors} {result.error}");
                    }
                    catch (Exception error) { result.error = $"{result.error} {error.Message}".Trim(); }
                }
                finally
                {
                    close?.Invoke();
                    foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                        if (root != null && !retained.Contains(root)) Object.DestroyImmediate(root);
                    GameAPP.canvas = GameAPP.canvasUp = GameAPP.gameAPP = GameAPP.board = null;
                    Board.Instance = null;
                    File.WriteAllText(Path.Combine(folder, "manifest.json"), JsonUtility.ToJson(manifest, true));
                }
                yield return null;
            }

            foreach (int group in fullInventory ? Enumerable.Range(1, 12) : shots.Select(shot => shot.Group).Distinct())
            {
                Require(manifest.shots.Any(item => item.group == group && item.file != null && item.sampledColors >= 4
                    && item.error == null), $"E21 captured visible mode group {group}.");
                if (phase == "after")
                    Require(manifest.shots.Any(item => item.group == group && item.reachableControls > 0 && item.error == null),
                        $"E21 mode group {group} has a visible handler that wins an actual raycast.");
            }
            if (phase == "after")
            {
                var invalid = manifest.shots.Where(item => item.file == null || item.sampledColors < 4
                    || !string.IsNullOrEmpty(item.error)).Select(item =>
                        $"{item.group:00}-{item.name} ({item.sampledColors} colors, {item.error})");
                Require(!invalid.Any(), "E21 every final snapshot ran and rendered visible content: " + string.Join(", ", invalid));
            }
            Debug.Log($"[{(fullInventory ? "E21" : "E22")} VISUAL PASS] {manifest.shots.Count} real captures at {Width}x{Height} in {folder}.");
        }
        finally
        {
            camera.targetTexture = originalTarget;
            camera.aspect = originalAspect;
            camera.rect = originalRect;
            camera.farClipPlane = originalClip;
            camera.backgroundColor = originalBackground;
            camera.clearFlags = originalClear;
            camera.transform.SetPositionAndRotation(originalPosition, originalRotation);
            camera.orthographicSize = originalSize;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(pixels);
            (GameAPP.canvas, GameAPP.canvasUp, GameAPP.gameAPP, GameAPP.board, GameAPP.theGameStatus,
                GameAPP.theBoardType, GameAPP.theBoardLevel, GameAPP.gameSpeed, Time.timeScale) = saved;
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }
    }

    private static bool EntryAnimationPlaying()
    {
        foreach (var animator in Object.FindObjectsOfType<Animator>())
        {
            if (!animator.isActiveAndEnabled || animator.runtimeAnimatorController == null || animator.layerCount == 0)
                continue;
            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.length > 0f && !state.loop && state.normalizedTime < 0.98f) return true;
        }
        return false;
    }

    private static GameObject MakeCanvas(Transform root, string name, Camera camera, int order)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(root, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0f;
        return go;
    }

    private static void PrepareCanvas(Canvas canvas, Camera camera)
    {
        if (canvas.renderMode == RenderMode.WorldSpace) return;
        float scale = canvas.scaleFactor;
        if (canvas.TryGetComponent<CanvasScaler>(out var scaler) && scaler.isActiveAndEnabled)
        {
            scale = scaler.scaleFactor;
            if (scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
            {
                float x = Width / Mathf.Max(1, scaler.referenceResolution.x);
                float y = Height / Mathf.Max(1, scaler.referenceResolution.y);
                scale = scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand ? Mathf.Min(x, y)
                    : scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Shrink ? Mathf.Max(x, y)
                    : Mathf.Pow(2, Mathf.Lerp(Mathf.Log(x, 2), Mathf.Log(y, 2), scaler.matchWidthOrHeight));
            }
            scaler.enabled = false;
        }
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1;
        canvas.scaleFactor = scale;
    }

    private static GameObject OpenPrefab(string resource, Transform parent)
    {
        var asset = Resources.Load<GameObject>(resource);
        Require(asset != null, $"E21 uses the authored resource {resource}.");
        var item = Object.Instantiate(asset, parent, false);
        item.name = asset.name;
        item.SetActive(true);
        return item;
    }

    private static void Open(Shot shot, out Action close, out Action late)
    {
        close = late = null;
        var canvas = GameAPP.canvas.transform;
        switch (shot.Kind)
        {
            case Surface.Title:
                UIMgr.EnterMainMenu();
                break;
            case Surface.Adventure:
                UIMgr.EnterAdvantureMenu();
                break;
            case Surface.Eve:
                var eve = new GameObject("Eve selection owner", typeof(EveManager)).GetComponent<EveManager>();
                eve.transform.SetParent(canvas, false);
                eve.newEveData = new NewEveData();
                eve.WantSelect();
                Require(Object.FindObjectOfType<EveBuffMenu>() != null, "The active Eve mode opens its real buff selection.");
                break;
            case Surface.Mini:
            case Surface.Chess:
                var owner = OpenPrefab("ui/prefabs/MainMenu", canvas).GetComponent<MainMenu>();
                Require(M16ModeMenuEntry.TryLaunch(owner, shot.Kind == Surface.Chess ? M16ModeMenuEntry.Mode.AutoChess : shot.Mini,
                    out close, out string gameError), $"E21 opens actual {shot.Name}: {gameError}");
                break;
            case Surface.Shooting:
            case Surface.ShootingShop:
                Require(ShootingManager.TryBeginTouchSession(canvas, null, out var session, out string shootingError),
                    $"E21 opens actual shooting session: {shootingError}");
                close = () => { if (session != null) session.CloseTouchSession(); };
                if (shot.Kind == Surface.ShootingShop) late = session.OpenLoadout;
                break;
            case Surface.Board:
            case Surface.ZombieBoard:
            case Surface.LegacyBoard:
            case Surface.Billiard:
            case Surface.Rhythm:
            case Surface.ScaryPot:
                OpenBoard(shot.Kind);
                break;
            case Surface.HoverResearch:
                var hover = OpenPrefab("ui/prefabs/HoverGardenInterface", canvas).GetComponent<HoverGardenInterface>();
                late = () =>
                {
                    Require(hover.Owner?.Run != null && hover.ResearchButton != null, "E21 actual hover research is bound.");
                    hover.ResearchButton.theEvent.Invoke();
                };
                break;
            case Surface.Evolution:
            case Surface.Talent:
                bool talents = shot.Kind == Surface.Talent;
                var mesh = OpenPrefab(talents ? M13ProgressionView.TalentPrefabPath : M13ProgressionView.EvolutionPrefabPath, canvas);
                var view = M13ProgressionView.Mount(mesh, talents);
                Require(view != null && view.Nodes.Count > 0, "E21 uses the actual published progression data.");
                break;
            case Surface.Choice:
            case Surface.Odds:
                var shop = OpenPrefab("ui/prefabs/MultipleChoiceMenu3", canvas).GetComponent<MultipleChoiceMenu3>();
                var options = new List<MultipleChoiceMenu3.Option>();
                foreach (var kind in new[] { 0, 1, 2, 3, 4 })
                {
                    AlmanacMgr.TryGetPlantInfo(kind, out var info);
                    options.Add(new MultipleChoiceMenu3.Option
                    {
                        plant = (MixData.PlantType)kind, title = AlmanacMgr.GetPlantName(kind), text = info?.introduce ?? "",
                        click = () => { }
                    });
                }
                shop.SetContent("旅行商店", "查看植物与商品概率", options,
                    new List<MultipleChoiceMenu3.Command> { new MultipleChoiceMenu3.Command("返回", shop.PopMenu) });
                if (shot.Kind == Surface.Odds)
                {
                    var manager = new GameObject("E21 travel owner", typeof(TravelRogueManager));
                    manager.transform.SetParent(canvas, false);
                    TravelRogueShopOddsPopup.Create(canvas).Show(manager.GetComponent<TravelRogueManager>(), shop);
                }
                break;
            default:
                OpenPrefab(shot.Source, canvas);
                break;
        }
    }

    private static void OpenBoard(Surface surface)
    {
        var scene = surface switch
        {
            Surface.Board => SceneType.Day_6,
            Surface.Billiard => SceneType.BilliardBallDay,
            Surface.Rhythm => SceneType.LongMap_rhy,
            Surface.ScaryPot => SceneType.PVPScaryPot,
            _ => SceneType.Day
        };
        Require(SceneFactory.TryCreateBoard(scene, out var board, out string error), $"E21 opens actual {scene}: {error}");
        board.isIZ = surface == Surface.ZombieBoard;
        GameAPP.theGameStatus = (int)(surface == Surface.LegacyBoard
            ? GameAPP.GameStatus.Selecting : GameAPP.GameStatus.InGame);
        if (surface == Surface.LegacyBoard)
        {
            board.theInGameUI = OpenPrefab("ui/ingamemenu/InGameUIFHD", GameAPP.canvasUp.transform);
            return;
        }
        if (surface == Surface.Rhythm)
        {
            var level = new GameLevel.RhythmGameLevelData();
            level.OnBoardAwake(board);
            level.OnBoardStart(board);
            return;
        }
        if (surface == Surface.Billiard) return;
        InitBoard.MountLevelHud(board, GameAPP.canvasUp.transform);
        if (surface == Surface.ScaryPot)
        {
            var level = new PVPScaryPot.PVP();
            level.OnBoardAwake(board);
            level.OnBoardStart(board);
        }
    }

    private static void AuditHits(EventSystem system, ShotResult result)
    {
        var hits = new List<RaycastResult>();
        var candidates = new HashSet<Graphic>();
        foreach (var button in Object.FindObjectsOfType<Selectable>())
            if (button.isActiveAndEnabled && button.IsInteractable() && button.targetGraphic != null)
                candidates.Add(button.targetGraphic);
        foreach (var button in Object.FindObjectsOfType<TheButton>())
            if (button.isActiveAndEnabled && button.Interactable && button.HitGraphic != null)
                candidates.Add(button.HitGraphic);
        foreach (var button in Object.FindObjectsOfType<UIButton>())
            if (button.isActiveAndEnabled && button.Interactable && button.HitGraphic != null)
                candidates.Add(button.HitGraphic);
        foreach (var card in Object.FindObjectsOfType<CardUI>())
            if (card.isActiveAndEnabled && card.TryGetComponent<Graphic>(out var image)) candidates.Add(image);
        foreach (var image in Object.FindObjectsOfType<Graphic>())
            if (image.isActiveAndEnabled && image.raycastTarget && image.GetComponent<IPointerDownHandler>() != null)
                candidates.Add(image);

        var reachable = new List<string>();
        var pointer = new PointerEventData(system) { pointerId = 1, button = PointerEventData.InputButton.Left };
        foreach (var graphic in candidates)
        {
            if (!graphic.isActiveAndEnabled || !graphic.raycastTarget || graphic.canvas == null) continue;
            var rect = graphic.rectTransform;
            var view = graphic.canvas.rootCanvas.worldCamera;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(view, rect.TransformPoint(rect.rect.center));
            if (!Safe.Contains(point)) continue;
            result.interactiveCandidates++;
            pointer.position = point;
            system.RaycastAll(pointer, hits);
            if (hits.Count == 0) continue;
            var top = hits[0].gameObject.transform;
            if (top != graphic.transform && !top.IsChildOf(graphic.transform))
            {
                var intended = PointerOwner(graphic.gameObject);
                if (intended == null || intended != PointerOwner(top.gameObject)) continue;
            }
            var owner = graphic.GetComponentInParent<BaseMenu>();
            if (owner != null && !UIModalInput.CanReceive(owner)) continue;
            reachable.Add(graphic.name);
        }
        result.reachableControls = reachable.Count;
        result.reachable = reachable.Distinct().Take(20).ToArray();
    }

    private static GameObject PointerOwner(GameObject item) =>
        ExecuteEvents.GetEventHandler<IPointerClickHandler>(item) ?? ExecuteEvents.GetEventHandler<IPointerDownHandler>(item);

    private static int ReadPixels(Camera camera, RenderTexture target, Texture2D pixels)
    {
        var previous = RenderTexture.active;
        try
        {
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
            pixels.Apply(false);
            var colors = new HashSet<Color32>();
            for (int x = 1; x < 12; x++)
                for (int y = 1; y < 12; y++) colors.Add(pixels.GetPixel(Width * x / 12, Height * y / 12));
            return colors.Count;
        }
        finally { RenderTexture.active = previous; }
    }

    private static void TrySetGameViewSize()
    {
        try
        {
            const BindingFlags instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            var editor = typeof(EditorWindow).Assembly;
            var sizesType = editor.GetType("UnityEditor.GameViewSizes");
            var groupType = editor.GetType("UnityEditor.GameViewSizeGroupType");
            var sizeType = editor.GetType("UnityEditor.GameViewSize");
            var sizeMode = editor.GetType("UnityEditor.GameViewSizeType");
            var gameView = editor.GetType("UnityEditor.GameView");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes = singleton.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            var group = sizesType.GetMethod("GetGroup", instance).Invoke(sizes, new[] { Enum.Parse(groupType, "iOS") });
            var size = Activator.CreateInstance(sizeType, instance, null,
                new[] { Enum.Parse(sizeMode, "FixedResolution"), (object)Width, Height, "E21 iPad snapshot" }, null);
            var type = group.GetType();
            int count = (int)type.GetMethod("GetTotalCount", instance).Invoke(group, null);
            for (int i = 0; i < count; i++)
            {
                var existing = type.GetMethod("GetGameViewSize", instance).Invoke(group, new object[] { i });
                int w = (int)sizeType.GetProperty("width", instance).GetValue(existing);
                int h = (int)sizeType.GetProperty("height", instance).GetValue(existing);
                if (w == Width && h == Height) { count = i; size = null; break; }
            }
            if (size != null) type.GetMethod("AddCustomSize", instance).Invoke(group, new[] { size });
            var window = EditorWindow.GetWindow(gameView);
            gameView.GetProperty("selectedSizeIndex", instance).SetValue(window, count);
        }
        catch (Exception problem) { Debug.LogWarning($"[E21 CAPTURE] GameView size selection unavailable; fixed Metal framebuffer is active. {problem.GetType().Name}"); }
    }
}
