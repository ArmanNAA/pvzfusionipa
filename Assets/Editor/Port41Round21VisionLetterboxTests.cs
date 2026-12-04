using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;

public static class Port41Round21VisionLetterboxTests
{
    private static readonly Rect ExactIPad = new Rect(0f, .125f, 1f, .75f);

    public static void Run()
    {
        foreach (var size in new[] { new Vector2Int(2048, 1536), new Vector2Int(2732, 2048), new Vector2Int(2560, 1080) })
        {
            var full = new Rect(0, 0, size.x, size.y);
            var view = IOSDisplayAdapter.ComputeViewport(full, size.x, size.y);
            Require(Mathf.Abs(view.width * size.x / (view.height * size.y) - 16f / 9f) < .0001f,
                "E24 each iPad or wider iPhone has a true 16:9 viewport.");
            Require(Vector2.Distance(view.center, new Vector2(.5f, .5f)) < .0001f,
                "E24 the centered viewport preserves symmetrical bars on full-safe devices.");
            if (size.x == 2048) Require(view == ExactIPad, "E24 the 2048×1536 fit leaves exactly 12.5% black per side vertically.");
            if (size.x == 2560) Require(view.width < 1f && Mathf.Approximately(view.height, 1f), "E24 wider screens are pillarboxed.");
        }
        var phone = IOSDisplayAdapter.ComputeViewport(new Rect(103, 21, 2390, 1035), 2560, 1080);
        Require(phone.xMin * 2560 >= 102.99f && phone.xMax * 2560 <= 2493.01f
            && phone.yMin * 1080 >= 20.99f && phone.yMax * 1080 <= 1056.01f,
            "E24 a dock or cutout stays outside the authored game viewport.");
        Port41Round21RecognitionTests.Run();
        Debug.Log("[E24 PASS] Exact 16:9 fit for both iPad sizes, wide iPhone and inset device.");
    }

    public static IEnumerator RunLive() => Port41Round20RealTouchTests.RunLetterbox();

    internal static IEnumerator VerifyDisplays(Camera camera, RenderTexture outer, Texture2D pixels)
    {
        var clear = GetClearCamera();
        Require(clear != null && clear.depth == -100f && clear.enabled && clear.cullingMask == 0
            && clear.rect == new Rect(0f, 0f, 1f, 1f)
            && clear.clearFlags == CameraClearFlags.SolidColor && clear.backgroundColor == Color.black
            && clear.GetComponent<AudioListener>() == null, "E24 the actual game created a pure black, camera-only backdrop.");
        VerifyCameraAndCanvases(camera, outer.width, outer.height, ExactIPad);
        Capture(camera, outer, pixels, "00-mainmenu.png");

        var bigTarget = new RenderTexture(2732, 2048, 24, RenderTextureFormat.ARGB32);
        var bigPixels = new Texture2D(2732, 2048, TextureFormat.RGB24, false);
        try
        {
            Require(bigTarget.Create(), "E24 can create the second iPad framebuffer.");
            using (IOSDisplayAdapter.UseEditorViewport(new Rect(0, 20, 2732, 2008), 2732, 2048, dpi: 264f, letterbox: true))
            {
                camera.targetTexture = bigTarget;
                yield return null;
                yield return null;
                VerifyCameraAndCanvases(camera, bigTarget.width, bigTarget.height, ExactIPad);
                Capture(camera, bigTarget, bigPixels, null);
            }
        }
        finally
        {
            camera.targetTexture = outer;
            clear.targetTexture = outer;
            bigTarget.Release();
            Object.DestroyImmediate(bigTarget);
            Object.DestroyImmediate(bigPixels);
        }
        yield return null;
        yield return null;
        Debug.Log("[E24 LETTERBOX PASS] Actual level0 camera and both scene canvases fit 2048×1536 and 2732×2048; all sampled bar pixels are black.");
    }

    private static void VerifyCameraAndCanvases(Camera camera, int width, int height, Rect expected)
    {
        Require(Vector2.Distance(camera.rect.position, expected.position) < .001f
            && Vector2.Distance(camera.rect.size, expected.size) < .001f && Mathf.Abs(camera.aspect - 16f / 9f) < .0001f,
            $"E24 real {width}×{height} camera viewport matches centered 16:9: {camera.rect}.");
        foreach (var gameObject in new[] { GameAPP.canvas, GameAPP.canvasUp })
        {
            var canvas = gameObject.GetComponent<Canvas>();
            var scale = gameObject.GetComponent<CanvasScaler>();
            Require(canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera == camera
                && scale.referenceResolution == new Vector2(1920, 1080)
                && Mathf.Abs(canvas.scaleFactor - camera.pixelRect.width / 1920f) < .01f,
                $"E24 actual {canvas.name} uses the authored viewport scale at {width}×{height}.");
            var size = ((RectTransform)gameObject.transform).rect.size;
            Require(Mathf.Abs(size.x / size.y - 16f / 9f) < .015f,
                $"E24 {canvas.name} is 16:9 in authored units: {size}.");
        }
    }

