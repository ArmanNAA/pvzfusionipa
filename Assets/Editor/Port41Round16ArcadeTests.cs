using System.Collections;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;

public static class Port41Round16ArcadeTests
{
    public static void Run()
    {
        var fruit = Asset<FruitNinjaManager>("fruitninja/NinjaManager");
        var blade = fruit.GetComponentInChildren<FruitBlade>(true);
        Require(blade != null && blade.GetComponent<TrailRenderer>() != null &&
            blade.GetComponent<Collider2D>() != null, "E19 real blade has its trail and collider.");
        Asset<FruitBlade>("fruitninja/Blade");
        Asset<FruitNinjaMenu>("ui/prefabs/FruitNinjaMenu");

        var zuma = Asset<Zuma>("zuma/background/Background");
        var shooter = zuma.GetComponentInChildren<ZumaShooter>(true);
        Require(shooter != null && zuma.ballPrefab.Any(prefab =>
            prefab != null && prefab.TryGetComponent<ZumaBall>(out _) && prefab.GetComponent<Rigidbody2D>() != null),
            "E19 real Zuma world includes a launcher and a physical ball prefab.");
        Require(Asset<BaseMenu>("ui/prefabs/ZumaUI").GetComponentsInChildren<ZumaBtn>(true).Length == 2,
            "E19 real Zuma HUD has pause and exit controls.");
        Require(Asset<JigsawClip>("jigsaw/JigSawClip").jigSprites.Count > 0,
            "E19 real jigsaw piece carries its authored variants.");
        Asset<BaseMenu>("ui/prefabs/JigsawHelpMenu");
        Debug.Log("[E19 ARCADE ASSETS PASS] Authored blade, Zuma world and balls, jigsaw pieces, and their menus.");
    }

