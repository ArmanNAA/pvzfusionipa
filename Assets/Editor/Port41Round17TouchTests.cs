using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;
using SceneCatalog = GameLevel.Scene.SceneManager;

public static class Port41Round17TouchTests
{
    private static readonly MethodInfo Route = typeof(Mouse).GetMethod("RouteTouchSample",
        BindingFlags.Instance | BindingFlags.NonPublic);

    public static void Run()
    {
        var regular = Resources.Load<GameObject>(InitBoard.PlantHudPath);
        var iz = Resources.Load<GameObject>(InitBoard.ZombieHudPath);
        Require(Route != null && regular != null && regular.TryGetComponent<InGameUI>(out var plantHud)
            && plantHud.seed.Count > 0 && plantHud.Bottom != null, "E20 default plant HUD is the authored 4.1 resource.");
        Require(iz != null && iz.TryGetComponent<InGameUI_IZ>(out var zombieHud) && zombieHud.seed.Length > 0,
            "E20 default IZ HUD is the authored 4.1 resource.");
        Require(Mathf.Approximately(UISafeAreaAdapter.TouchTargetPixels(264f), 88f), "E20 preserves iPad tool hit targets.");
        Debug.Log("[E20 TOUCH ASSETS PASS] 4.1 plant and IZ HUD references and Retina touch target.");
    }