    internal static void Capture(Camera camera, RenderTexture outer, Texture2D pixels, string file,
        string screenshotDirectory = null, string screenshotSuite = null)
    {
        if (file != null && Port41Round22ModeTests.Running) Port41Round22ModeTests.AuditFrame(camera, file);
        var clear = GetClearCamera();
        Require(clear != null, "E24 captures the production clear camera.");
        Rect savedRect = camera.rect;
        float savedAspect = camera.aspect;
        Rect area = camera.pixelRect;
        int width = Mathf.RoundToInt(area.width), height = Mathf.RoundToInt(area.height);
        int x = Mathf.RoundToInt(area.x), y = Mathf.RoundToInt(area.y);
        var prior = RenderTexture.active;
        var inner = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
        try
        {
            // Camera.Render to a target texture renders its entire destination. Render
            // the actual scene and clear camera separately, then present using the
            // same production camera pixel rectangle as the normal display path.
            clear.targetTexture = outer;
            clear.Render();
            camera.targetTexture = inner;
            camera.rect = new Rect(0, 0, 1, 1);
            camera.aspect = 16f / 9f;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            Graphics.CopyTexture(inner, 0, 0, 0, 0, width, height, outer, 0, 0, x, y);
            RenderTexture.active = outer;
            pixels.ReadPixels(new Rect(0, 0, outer.width, outer.height), 0, 0, false);
            pixels.Apply(false);
            foreach (var sample in new[] { new Vector2Int(10, 10), new Vector2Int(outer.width / 2, 10),
                new Vector2Int(10, outer.height - 11), new Vector2Int(outer.width / 2, outer.height - 11) })
                Require(pixels.GetPixel(sample.x, sample.y) == Color.black, $"E24 opaque black output pixel at {sample}.");
            Require(pixels.GetPixels32().Any(pixel => pixel.r != 0 || pixel.g != 0 || pixel.b != 0),
                "E24 the inner screenshot renders genuine content.");
            if (file != null)
            {
                string path = screenshotDirectory ?? (Port41Round22ModeTests.Running
                    ? Port41Round22ModeTests.ScreenshotDirectory
                    : Environment.GetEnvironmentVariable("PORT41_E24_CAPTURE_ROOT")
                        ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../Codex_Runs/R21_Screenshots")));
                Directory.CreateDirectory(path);
                File.WriteAllBytes(Path.Combine(path, file), pixels.EncodeToPNG());
                string suite = screenshotSuite ?? (screenshotDirectory != null ? "E26" : Port41Round22ModeTests.Running ? "E25" : "E24");
                Debug.Log($"[{suite} SCREENSHOT] {file}");
            }
        }
        finally
        {
            camera.targetTexture = outer;
            camera.rect = savedRect;
            camera.aspect = savedAspect;
            RenderTexture.active = prior;
            RenderTexture.ReleaseTemporary(inner);
            Canvas.ForceUpdateCanvases();
        }
    }

    private static Camera GetClearCamera() => GameAPP.gameAPP.GetComponent<IOSDisplayAdapter>().ClearCamera;

    internal static IEnumerator VerifySecondaryModes(Camera camera, RenderTexture target, Texture2D pixels)
    {
        UIMgr.EnterMainMenu();
        yield return null;
        yield return null;
        var prefab = Resources.Load<GameObject>("ui/prefabs/AbyssLotteryMenu");
        Require(prefab != null, "E24 has the authored Abyss lottery.");
        var lottery = Object.Instantiate(prefab, GameAPP.canvas.transform, false).GetComponent<GameLevel.Abyss.AbyssLotteryMenu>();
        Require(lottery != null, "E24 loads the actual lottery controller.");
        lottery.gameObject.SetActive(true);
        yield return null;
        yield return null;
        var pools = lottery.GetComponentsInChildren<TheButton>()
            .Count(button => button.name.StartsWith("Pool_", StringComparison.Ordinal));
        var cards = lottery.plantContainer.GetComponentsInChildren<TheCard>()
            .Count(card => card.gameObject.activeInHierarchy);
        Require(pools == 24 && cards > 0, $"E24 the real lottery has 24 populated pool controls and loaded plant cards ({pools}/{cards}).");
        Capture(camera, target, pixels, "08-abyss-lottery.png");
        lottery.PopMenu();
        yield return null;
        yield return null;

        var title = GameAPP.canvas.GetComponentInChildren<MainMenu>();
        bool opened = M16ModeMenuEntry.TryLaunch(title, M16ModeMenuEntry.Mode.AutoChess, out var close, out string error);
        Require(opened, "E24 opens AutoChess through the real mode launch path: " + error);
        try
        {
            yield return null;
            yield return null;
            Require(Board.Instance != null && Board.Instance.SceneLayout?.Type == SceneType.Day
                && Object.FindObjectOfType<AutoChess.AutoChessUI>() != null, "E24 AutoChess uses the actual Day board and shop controls.");
            Capture(camera, target, pixels, "09-autochess-day.png");
        }
        finally { close?.Invoke(); }
    }
}
