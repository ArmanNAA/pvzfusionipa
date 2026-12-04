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

internal static class Port41Round19ControlTests
{
    private static readonly MethodInfo Route = typeof(Mouse).GetMethod("RouteTouchSample",
        BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly MethodInfo ChangeMode = typeof(GameAPP).GetMethod("OnModeChanging",
        BindingFlags.Static | BindingFlags.NonPublic);
    private const long EditorMemoryBudgetBytes = 1536L * 1024 * 1024;

    public static IEnumerator RunLive()
    {
        var saved = (GameAPP.canvas, GameAPP.canvasUp, GameAPP.board, GameAPP.theGameStatus,
            GameAPP.theBoardType, GameAPP.theBoardLevel, GameAPP.developerMode, Application.targetFrameRate,
            QualitySettings.vSyncCount);
        var camera = Camera.main;
        var savedView = (camera.pixelRect, camera.aspect, camera.orthographicSize, camera.transform.position);
        var lastEvents = EventSystem.current;
        var root = new GameObject("E22 touch canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(EventSystem));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        EventSystem.current = root.GetComponent<EventSystem>();
        GameAPP.canvas = GameAPP.canvasUp = root;
        GameAPP.theBoardType = 0;
        GameAPP.theBoardLevel = -1;
        GameAPP.developerMode = true;
        MobileFrameRate.Apply(MobileFrameRate.Default);
        var simulatedSafe = new Rect(96, 50, 1900, 1440);
        // Screen-space input is routed in the batch window's physical pixels.
        var actualSafe = new Rect(simulatedSafe.x * Screen.width / 2048f, simulatedSafe.y * Screen.height / 1536f,
            simulatedSafe.width * Screen.width / 2048f, simulatedSafe.height * Screen.height / 1536f);
        using var editorViewport = IOSDisplayAdapter.UseEditorViewport(actualSafe, Screen.width, Screen.height);
        int initialSweeps = ModeResourceCleanup.CompletedSweeps;
        long peak = 0;
        int placements = 0;
        Board board = null;
        GameObject view = null;
        try
        {
            Require(Application.targetFrameRate == 120 && QualitySettings.vSyncCount == 0,
                "E22 uses the 120 fps runtime configuration during the touch sweep.");
            foreach (var scene in new[] { SceneType.Day, SceneType.Pool, SceneType.Roof, SceneType.BigPool, SceneType.LongMap })
            {
                GameAPP.theGameStatus = 2;
                Require(SceneCatalog.TryCreateBoard(scene, out board, out string error), $"E22 real {scene} board: {error}");
                GameAPP.theGameStatus = 3;
                view = InitBoard.MountLevelHud(board, root.transform);
                var hud = view.GetComponent<InGameUIMgr>();
                int seedType = scene == SceneType.Roof ? 32 : 0;
                var card = scene == SceneType.Roof ? hud.CreateAndAddCard(seedType, quick: true)
                    : hud.Bottom.GetComponentsInChildren<CardUI>()
                        .FirstOrDefault(candidate => candidate.theSeedType == seedType && !candidate.isExtra);
                Require(card != null && hud.UsesAuthoredHud, $"E22 {scene} uses the authored 4.1 HUD and seed packet.");
                if (!card.isSelected)
                    card.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
                Require(card.isSelected, "E22 the 4.1 deck starts with a selected seed.");
                GameAPP.theGameStatus = 0;
                hud.ShowBattleHud();
                yield return null;

                const float aspect = 4f / 3f;
                float height = Mathf.Min(Screen.height, Screen.width / aspect);
                float width = height * aspect;
                var viewport = new Rect((Screen.width - width) * .5f, (Screen.height - height) * .5f, width, height);
                var safePixels = new Rect(viewport.x + width * simulatedSafe.x / 2048f,
                    viewport.y + height * simulatedSafe.y / 1536f, width * simulatedSafe.width / 2048f,
                    height * simulatedSafe.height / 1536f);
                camera.pixelRect = viewport;
                camera.aspect = aspect;
                bool wide = scene == SceneType.BigPool || scene == SceneType.LongMap;
                var layout = BoardViewportController.ComputeLayout(board.SceneLayout.Bounds, viewport, safePixels, wide);
                camera.orthographicSize = layout.HalfHeight;
                camera.transform.position = new Vector3(layout.HorizontalLimits.y, layout.CenterY, savedView.position.z);
                Require(view.GetComponent<UISafeAreaAdapter>().ApplyViewport(simulatedSafe, 2048, 1536),
                    "E22 the real 4.1 HUD applies a non-symmetric iPad safe area.");
                Canvas.ForceUpdateCanvases();

                var mouse = board.GetComponent<Mouse>();
                var planter = board.GetComponent<CreatePlant>();
                Vector2 seed = Centre(card);
                Require(TouchSkillRouter.IsPointerOverUI(22, seed, out var cardHit) && cardHit == card.gameObject,
                    $"E22 the seed packet remains reachable on {scene} at {seed} in {Screen.width}x{Screen.height}; hit={cardHit?.name}.");
                for (int direction = 0; direction < 2; direction++)
                {
                    int row = direction == 0 ? 0 : board.roadNum - 1;
                    bool drag = direction == 1;
                    var candidates = Enumerable.Range(0, board.SceneLayout.Columns)
                        .Select(column => (column, cell: Project(camera, board, column, row)))
                        .Where(item => safePixels.Contains(item.cell) && board.boxType[item.column, row] != 1
                            && !TouchSkillRouter.IsPointerOverUI(22, item.cell, out _))
                        .OrderBy(item => Mathf.Abs(item.cell.x - safePixels.center.x)).ToArray();
                    Require(candidates.Length != 0, $"E22 {scene} row {row} has a visible, unblocked plantable cell.");
                    var (col, point) = candidates[0];
                    int expectedPlant = seedType;
                    if (scene == SceneType.Roof)
                    {
                        const int potType = (int)MixData.PlantType.Pot;
                        Require(!planter.CheckBox(col, row, seedType) && planter.SetPlant(col, row, potType) != null,
                            "E22 the bare roof rejects the crop and accepts a real flowerpot.");
                        expectedPlant = MixData.data[potType, seedType];
                        Require(expectedPlant == 1125, "E22 the authored roof melon-and-pot recipe is registered.");
                    }
                    else Require(planter.CheckBox(col, row, seedType), $"E22 {scene} can plant at {col},{row}.");
                    board.theSun = 10000;
                    card.isAvailable = true;
                    card.CD = card.fullCD;
                    float now = Time.unscaledTime;
                    RouteTouch(mouse, TouchPhase.Began, seed, 1, now);
                    Require(mouse.theCardOnMouse == card, "E22 a real seed packet is picked up.");
                    if (drag)
                        RouteTouch(mouse, TouchPhase.Moved, Vector2.Lerp(seed, point, .5f), 1, now + .02f);
                    RouteTouch(mouse, TouchPhase.Ended, drag ? point : seed, 1, now + .04f);
                    if (!drag)
                    {
                        RouteTouch(mouse, TouchPhase.Began, point, 1, now + .06f);
                        RouteTouch(mouse, TouchPhase.Ended, point, 1, now + .08f);
                    }
                    Require(mouse.theItemOnMouse == null && mouse.theMouseColumn == col && mouse.theMouseRow == row
                        && board.plantArray.Any(node => node != null && node.TryGetComponent<Plant>(out var plant)
                            && plant.thePlantType == expectedPlant && plant.thePlantColumn == col && plant.thePlantRow == row),
                        $"E22 {scene} real {(drag ? "drag" : "tap")} plants at {col},{row}.");
                    Require(card.CD == 0 && !card.isPickUp, "E22 placement returns the packet and starts its cooldown.");
                    placements++;
                }

                card.isAvailable = true;
                RouteTouch(mouse, TouchPhase.Began, seed, 1, Time.unscaledTime);
                RouteTouch(mouse, TouchPhase.Began, seed, 2, Time.unscaledTime + .02f);
                RouteTouch(mouse, TouchPhase.Ended, seed, 0, Time.unscaledTime + .04f);
                Require(mouse.theCardOnMouse == null && mouse.theItemOnMouse == null,
                    "E22 two fingers cancel the held seed packet.");

                if (scene == SceneType.Day)
                    using (var extra = VerifyConveyorAndMallet(board, view.GetComponent<InGameUI>(), hud, mouse, camera))
                        while (extra.MoveNext()) yield return null;

                peak = Math.Max(peak, MemoryBytes());
                Object.DestroyImmediate(view);
                view = null;
                Object.DestroyImmediate(board.gameObject);
                board = null;
                ChangeMode.Invoke(null, null);
                yield return null;
            }

            GameAPP.theGameStatus = 2;
            GameAPP.theBoardType = (int)LevelType.Challenge;
            GameAPP.theBoardLevel = 122;
            Require(SceneCatalog.TryCreateBoard(SceneType.PVPScaryPot, out board, out string pvpError),
                $"E22 real PVP pot board: {pvpError}");
            var pvpLevel = new PVPScaryPot.PVP();
            pvpLevel.OnBoardAwake(board);
            GameAPP.theGameStatus = 0;
            view = InitBoard.MountLevelHud(board, root.transform);
            pvpLevel.OnBoardStart(board);
            yield return null;
            Physics2D.SyncTransforms();
            var (pot, potPoint) = board.GetComponentsInChildren<ScaryPot>()
                .Select(pot => (pot, collider: pot.GetComponentInChildren<Collider2D>()))
                .Where(item => item.collider != null)
                .Select(item => (item.pot, point: (Vector2)camera.WorldToScreenPoint(item.collider.bounds.center)))
                .FirstOrDefault(item => camera.pixelRect.Contains(item.point)
                    && !TouchSkillRouter.IsPointerOverUI(22, item.point, out _));
            Require(pot != null, "E22 the real PVP mode starts with an interactive authored pot.");
            bool opened = false;
            var cellPots = board.GetComponentsInChildren<ScaryPot>().Where(candidate =>
                candidate.theItemColumn == pot.theItemColumn && candidate.theItemRow == pot.theItemRow).ToArray();
            foreach (var candidate in cellPots)
                candidate.Opened += _ => opened = true;
            var potMouse = board.GetComponent<Mouse>();
            var router = typeof(TouchSkillRouter).GetMethod("Attach", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { camera, potMouse });
            typeof(Mouse).GetField("touchRouter", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(potMouse, router);
            RouteTouch(potMouse, TouchPhase.Began, potPoint, 1, Time.unscaledTime);
            var action = typeof(Mouse).GetField("touchAction", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(potMouse);
            RouteTouch(potMouse, TouchPhase.Ended, potPoint, 1, Time.unscaledTime + .03f);
            float potDeadline = Time.realtimeSinceStartup + 2f;
            while (!opened && Time.realtimeSinceStartup < potDeadline) yield return null;
            Require(opened, $"E22 a real PVP pot at {potPoint} reveals its contents. Captured action={action}, modal={UIModalInput.BlocksWorldInput}, pots at cell={cellPots.Length}, status={GameAPP.theGameStatus}.");
            peak = Math.Max(peak, MemoryBytes());
            Object.DestroyImmediate(view);
            view = null;
            Object.DestroyImmediate(board.gameObject);
            board = null;
            ChangeMode.Invoke(null, null);

            double deadline = Time.realtimeSinceStartupAsDouble + 12;
            while (ModeResourceCleanup.IsBusy && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            var reclaimed = ModeResourceCleanup.AfterLastSweep;
            peak = Math.Max(peak, MemoryBytes());
            Require(!ModeResourceCleanup.IsBusy && ModeResourceCleanup.CompletedSweeps > initialSweeps,
                "E22 actual mode exits schedule and complete unused asset sweeps.");
            Require(peak < EditorMemoryBudgetBytes && reclaimed.UnityBytes + reclaimed.ManagedBytes < EditorMemoryBudgetBytes,
                $"E22 sampled editor allocations use {peak} B of the conservative {EditorMemoryBudgetBytes} B gate.");
            Debug.Log($"[E22 CONTROL PASS] placements={placements} scenes=Day/Pool/Roof/BigPool/LongMap, two-finger cancel, cooldown, conveyor, mallet and PVP pot verified");
            Debug.Log($"[E22 MEMORY PASS] peakCombinedBytes={peak} budgetBytes={EditorMemoryBudgetBytes} postSweepUnityBytes={reclaimed.UnityBytes} postSweepManagedBytes={reclaimed.ManagedBytes} sweeps={ModeResourceCleanup.CompletedSweeps - initialSweeps}");
        }
        finally
        {
            if (view != null) Object.DestroyImmediate(view);
            if (board != null) Object.DestroyImmediate(board.gameObject);
            Object.DestroyImmediate(root);
            if (lastEvents != null) EventSystem.current = lastEvents;
            (GameAPP.canvas, GameAPP.canvasUp, GameAPP.board, GameAPP.theGameStatus,
                GameAPP.theBoardType, GameAPP.theBoardLevel, GameAPP.developerMode, Application.targetFrameRate,
                QualitySettings.vSyncCount) = saved;
            camera.pixelRect = savedView.pixelRect;
            camera.aspect = savedView.aspect;
            camera.orthographicSize = savedView.orthographicSize;
            camera.transform.position = savedView.position;
        }
    }

    private static long MemoryBytes()
    {
        var sample = ModeResourceCleanup.Sample();
        return sample.UnityBytes + sample.ManagedBytes;
    }

    private static System.Collections.Generic.IEnumerator<object> VerifyConveyorAndMallet(
        Board board, InGameUI view, InGameUIMgr hud, Mouse mouse, Camera camera)
    {
        board.boardTag.isConvey = true;
        hud.ShowBattleHud();
        var conveyor = view.ConveyorBelt.GetComponent<ConveyManager>();
        Require(conveyor != null && conveyor.isActiveAndEnabled && !hud.SeedBank.activeSelf,
            "E22 the conveyor-enabled board opens its authored conveyor instead of a regular seed bank.");
        var spawn = typeof(ConveyManager).GetMethod("AddPacket", BindingFlags.Instance | BindingFlags.NonPublic);
        var packet = spawn?.Invoke(conveyor, new object[] { MixData.PlantType.Peashooter }) as CardUI;
        Require(packet != null && conveyor.cardCount == 1 && packet.theSeedCost == 0,
            "E22 the conveyor produces a usable no-cost seed packet.");
        ((RectTransform)packet.transform).anchoredPosition = new Vector2(220f, 0f);
        yield return null;
        Canvas.ForceUpdateCanvases();
        Vector2 packetPoint = Centre(packet);
        Require(TouchSkillRouter.IsPointerOverUI(22, packetPoint, out var hit) && hit == packet.gameObject,
            "E22 the conveyor packet can be reached through the actual GraphicRaycaster.");
        Vector2 dropPoint = Project(camera, board, 4, 2);
        float now = Time.unscaledTime;
        RouteTouch(mouse, TouchPhase.Began, packetPoint, 1, now);
        Require(mouse.theCardOnMouse == packet, "E22 a conveyor packet picks up by touch.");
        RouteTouch(mouse, TouchPhase.Ended, dropPoint, 1, now + .04f);
        Require(conveyor.cardCount == 0 && mouse.theCardOnMouse == null
            && board.plantArray.Any(node => node != null && node.TryGetComponent<Plant>(out var plant)
                && plant.thePlantColumn == 4 && plant.thePlantRow == 2),
            "E22 a successful conveyor drag plants and consumes its packet once.");
        board.boardTag.isConvey = false;
        hud.ShowBattleHud();

        view.HammerBank.SetActive(true);
        var hammer = view.HammerBank.GetComponentInChildren<Hammer>();
        Require(hammer != null, "E22 the authored mallet can be enabled for a mode.");
        yield return null;
        hammer.CD = 0f;
        hammer.avaliable = true;
        Canvas.ForceUpdateCanvases();
        Vector2 handle = Centre(hammer);
        Require(TouchSkillRouter.IsPointerOverUI(22, handle, out var malletHit) && malletHit == hammer.gameObject,
            $"E22 mallet is reachable at {handle}, actual hit: {malletHit?.name}.");
        var victim = board.GetComponent<CreateZombie>().SetZombie(0, 2, 0,
            board.SceneLayout.CellToWorld(6, 2).x)?.GetComponent<Zombie>();
        Require(victim != null, "E22 mallet target spawns on the lawn.");
        Physics2D.SyncTransforms();
        Vector2 strike = Project(camera, board, 6, 2);
        RouteTouch(mouse, TouchPhase.Began, handle, 1, now + .06f);
        Require(mouse.theItemOnMouse == hammer.gameObject, "E22 the authored mallet can be picked up.");
        bool hudBlocksStrike = TouchSkillRouter.IsPointerOverUI(22, strike, out var blocker);
        Require(!hudBlocksStrike,
            $"E22 mallet drop at {strike} is available after holding at {handle}; blocker={blocker?.name}.");
        RouteTouch(mouse, TouchPhase.Ended, strike, 1, now + .10f);
        Require(mouse.theItemOnMouse == null, "E22 mallet release clears the held item immediately.");
        float crushDeadline = Time.realtimeSinceStartup + 2f;
        while (hammer.CD <= 0f && Time.realtimeSinceStartup < crushDeadline) yield return null;
        Require(hammer.CD > 0f && mouse.theItemOnMouse == null && (victim == null || victim.theStatus == 1 || victim.theHealth <= 0),
            $"E22 a mallet drag from {handle} to {strike} hits on AnimCrush and starts cooldown. Cooldown={hammer.CD}, held={mouse.theItemOnMouse?.name}, targetHP={(victim != null ? victim.theHealth : 0)}.");
    }

    private static Vector2 Centre(Component component)
    {
        var rect = (RectTransform)component.transform;
        return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
    }

    private static Vector2 Project(Camera camera, Board board, int col, int row)
    {
        Vector2 world = board.SceneLayout.VisualCellCenter(col, row);
        return camera.WorldToScreenPoint(world);
    }

    private static void RouteTouch(Mouse mouse, TouchPhase phase, Vector2 point, int fingers, float time) =>
        Route.Invoke(mouse, new object[] { 22, phase, point, fingers, time });
}
