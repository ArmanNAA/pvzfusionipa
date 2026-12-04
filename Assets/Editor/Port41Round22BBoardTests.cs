using System;
using System.Collections;
using GameLevel.Scene;
using UnityEngine;
using UnityEngine.EventSystems;
using static Port41EngineeringTests;
using SceneFactory = GameLevel.Scene.SceneManager;

public static class Port41Round22BBoardTests
{
    private static readonly SceneType[] Scenes = { SceneType.Day, SceneType.Pool, SceneType.Roof };
    private static readonly float[] TouchFractions = { 0.125f, 0.5f, 0.875f };

    public static void Run()
    {
        int samples = 0;
        foreach (var type in Scenes)
        {
            var prefab = Resources.Load<GameObject>(SceneFactory.GetBackgroundPath(type));
            Require(prefab != null, $"E25B loads the authored {type} background.");
            var layout = SceneFactory.CreateLayout(type, prefab);
            Require(layout.Rows == (type == SceneType.Pool ? 6 : 5), $"E25B checks all authored {type} rows.");
            for (int row = 0; row < layout.Rows; row++)
            for (int column = 0; column < layout.Columns; column++)
            {
                float x = layout.WorldX(column);
                Vector2 foot = layout.CellToWorld(column, row);
                if (type != SceneType.Roof)
                {
                    float expectedY = 2.30f - row * (type == SceneType.Pool ? 1.45f : 1.67f);
                    Require(Mathf.Abs(foot.y - expectedY) < 0.0001f,
                        $"E25B keeps {type} actor feet at ({column}, {row}) Y={expectedY}.");
                }
                else
                    Require(Mathf.Abs(foot.y - layout.HeightAtX(row, x)) < 0.0001f,
                        $"E25B keeps roof actor feet following the authored incline at ({column}, {row}).");

                VisibleGrassStrip(type, x, row, out float bottom, out float top);
                foreach (float fraction in TouchFractions)
                {
                    var point = new Vector2(x, Mathf.Lerp(bottom, top, fraction));
                    Require(layout.NearestRow(point) == row
                        && layout.TryWorldToCell(point, out int actualColumn, out int actualRow)
                        && actualColumn == column && actualRow == row,
                        $"E25B {type} authored strip at {point} resolves ({column}, {row}).");
                    samples++;
                }
            }
        }
        Debug.Log($"[E25B BOARD PASS] {samples} authored strip samples across Day, Pool and both Roof slopes. Actor feet retained.");
    }