    private static T Asset<T>(string path) where T : Component
    {
        var prefab = Resources.Load<GameObject>(path);
        Require(prefab != null && prefab.GetComponent<T>() != null, $"E19 authored {path} loaded as {typeof(T).Name}.");
        foreach (var child in prefab.GetComponentsInChildren<Transform>(true))
            Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0,
                $"E19 {path}/{child.name} missing component.");
        foreach (var text in prefab.GetComponentsInChildren<TMP_Text>(true))
            Require(text.font != null, $"E19 {path}/{text.name} missing font.");
        return prefab.GetComponent<T>();
    }

    public static IEnumerator RunLive()
    {
        var host = new GameObject("M16 arcade test canvas", typeof(Canvas), typeof(GraphicRaycaster));
        host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        GameObject eventObject = null;
        if (EventSystem.current == null) eventObject = new GameObject("M16 arcade events", typeof(EventSystem));
        int returned = 0;
        var camera = Camera.main;
        Vector3 beforeCamera = camera.transform.position;
        float beforeSize = camera.orthographicSize;
        M16ArcadeGestureSession active = null;
        try
        {
            Require(M16ArcadeGestureSession.TryOpen(M16ArcadeMode.Fruit, host.transform, () => returned++,
                out active, out string error), $"E19 fruit launcher {error}");
            yield return null;
            var blade = active.Fruit;
            var bounds = active.Lawn.SceneLayout.Bounds;
            var first = bounds.center;
            var second = bounds.center + Vector2.up;
            Require(blade.BeginStroke(21, first) && blade.BeginStroke(32, second) &&
                blade.ActiveStrokeCount == 2, "E19 two real blade trails own distinct fingers.");
            Require(!blade.MoveStroke(21, first + Vector2.right * 0.001f, 0.016f),
                "E19 tiny displacement stays below the slice velocity.");
            Require(blade.MoveStroke(32, second + Vector2.left * 1f, 0.016f) &&
                blade.TryGetStroke(21, out var primary, out bool primaryCut) && !primaryCut &&
                (primary - first).sqrMagnitude < 0.01f, "E19 one finger's movement does not write the other blade.");
            Require(blade.MoveStroke(21, new Vector2(bounds.xMax + 5f, bounds.yMax + 5f), 0.016f) &&
                blade.TryGetStroke(21, out var edge, out _) && Mathf.Approximately(edge.x, bounds.xMax)
                && Mathf.Approximately(edge.y, bounds.yMax), "E19 fruit sweep clamps to the actual lawn.");
            blade.EndStroke(21);
            var primaryTrail = blade.GetComponent<TrailRenderer>();
            Require(!primaryTrail.emitting && primaryTrail.positionCount == 0 && blade.ActiveStrokeCount == 1,
                "E19 ending one finger clears only its trail.");
            active.ShowHelp();
            Require(UIModalInput.BlocksWorldInput && blade.ActiveStrokeCount == 0,
                "E19 real fruit menu clears all blade input.");
            active.CloseHelp();
            active.Close();
            yield return null;

            Require(M16ArcadeGestureSession.TryOpen(M16ArcadeMode.Zuma, host.transform, () => returned++,
                out active, out error), $"E19 Zuma launcher {error}");
            yield return null;
            var shooter = active.Shooter;
            var zuma = shooter.GetComponentInParent<Zuma>();
            var map = zuma.GetComponent<MapConfig>();
            var firstBall = zuma.ballSegmentList.FirstOrDefault();
            Require(map != null && firstBall != null && !zuma.gameOver && firstBall.progress < 1f
                && Vector3.Distance(firstBall.transform.position, map.GetPosition(firstBall.progress)) < 0.01f,
                "E19 the opening ball stays on the authored Zuma path.");
            float inputDeadline = Time.realtimeSinceStartup + 3f;
            while ((UIModalInput.BlocksWorldInput || shooter.AimPointer.HasValue
                || EvolutionCardPanel.IsOpen || EvolutionModePanel.IsOpen
                || GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame || Time.timeScale <= 0f)
                && Time.realtimeSinceStartup < inputDeadline)
                yield return null;
            Vector2 center = shooter.transform.position;
            bool beganAim = shooter.BeginAim(43, center + Vector2.right * 2f);
            Require(beganAim && shooter.AimVisible && !shooter.MoveAim(44, center + Vector2.up),
                $"E19 real aim line owns its beginning pointer. Began={beganAim}, visible={shooter.AimVisible}, "
                + $"owner={shooter.AimPointer}, status={GameAPP.theGameStatus}, timeScale={Time.timeScale}, "
                + $"modal={UIModalInput.BlocksWorldInput}, cardPanel={EvolutionCardPanel.IsOpen}, "
                + $"modePanel={EvolutionModePanel.IsOpen}, gameOver={Zuma.Instance?.gameOver}.");
            Require(shooter.MoveAim(43, center + Vector2.down * 2f) &&
                Vector2.Dot(shooter.AimDirection, Vector2.down) > 0.99f, "E19 drag rotates the real aim line.");
            Require(!shooter.ReleaseAim(44, center + Vector2.down) &&
                shooter.ReleaseAim(43, center + Vector2.down * 2f) && !shooter.AimVisible &&
                shooter.shootBallList.Count == 1 && shooter.shootBallList[0].rb.velocity.y < -1f,
                "E19 matching release launches an authored projectile.");
            var pause = host.GetComponentsInChildren<ZumaBtn>().First(x => x.btnType == 0).GetComponent<Button>();
            Require(shooter.BeginAim(45, center + Vector2.right), "E19 aim can restart following a shot.");
            pause.onClick.Invoke();
            Require(!shooter.AimPointer.HasValue && !shooter.AimVisible &&
                GameAPP.theGameStatus == (int)GameAPP.GameStatus.Pause,
                "E19 real pause control clears and blocks aim.");
            pause.onClick.Invoke();
            Require(shooter.BeginAim(46, center + Vector2.right), "E19 real resume control allows a new pointer.");
            active.Close();
            yield return null;
            Require(Zuma.Instance == null && ZumaShooter.Instance == null, "E19 Zuma runtime releases scene ownership.");

            Require(M16ArcadeGestureSession.TryOpen(M16ArcadeMode.Jigsaw, host.transform, () => returned++,
                out active, out error), $"E19 jigsaw launcher {error}");
            yield return null;
            var puzzle = active.Jigsaw;
            var piece = puzzle.jigsawClips[0];
            Vector2 tray = piece.transform.position;
            Vector2 cell = active.Lawn.SceneLayout.CellToWorld(2, 2);
            Require(puzzle.BeginDrag(51, piece, tray) && !puzzle.Drag(52, cell) &&
                puzzle.Drag(51, cell + new Vector2(0.15f, -0.15f)) && !puzzle.EndDrag(52, cell) &&
                puzzle.EndDrag(51, cell + new Vector2(0.15f, -0.15f)),
                "E19 only the originating touch can drag and drop a piece.");
            Require(piece.theColumn == 2 && piece.theRow == 2 &&
                ((Vector2)piece.transform.position - cell).sqrMagnitude < 0.001f,
                "E19 real piece snaps to the live world cell center.");
            Require(puzzle.BeginDrag(53, piece, cell) && puzzle.Drag(53, cell + Vector2.one * 50f) &&
                !puzzle.EndDrag(53, cell + Vector2.one * 50f) &&
                ((Vector2)piece.transform.position - cell).sqrMagnitude < 0.001f && !puzzle.DragPointer.HasValue,
                "E19 invalid drop returns to the original position and releases ownership.");
            Require(puzzle.BeginDrag(54, piece, cell) && puzzle.Drag(54, cell + Vector2.up),
                "E19 a snapped piece remains reusable.");
            active.ShowHelp();
            Require(UIModalInput.BlocksWorldInput && !puzzle.DragPointer.HasValue &&
                ((Vector2)piece.transform.position - cell).sqrMagnitude < 0.001f,
                "E19 actual jigsaw help cancels and restores an in-flight piece.");
            active.Close();
            yield return null;
            Require(returned == 3 && M16ArcadeGestureSession.Current == null && JigsawManager.Instance == null &&
                GameAPP.board == null && camera.transform.position == beforeCamera &&
                Mathf.Approximately(camera.orthographicSize, beforeSize),
                "E19 all three transitions restore the original session and camera.");
        }
        finally
        {
            if (active != null) active.Close();
            if (eventObject != null) Object.DestroyImmediate(eventObject);
            Object.DestroyImmediate(host);
        }
        Debug.Log("[E19 ARCADE LIVE PASS] Real independent fruit trails, Zuma aim and physical launch, and jigsaw snap and rollback.");
    }
}