    public static IEnumerator RunLive()
    {
        var savedCanvas = GameAPP.canvas;
        var savedCanvasUp = GameAPP.canvasUp;
        var savedStatus = GameAPP.theGameStatus;
        var savedType = GameAPP.theBoardType;
        var savedLevel = GameAPP.theBoardLevel;
        var savedDev = GameAPP.developerMode;
        var savedConfig = GameAPP.config;
        bool savedDamageOption = savedConfig?.showBulletDamage == true;
        var camera = Camera.main;
        var savedPixelRect = camera.pixelRect;
        var savedAspect = camera.aspect;
        var savedSize = camera.orthographicSize;
        var savedPosition = camera.transform.position;
        var screen = new GameObject("E20 HUD canvas", typeof(Canvas), typeof(GraphicRaycaster));
        screen.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        EventSystem previousEvents = EventSystem.current;
        var events = new GameObject("E20 pointer event system", typeof(EventSystem));
        EventSystem.current = events.GetComponent<EventSystem>();
        GameAPP.canvas = GameAPP.canvasUp = screen;
        GameAPP.developerMode = true;
        GameAPP.theBoardType = 0;
        GameAPP.theBoardLevel = -1;
        var board = default(Board);
        GameObject view = null;
        int directPlacements = 0;
        try
        {
            GameAPP.config ??= new GameConfig();
            GameAPP.config.showBulletDamage = false;
            foreach (var test in new[] { (SceneType.Day, 5, false), (SceneType.Day_6, 6, true) })
            {
                GameAPP.theGameStatus = 2;
                Require(SceneCatalog.TryCreateBoard(test.Item1, out board, out string error), $"E20 actual {test.Item1}: {error}");
                Require(board.roadNum == test.Item2 && board.SceneLayout.Rows == test.Item2, "E20 expected authored grid lanes.");
                GameAPP.theGameStatus = 3;
                view = InitBoard.MountLevelHud(board, screen.transform);
                var hud = view?.GetComponent<InGameUIMgr>();
                Require(hud != null && hud.UsesAuthoredHud && view.GetComponent<InGameUI>() != null,
                    "E20 real recognized 4.1 HUD is active.");
                var card = hud.Bottom.GetComponentsInChildren<CardUI>().FirstOrDefault(x => x.theSeedType == 0 && !x.isExtra);
                Require(card != null, "E20 visual 4.1 library has its usable base plant.");
                card.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
                Require(card.isSelected && Array.IndexOf(hud.cardOnBank, card.gameObject) >= 0,
                    "E20 real 4.1 card selection reaches the seed bank.");
                GameAPP.theGameStatus = 0;
                hud.ShowBattleHud();
                yield return null;

                var authored = hud.GetComponent<InGameUI>();
                Require(!authored.CameraCtrl.activeInHierarchy && !authored.ShowCardBank.activeInHierarchy
                    && !authored.ChangeGlove.activeInHierarchy && ActiveButton(authored, "子弹伤害") == null
                    && ActiveButton(authored, "追踪僵尸") == null, "E20 default Adventure hides optional battle controls.");

                var (savedTags, savedCardBank) = (board.boardTag, board.cardBank);
                typeof(UIMgr).GetMethod("ApplyBoardFlags", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { board, (int)LevelType.Challenge, (int)ChallengeLevel.GloveZombie });
                GameAPP.config.showBulletDamage = true;
                hud.ShowBattleHud();
                var tracking = (UIButton)typeof(InGameUI).GetMethod("CreateTrackingButton", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(authored, null);
                yield return null;

                // Apply a physical 4:3 projection in the current window, with normalized
                // iPad safe-area geometry fed through the same fitting code used on device.
                const float aspect = 4f / 3f;
                float height = Mathf.Min(Screen.height, Screen.width / aspect);
                float width = height * aspect;
                var viewport = new Rect((Screen.width - width) * .5f, (Screen.height - height) * .5f, width, height);
                camera.pixelRect = viewport;
                camera.aspect = aspect;
                Rect simulated = test.Item3 ? new Rect(116, 54, 1878, 1430) : new Rect(0, 30, 2048, 1476);
                var safePixels = new Rect(viewport.x + viewport.width * simulated.x / 2048f,
                    viewport.y + viewport.height * simulated.y / 1536f, viewport.width * simulated.width / 2048f,
                    viewport.height * simulated.height / 1536f);
                var fit = BoardViewportController.ComputeLayout(board.SceneLayout.Bounds, viewport, safePixels, false);
                camera.orthographicSize = fit.HalfHeight;
                camera.transform.position = new Vector3(fit.HorizontalLimits.x, fit.CenterY, savedPosition.z);
                var safeArea = view.GetComponent<UISafeAreaAdapter>();
                Require(safeArea.ApplyViewport(simulated, 2048, 1536),
                    "E20 actual HUD accepts simulated iPad SafeArea.");

                // Move the authored decorative bank image over the bottom row to exercise
                // the former false interception even when a real GraphicRaycaster sees it.
                var decoration = hud.SeedBank.transform.Find("Background").GetComponent<Image>();
                decoration.rectTransform.SetParent(view.transform, false);
                decoration.transform.SetAsFirstSibling();
                decoration.rectTransform.anchorMin = Vector2.zero;
                decoration.rectTransform.anchorMax = Vector2.one;
                decoration.rectTransform.offsetMin = decoration.rectTransform.offsetMax = Vector2.zero;
                decoration.raycastTarget = true;
                var color = decoration.color;
                color.a = 0f;
                decoration.color = color;
                Canvas.ForceUpdateCanvases();

                VerifyBattleSwitches(authored, board, camera);
                Object.DestroyImmediate(tracking.gameObject);
                (board.boardTag, board.cardBank) = (savedTags, savedCardBank);
                GameAPP.config.showBulletDamage = false;
                hud.ShowBattleHud();
                yield return null;
                Require(safeArea.ApplyViewport(simulated, 2048, 1536), "E20 restored HUD keeps the simulated iPad SafeArea.");
                Canvas.ForceUpdateCanvases();

                var mouse = board.GetComponent<Mouse>();
                var shovel = hud.ShovelBank.GetComponentInChildren<ShovelMgr>();
                var glove = hud.GloveBank.GetComponentInChildren<GloveMgr>();
                Require(mouse != null && shovel != null && glove != null, "E20 actual HUD tools are mounted.");
                VerifyControlHit(card, hud, "seed packet");
                VerifyControlHit(shovel, hud, "shovel");
                Port41Round20RealTouchTests.VerifyCleanBattleHud(hud, null,
                    new Rect(0, 0, Screen.width, Screen.height), "E20");
                int bottom = board.roadNum - 1;
                for (int column = 0; column < board.SceneLayout.Columns; column++)
                {
                    board.theSun = 10000;
                    card.isAvailable = true;
                    card.CD = card.fullCD;
                    Tap(mouse, Centre(card));
                    Require(mouse.theCardOnMouse == card && mouse.theItemOnMouse != null, "E20 touch began on a real seed packet.");
                    Vector2 point = Project(camera, board, column, bottom);
                    Require(safePixels.Contains(point),
                        $"E20 bottom cell {column},{bottom} projects to {point} inside iPad safe area {safePixels}.");
                    Require(RectTransformUtility.RectangleContainsScreenPoint(decoration.rectTransform, point),
                        $"E20 active authored decoration physically overlaps bottom cell {column},{bottom} at {point}.");
                    Require(!TouchSkillRouter.IsPointerOverUI(11, point, out var blocker),
                        $"E20 transparent authored background leaves bottom cell {column},{bottom} at {point} unblocked; hit {blocker?.name} (parent {blocker?.transform.parent?.name}).");
                    Tap(mouse, point);
                    Require(mouse.theMouseColumn == column && mouse.theMouseRow == bottom && PlantAt(board, column, bottom) != null,
                        $"E20 touch plants directly in each bottom cell {column},{bottom}.");
                    directPlacements++;
                }
                Physics2D.SyncTransforms();
                var lastPlant = PlantAt(board, 0, bottom);
                Tap(mouse, Centre(shovel));
                Require(mouse.theItemOnMouse == shovel.gameObject, "E20 actual shovel was picked up.");
                Tap(mouse, Project(camera, board, 0, bottom));
                Require(mouse.theItemOnMouse == null, "E20 a held shovel commits on the bottom row instead of blocking itself.");
                yield return null;
                Require(lastPlant == null || lastPlant.thePlantHealth <= 0, "E20 the bottom plant is removed.");

                // Screen mapping can be refit by a late camera update between frames.
                Canvas.ForceUpdateCanvases();
                glove.CD = 100f;
                glove.avaliable = true;
                Tap(mouse, Centre(glove));
                Require(mouse.theItemOnMouse == glove.gameObject, "E20 actual glove was picked up.");
                Tap(mouse, Project(camera, board, 1, bottom));
                Require(mouse.thePlantOnGlove != null, "E20 glove can target a bottom-row plant directly.");
                Tap(mouse, Project(camera, board, 0, bottom));
                Require(PlantAt(board, 0, bottom) != null && mouse.theItemOnMouse == null, "E20 glove relocates on the bottom row.");

                Object.DestroyImmediate(view);
                view = null;
                Object.DestroyImmediate(board.gameObject);
                board = null;
                camera.pixelRect = savedPixelRect;
                yield return null;
            }
        }
        finally
        {
            if (view != null) Object.DestroyImmediate(view);
            if (board != null) Object.DestroyImmediate(board.gameObject);
            Object.DestroyImmediate(events);
            Object.DestroyImmediate(screen);
            if (previousEvents != null) EventSystem.current = previousEvents;
            GameAPP.canvas = savedCanvas;
            GameAPP.canvasUp = savedCanvasUp;
            GameAPP.theGameStatus = savedStatus;
            GameAPP.theBoardType = savedType;
            GameAPP.theBoardLevel = savedLevel;
            GameAPP.developerMode = savedDev;
            if (savedConfig != null) savedConfig.showBulletDamage = savedDamageOption;
            GameAPP.config = savedConfig;
            camera.pixelRect = savedPixelRect;
            camera.aspect = savedAspect;
            camera.orthographicSize = savedSize;
            camera.transform.position = savedPosition;
        }
        Debug.Log($"[E20 TOUCH LIVE PASS] {directPlacements} direct bottom-row placements, reachable opt-in battle controls, and shovel/glove actions.");
    }

    private static GameObject ActiveButton(InGameUI hud, string name) => hud.GetComponentsInChildren<UIButton>()
        .FirstOrDefault(button => button.name == name)?.gameObject;

    private static void VerifyBattleSwitches(InGameUI authored, Board board, Camera camera)
    {
        int bottom = board.roadNum - 1;
        float rowTop = (Project(camera, board, 0, bottom).y + Project(camera, board, 0, bottom - 1).y) * 0.5f;
        foreach (var control in new[] { authored.ChangeGlove, ActiveButton(authored, "子弹伤害"), ActiveButton(authored, "追踪僵尸") })
        {
            Require(control != null && control.activeInHierarchy, "E20 each enabled battle switch is mounted.");
            var graphic = control.GetComponent<Graphic>();
            var rect = graphic.rectTransform;
            Vector2 bottomEdge = RectTransformUtility.WorldToScreenPoint(null,
                rect.TransformPoint(new Vector2(rect.rect.center.x, rect.rect.yMin + graphic.raycastPadding.y)));
            Vector2 centre = Centre(graphic);
            Require(bottomEdge.y > rowTop, $"E20 {control.name} hit area clears the bottom lawn row.");
            Require(TouchSkillRouter.IsPointerOverUI(11, centre, out var hit) && hit == control,
                $"E20 {control.name} is reachable at {centre}; hit {hit?.name}, depth {graphic.depth}, culled {graphic.canvasRenderer.cull}, rect {rect.rect}, safe area {Screen.safeArea}.");
        }
        for (int column = 0; column < board.SceneLayout.Columns; column++)
            Require(!TouchSkillRouter.IsPointerOverUI(11, Project(camera, board, column, bottom), out var blocker),
                $"E20 enabled switches leave cell {column},{bottom} reachable; hit {blocker?.name}.");
    }

    private static Vector2 Centre(Component component)
    {
        var rect = (RectTransform)component.transform;
        return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
    }

    private static void VerifyControlHit(Component control, InGameUIMgr hud, string label)
    {
        Vector2 center = Centre(control);
        if (TouchSkillRouter.IsPointerOverUI(11, center, out var hit) && hit == control.gameObject) return;
        var hits = new System.Collections.Generic.List<RaycastResult>();
        var events = EventSystem.current;
        events.RaycastAll(new PointerEventData(events) { position = center, pointerId = 11 }, hits);
        var graphic = control.GetComponent<Graphic>();
        Require(false, $"E20 {label} at {center} receives its own touch. Expected {control.name}, hit {hit?.name}, "
            + $"raw hits [{string.Join(", ", hits.Select(result => result.gameObject.name))}], "
            + $"graphic depth {graphic?.depth}, target {graphic?.raycastTarget}, culled {graphic?.canvasRenderer.cull}, "
            + $"HUD size {((RectTransform)hud.transform).rect.size}, screen {Screen.width}x{Screen.height}.");
    }

    private static Vector2 Project(Camera camera, Board board, int column, int row)
    {
        Vector2 world = board.SceneLayout.CellToWorld(column, row);
        return camera.WorldToScreenPoint(world);
    }

    private static Plant PlantAt(Board board, int column, int row) => board.plantArray
        .Where(x => x != null).Select(x => x.GetComponent<Plant>())
        .FirstOrDefault(x => x != null && x.thePlantColumn == column && x.thePlantRow == row && x.thePlantHealth > 0);

    private static void Tap(Mouse mouse, Vector2 point)
    {
        float now = Time.unscaledTime;
        Route.Invoke(mouse, new object[] { 11, TouchPhase.Began, point, 1, now });
        Route.Invoke(mouse, new object[] { 11, TouchPhase.Ended, point, 1, now + 0.02f });
    }
}
