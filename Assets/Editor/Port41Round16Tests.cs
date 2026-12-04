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

public static class Port41Round16Tests
{
    private static readonly string[] Menus =
    {
        "FruitNinjaMenu", "ZumaUI", "JigsawHelpMenu", "ScratchOffMenu", "HuaLunHUD", "RhythmGameChartEditorUI"
    };

    public static void TestE19()
    {
        TestLayouts();
        Port41Round16ArcadeTests.Run();
        Port41Round16GestureTests.Run();
        Port41Round16GraphicsTests.Run();
        Debug.Log("[E19 PASS] Authored M16 worlds and menus, touch routing, scratch resources, and iOS Metal.");
    }

    public static IEnumerator RunLive() => Port41Round4PlayRunner.RunSuites(16,
        ("Arcade touch gestures", Port41Round16ArcadeTests.RunLive()),
        ("Grid touch gestures", Port41Round16GestureTests.RunLive()),
        ("Scratch Metal and animated assets", Port41Round16GraphicsTests.RunLive()),
        ("Title navigation and mode memory", TestModeCycles()),
        ("Round 17 real gameplay verification", Port41Round17RealGameplayTests.RunLive()));

    private static void TestLayouts()
    {
        var host = new GameObject("E19 viewport", typeof(Canvas));
        var rect = (RectTransform)host.transform;
        try
        {
            foreach (string menu in Menus)
            {
                var prefab = Resources.Load<GameObject>("ui/prefabs/" + menu);
                Require(prefab != null && prefab.GetComponent<BaseMenu>() != null, $"E19 authored menu {menu}.");
                foreach (var child in prefab.GetComponentsInChildren<Transform>(true))
                    Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0,
                        $"E19 {menu}/{child.name} retains every component.");
                foreach (var text in prefab.GetComponentsInChildren<TMP_Text>(true))
                    Require(text.font != null, $"E19 {menu}/{text.name} retains its assigned font.");
                var instance = Object.Instantiate(prefab, host.transform, false);
                instance.SetActive(true);
                var adapter = UISafeAreaAdapter.Attach(instance);
                ValidateViewport(adapter, rect, 2732, 2048, new Rect(0, 30, 2732, 1988));
                ValidateViewport(adapter, rect, 2048, 1536, new Rect(68, 23, 1939, 1481));
                ValidateViewport(adapter, rect, 1920, 1080, new Rect(77, 26, 1803, 1026));
                Object.DestroyImmediate(instance);
            }
            Require(Mathf.Approximately(UISafeAreaAdapter.TouchTargetPixels(264f), 88f),
                "E19 Retina touch targets resolve to 88 pixels.");
        }
        finally
        {
            Object.DestroyImmediate(host);
        }
        Debug.Log("[E19 VIEWPORT PASS] Six authored menus, symmetric and asymmetric 4:3 SafeArea, 16:9 and an 88px Retina target.");
    }

    private static void ValidateViewport(UISafeAreaAdapter adapter, RectTransform parent, int width, int height, Rect safe)
    {
        parent.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        parent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        Require(adapter.ApplyViewport(safe, width, height), $"E19 layout of {adapter.name} at {width} x {height}.");
        if (!adapter.TryGetInteractiveBounds(out Rect controls)) return;
        Vector2 origin = parent.rect.min;
        Require(controls.xMin >= origin.x + safe.xMin - 2 && controls.xMax <= origin.x + safe.xMax + 2
            && controls.yMin >= origin.y + safe.yMin - 2 && controls.yMax <= origin.y + safe.yMax + 2,
            $"E19 {adapter.name} keeps interactive controls inside its authored safe area at {width} x {height}.");
    }

    private static IEnumerator TestModeCycles()
    {
        Require(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Metal, "E19 live frame and render texture tests require Metal.");
        string sandbox = Port41VerificationPaths.Scratch("E19-modes-" + Guid.NewGuid().ToString("N"));
        using var profile = EvolutionSaveProfiles.UseTestDirectory(sandbox);
        using var chessProfile = AutoChess.AutoChessSaveSystem.UseTestSaveDirectory(Path.Combine(sandbox, "AutoChessSaves"));
        var host = new GameObject("E19 live title canvas", typeof(Canvas), typeof(GraphicRaycaster), typeof(EventSystem));
        host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var previousTarget = Application.targetFrameRate;
        var previousVSync = QualitySettings.vSyncCount;
        var camera = Camera.main;
        var originalPosition = camera.transform.position;
        var originalSize = camera.orthographicSize;
        Action close = null;
        EvolutionCardPanel panel = null;
        int scratchBaseline = ScratchCell.ActiveMaskCount;
        long scratchBytesBaseline = ScratchCell.ActiveMaskBytes;
        int listeners = EventManager.ActiveListenerCount;
        int initialSweeps = ModeResourceCleanup.CompletedSweeps;
        var requestSweep = typeof(ModeResourceCleanup).GetMethod("Request", BindingFlags.Static | BindingFlags.NonPublic);
        Require(requestSweep != null, "E19 uses the runtime's coalesced asset release path.");
        int visits = 0;
        var frames = new List<float>(128);
        ModeResourceCleanup.MemorySample first = default, last = default;

        try
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 120;
            var title = Object.Instantiate(Resources.Load<GameObject>("ui/MainMenu/MainMenuFHD"), host.transform, false);
            UISafeAreaAdapter.Attach(title);
            M16ModeMenuEntry.Attach(title);
            var entry = title.transform.Find("小游戏")?.GetComponent<Button>();
            Require(entry != null, "E19 gameplay modes are reachable from the real title.");
            // A just-closed mode blocks that frame's pointer, as it does on the device.
            yield return null;
            Require(GameAPP.board == null && UIModalInput.CanReceive(entry),
                "E19 the title receives input after the previous modal releases its touch.");
            var pointer = new PointerEventData(host.GetComponent<EventSystem>())
            {
                button = PointerEventData.InputButton.Left, pointerId = 0
            };
            entry.OnPointerClick(pointer);
            yield return null;
            panel = Object.FindObjectOfType<EvolutionCardPanel>();
            Require(panel != null && panel.ResultCount == Enum.GetValues(typeof(M16ModeMenuEntry.Mode)).Length,
                "E19 actual title lists all nine destinations.");
            panel.Close();
            yield return null;
            var owner = title.GetComponent<BaseMenu>() ?? title.AddComponent<BaseMenu>();
            var modes = (M16ModeMenuEntry.Mode[])Enum.GetValues(typeof(M16ModeMenuEntry.Mode));

            for (int cycle = 0; cycle < 3; cycle++)
            {
                if (cycle != 1)
                {
                    Require(M16BoardPreview.TryOpen(SceneType.Day, host.transform, null, out var lawn, out string error),
                        $"E19 actual ordinary board on mode switch: {error}");
                    close = lawn.Close;
                    yield return null;
                    close();
                    close = null;
                    visits++;
                    yield return null;
                }

                GameObject shootingMenu = owner.gameObject;
                Require(ShootingManager.TryBeginTouchSession(host.transform, null, out var shooter, out string shootingError),
                    $"E19 the real M15 shooting arena survives M16 switch: {shootingError}");
                shootingMenu.SetActive(false);
                close = () => { if (shooter != null) shooter.CloseTouchSession(); };
                yield return null;
                close();
                close = null;
                shootingMenu.SetActive(true);
                visits++;
                yield return null;
                yield return null;

                owner.PushMenuUp("GardenUI");
                var garden = host.GetComponentInChildren<ZenGarden.GardenUI>();
                Require(garden != null, "E19 real garden HUD opens from the shared menu stack.");
                close = garden.PopMenu;
                yield return null;
                yield return null;
                Require(GardenTouchSession.Current != null, "E19 garden acquired the authored world.");
                close();
                close = null;
                visits++;
                yield return null;
                yield return null;

                foreach (var mode in modes)
                {
                    Require(M16ModeMenuEntry.TryLaunch(owner, mode, out close, out string error),
                        $"E19 {mode} mode opens and becomes interactive: {error}");
                    yield return null;
                    yield return null;
                    if (mode == M16ModeMenuEntry.Mode.Scratch)
                    {
                        var cell = host.GetComponentInChildren<ScratchCell>();
                        Require(cell != null, "E19 scratch transition mounts real mask cells.");
                        cell.DrawAtUV(new Vector2(0.5f, 0.5f));
                        Require(ScratchCell.ActiveMaskCount > scratchBaseline, "E19 scratch allocates a real temporary mask.");
                    }
                    for (int sample = 0; sample < 4; sample++)
                    {
                        yield return null;
                        if (cycle > 0) frames.Add(Time.unscaledDeltaTime * 1000f);
                    }
                    close();
                    close = null;
                    visits++;
                    yield return null;
                    yield return null;
                    Require(owner.isActiveAndEnabled && Board.Instance == null && GameAPP.board == null
                        && GardenTouchSession.Current == null && EventManager.ActiveListenerCount == listeners,
                        $"E19 {mode} closes without retaining board, garden or event subscriptions.");
                    Require(ScratchCell.ActiveMaskCount == scratchBaseline && ScratchCell.ActiveMaskBytes == scratchBytesBaseline,
                        $"E19 {mode} leaves no scratch render target owned by a closed menu.");
                }
                // Flush coalesced requests between repeated passes, after normal Destroy has retired the modes.
                requestSweep.Invoke(null, new object[] { false });
                double deadline = Time.realtimeSinceStartupAsDouble + 15;
                while (ModeResourceCleanup.IsBusy && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;
                Require(!ModeResourceCleanup.IsBusy, "E19 mode resource reclamation finishes within the test deadline.");
                last = ModeResourceCleanup.AfterLastSweep;
                if (cycle == 0) first = last;
            }

            const int MiB = 1024 * 1024;
            Require(first.ManagedBytes > 0 && last.ManagedBytes <= first.ManagedBytes + 64L * MiB
                && first.UnityBytes > 0 && last.UnityBytes <= first.UnityBytes + 192L * MiB,
                $"E19 retained memory stayed outside bounds. Managed {first.ManagedBytes} -> {last.ManagedBytes}, Unity {first.UnityBytes} -> {last.UnityBytes}.");
            frames.Sort();
            float budget = 1000f / 60f;
            Require(frames.Count >= 72 && frames[frames.Count / 2] > 0f, "E19 records moving-frame timings after warm-up.");
            float p50 = frames[frames.Count / 2], p95 = frames[Mathf.CeilToInt(frames.Count * .95f) - 1];
            int inBudget = frames.Count(ms => ms <= budget);
            int sweeps = ModeResourceCleanup.CompletedSweeps - initialSweeps;
            Require(sweeps > 0, "E19 verified the real coalesced asset sweep.");
            Debug.Log($"[E19 MODES LIVE PASS] visits={visits} sweeps={sweeps} managed={first.ManagedBytes}->{last.ManagedBytes}"
                + $" unity={first.UnityBytes}->{last.UnityBytes} frames={frames.Count} p50_ms={p50:F2} p95_ms={p95:F2}"
                + $" within_60fps_budget={inBudget}/{frames.Count} scratch_masks={ScratchCell.ActiveMaskCount}.");
        }
        finally
        {
            close?.Invoke();
            if (panel != null) panel.Close();
            if (GameAPP.board != null) Object.DestroyImmediate(GameAPP.board);
            Object.DestroyImmediate(host);
            camera.transform.position = originalPosition;
            camera.orthographicSize = originalSize;
            QualitySettings.vSyncCount = previousVSync;
            Application.targetFrameRate = previousTarget;
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }
    }
}