    public static IEnumerator RunLive(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        Require(IOSDisplayAdapter.UsesLetterbox && camera == Camera.main
            && EventSystem.current.currentInputModule is StandaloneInputModule module && module.inputOverride == input,
            "E25B sends physical touch samples through the level0 camera and original EventSystem.");
        int allSamples = 0;
        int allPartialCells = 0;
        try
        {
            foreach (var type in Scenes)
            {
                UIMgr.EnterMainMenu();
                yield return null;
                yield return null;
                GameAPP.canvas.GetComponentInChildren<MainMenu>().gameObject.SetActive(false);

                Require(SceneFactory.TryCreateBoard(type, out var board, out string error),
                    $"E25B starts the authored {type} board: {error}");
                GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
                var hud = InitBoard.MountLevelHud(board, GameAPP.canvas.transform)?.GetComponent<InGameUIMgr>();
                Require(hud != null && hud.CreateAndAddCard(0, quick: true) != null,
                    $"E25B {type} has its real seed bank.");
                yield return null;
                yield return null;
                Canvas.ForceUpdateCanvases();

                var layout = board.SceneLayout;
                var mouse = board.GetComponent<Mouse>();
                var controller = camera.GetComponent<BoardViewportController>();
                Require(mouse != null && controller != null && controller.IsTrackingLayout,
                    $"E25B {type} has a tracked camera and live Mouse input.");
                Require(Mathf.Abs(camera.transform.position.y) < 0.0001f && Mathf.Abs(camera.orthographicSize - 5f) < 0.0001f
                    && camera.transform.position.x >= 0.5f && camera.transform.position.x <= 1f,
                    $"E25B {type} centered authored frame, camera={camera.transform.position}, size={camera.orthographicSize}.");
                float bottomEdge = camera.ViewportToWorldPoint(new Vector3(0.5f, 0f)).y;
                float topEdge = camera.ViewportToWorldPoint(new Vector3(0.5f, 1f)).y;
                Require(Mathf.Abs(bottomEdge + 5f) < 0.0001f && Mathf.Abs(topEdge - 5f) < 0.0001f,
                    $"E25B {type} fits the authored ten-unit background height without bottom void.");
                var bank = (RectTransform)hud.SeedBank.transform;
                var corners = new Vector3[4];
                bank.GetWorldCorners(corners);
                float seedBottom = Mathf.Min(camera.WorldToScreenPoint(corners[0]).y, camera.WorldToScreenPoint(corners[3]).y);
                float grassTop = camera.WorldToScreenPoint(new Vector3(0f, type == SceneType.Roof ? 4f : 3.70f)).y;
                Require(seedBottom > grassTop,
                    $"E25B {type} seed bank bottom {seedBottom:F2}px stays above grass top {grassTop:F2}px.");

                int samples = 0;
                int partialCells = 0;
                for (int row = 0; row < layout.Rows; row++)
                {
                    bool begun = false;
                    Vector2 screen = default;
                    for (int column = 0; column < layout.Columns; column++)
                    {
                        float x = layout.WorldX(column);
                        VisibleGrassStrip(type, x, row, out float bottom, out float top);
                        if (bottom < bottomEdge || top > topEdge) partialCells++;
                        // The steep left roof edge has a few bottom strips cut by
                        // the fixed camera. Exercise the actual visible part only.
                        bottom = Mathf.Max(bottom, bottomEdge);
                        top = Mathf.Min(top, topEdge);
                        Require(top > bottom, $"E25B {type} exposes a touchable strip at ({column}, {row}).");
                        foreach (float fraction in TouchFractions)
                        {
                            screen = camera.WorldToScreenPoint(new Vector3(x, Mathf.Lerp(bottom, top, fraction), 0f));
                            Require(camera.pixelRect.Contains(screen)
                                && controller.TryScreenToCell(screen, out int hitColumn, out int hitRow)
                                && hitColumn == column && hitRow == row,
                                $"E25B {type} live projection reaches ({column}, {row}) at {screen}.");
                            if (!begun)
                            {
                                input.Begin(screen);
                                begun = true;
                            }
                            else input.Move(screen);
                            yield return null;
                            Require(mouse.theMouseColumn == column && mouse.theMouseRow == row,
                                $"E25B {type} touch expected ({column}, {row}) but got ({mouse.theMouseColumn}, {mouse.theMouseRow}).");
                            samples++;
                        }
                    }
                    input.End(screen);
                    yield return null;
                    input.Release();
                    yield return null;
                }

                if (type == SceneType.Day)
                {
                    var entrant = board.createZombie.SetZombie(0, 0, 0, 9.9f)?.GetComponent<Zombie>();
                    Require(entrant != null && Mathf.Abs(entrant.shadow.transform.position.x - 9.9f) < 0.0001f
                        && camera.WorldToViewportPoint(entrant.shadow.transform.position).x > 1f,
                        "E25B the explicit 9.9 entrance is preserved beside the fixed frame.");
                    float health = entrant.theHealth;
                    entrant.TakeDamage(0, 20);
                    Require(entrant.theHealth == health, "E25B a still-hidden entrant is protected.");
                    entrant.transform.position += Vector3.left * 0.1f;
                    entrant.TakeDamage(0, 20);
                    Require(entrant.theHealth < health, "E25B protection clears when the entrant reaches the visible field.");
                }

                allSamples += samples;
                allPartialCells += partialCells;
                capture?.Invoke($"r22b-camera-{type.ToString().ToLowerInvariant()}.png");
                Debug.Log($"[E25B BOARD LIVE] {type}: {samples} touch samples, {partialCells} partially visible cells, seed bank clearance {seedBottom - grassTop:F2}px.");
            }
        }
        finally
        {
            input.Release();
            UIMgr.EnterMainMenu();
        }
        yield return null;
        Debug.Log($"[E25B BOARD LIVE PASS] {allSamples} real touch samples across Day, Pool and Roof. {allPartialCells} partially visible cells sampled inside the viewport.");
    }

    private static void VisibleGrassStrip(SceneType type, float x, int row, out float bottom, out float top)
    {
        float step;
        if (type == SceneType.Roof)
        {
            top = x > 1.5f ? 4.0f : 1.6f + 0.22f * x + 0.5f;
            step = x > 1.5f ? 1.45f : 1.4f;
        }
        else
        {
            top = 3.70f;
            step = type == SceneType.Pool ? 1.45f : 1.67f;
        }
        top -= row * step;
        bottom = top - step;
    }
}
