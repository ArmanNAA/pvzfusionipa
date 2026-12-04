using System;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;

public static class Port41Round16GraphicsTests
{
    private const string ScratchMenuPath = "ui/prefabs/ScratchOffMenu";
    private const string ScratchAssets = "Assets/Resources/board/game/scratchoff/";
    private const string LampAssets = "Assets/Resources/plants/plantern/threegoldplantern/shader/";
    private const string DropletMaterial = "Assets/Port41Assets_M16/Material/water_droplets.mat";

    private static readonly string[] ShaderPaths =
    {
        LampAssets + "light.shader",
        "Assets/Resources/shaders/brightness.shader",
        "Assets/Resources/shaders/shadow.shader",
        "Assets/Resources/shaders/water.shader",
        ScratchAssets + "scratchcard.shader"
    };

    private static readonly string[] MaterialPaths =
    {
        ScratchAssets + "ScratchCard.mat", ScratchAssets + "ScratchCard_0.mat",
        LampAssets + "Light.mat", LampAssets + "mt_BlueLight.mat",
        "Assets/Resources/plants/cabbagepult/lunarcabbage/electirc.mat",
        "Assets/Resources/plants/electriconion/pinkonion/electirc.mat",
        "Assets/Port41Assets_W5/Resources/plants/electriconion/electirc.mat", DropletMaterial
    };

    private static readonly (string Controller, string Clip)[] AnimatorDefaults =
    {
        ("Assets/Resources/plants/_mixer/hypnodoom/goldhypnodoom/GoldHypnoDoom.controller",
         "Assets/Resources/plants/_mixer/hypnodoom/goldhypnodoom/idle.anim"),
        ("Assets/Resources/plants/_mixer/hypnodoom/superhypnodoom/SuperHypnoDoom.controller",
         "Assets/Resources/plants/_mixer/hypnodoom/superhypnodoom/idle.anim"),
        ("Assets/Resources/zombies/zombie/squashzombie/randomplus.controller",
         "Assets/Port41Assets_W6/Resources/zombies/zombie/squashzombie/idle.anim")
    };

    public static void Run()
    {
        CheckScratchPrefab();
        foreach (var entry in AnimatorDefaults)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(entry.Controller);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(entry.Clip);
            Require(controller != null && clip != null && controller.layers.Length > 0 && controller.layers.All(layer =>
                layer.stateMachine != null && layer.stateMachine.states.Length > 0
                && layer.stateMachine.defaultState != null && layer.stateMachine.defaultState.motion == clip),
                $"E19 Animator default uses the existing idle clip: {entry.Controller}.");
        }

        Require(EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS
            && PlayerSettings.GetGraphicsAPIs(BuildTarget.iOS).Contains(GraphicsDeviceType.Metal),
            "E19 shader validation requires iOS Metal.");
        var shaders = ShaderPaths.Select(AssetDatabase.LoadAssetAtPath<Shader>).ToList();
        for (int i = 0; i < shaders.Count; i++)
            Require(shaders[i] != null && shaders[i].passCount > 0
                && !Port41AssetHealthChecker.ContainsPlaceholderMarker(ShaderPaths[i]), $"E19 authored shader {ShaderPaths[i]}.");
        foreach (string path in MaterialPaths)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Require(material != null && material.shader != null && !Port41AssetHealthChecker.ReferencesOldBuiltInShader(path),
                $"E19 authored material {path} resolves a supported shader.");
            shaders.Add(material.shader);
        }

        var drops = AssetDatabase.LoadAssetAtPath<Material>(DropletMaterial);
        Require(drops.shader.name == "Universal Render Pipeline/Particles/Unlit"
            && drops.GetTexture("_BaseMap") != null && drops.GetFloat("_Surface") == 1f
            && drops.GetFloat("_ZWrite") == 0f && drops.renderQueue == (int)RenderQueue.Transparent
            && drops.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") && drops.IsKeywordEnabled("_SOFTPARTICLES_ON"),
            "E19 URP droplets retain the original texture and transparent blend/depth setup.");

        string output = Port41VerificationPaths.Artifact("e19_metal_shader_bundle");
        Directory.CreateDirectory(output);
        var bundle = new AssetBundleBuild
        {
            assetBundleName = "m16-effects-ios-metal",
            assetNames = ShaderPaths.Concat(MaterialPaths).ToArray()
        };
        Require(BuildPipeline.BuildAssetBundles(output, new[] { bundle },
            BuildAssetBundleOptions.ForceRebuildAssetBundle, BuildTarget.iOS) != null,
            "E19 iOS Metal bundle builds all listed effects and materials.");
        foreach (var shader in shaders.Distinct())
        foreach (var message in ShaderUtil.GetShaderMessages(shader))
            Require(message.severity != ShaderCompilerMessageSeverity.Error,
                $"E19 {shader.name} [{message.platform}] line {message.line}: {message.message}");
        Debug.Log("[E19 GRAPHICS PASS] Authored scratch menu and SafeArea, three Animator defaults, five shaders and eight Metal materials.");
    }

    private static void CheckScratchPrefab()
    {
        var prefab = Resources.Load<GameObject>(ScratchMenuPath);
        Require(prefab != null && prefab.GetComponent<ScratchOffMenu>() != null,
            "E19 authored scratch menu and runtime component.");
        Require(prefab.GetComponentsInChildren<Transform>(true).All(node =>
            GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) == 0)
            && prefab.GetComponentsInChildren<TMP_Text>(true).All(label => label.font != null),
            "E19 scratch prefab has scripts and TMP font bindings.");
        var cells = prefab.GetComponentsInChildren<ScratchCell>(true);
        Require(cells.Length == 20 && cells.All(cell => cell.GetComponent<Image>()?.material?.shader?.name == "Shader Graphs/ScratchCard"),
            "E19 each authored scratch cell has its mask material.");

        var host = new GameObject("E19 Scratch Editor canvas", typeof(Canvas));
        try
        {
            var root = Object.Instantiate(prefab, host.transform, false);
            var parent = (RectTransform)host.transform;
            var safeArea = UISafeAreaAdapter.Attach(root);
            var surfaces = root.GetComponentsInChildren<ScratchCell>(true);
            CheckViewport(safeArea, parent, surfaces, 2732, 2048, new Rect(0, 30, 2732, 1988));
            CheckViewport(safeArea, parent, surfaces, 2048, 1536, new Rect(43, 23, 1985, 1482));
            CheckViewport(safeArea, parent, surfaces, 1920, 1080, new Rect(80, 20, 1803, 1034));
            Require(Mathf.Approximately(UISafeAreaAdapter.TouchTargetPixels(264f), 88f),
                "E19 Retina touch target is 88 physical pixels.");
        }
        finally
        {
            Object.DestroyImmediate(host);
        }
    }

    private static void CheckViewport(UISafeAreaAdapter adapter, RectTransform host, ScratchCell[] surfaces,
        int width, int height, Rect safe)
    {
        host.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        host.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        Require(adapter.ApplyViewport(safe, width, height) && adapter.TryGetInteractiveBounds(out _),
            $"E19 scratch controls have SafeArea geometry at {width}x{height}.");
        adapter.TryGetInteractiveBounds(out Rect bounds);
        Vector2 origin = host.rect.min;
        Require(bounds.xMin >= origin.x + safe.xMin - 2f && bounds.xMax <= origin.x + safe.xMax + 2f
            && bounds.yMin >= origin.y + safe.yMin - 2f && bounds.yMax <= origin.y + safe.yMax + 2f,
            $"E19 scratch controls remain in the {width}x{height} safe area.");
        var corners = new Vector3[4];
        foreach (var cell in surfaces)
        {
            ((RectTransform)cell.transform).GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                Vector2 point = (Vector2)host.InverseTransformPoint(corner) - origin;
                Require(point.x >= safe.xMin - 2f && point.x <= safe.xMax + 2f
                    && point.y >= safe.yMin - 2f && point.y <= safe.yMax + 2f,
                    $"E19 scratch surface {cell.name} remains in the {width}x{height} safe area.");
            }
        }
    }

    public static IEnumerator RunLive()
    {
        Require(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Metal,
            "E19 real scratch RenderTexture exercise requires the Unity Metal graphics device.");
        int initialCount = ScratchCell.ActiveMaskCount;
        long initialBytes = ScratchCell.ActiveMaskBytes;
        var host = new GameObject("E19 Scratch PlayMode canvas", typeof(Canvas), typeof(GraphicRaycaster));
        host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        GameObject eventHost = EventSystem.current == null
            ? new GameObject("E19 Scratch EventSystem", typeof(EventSystem)) : null;
        try
        {
            var menu = Object.Instantiate(Resources.Load<GameObject>(ScratchMenuPath), host.transform, false)
                .GetComponent<ScratchOffMenu>();
            yield return null;
            Canvas.ForceUpdateCanvases();
            Require(menu != null && menu.cells.Count == 20 && UIModalInput.BlocksWorldInput
                && ScratchCell.ActiveMaskCount == initialCount, "E19 unopened scratch cells allocate no masks.");
            ScratchCell first = menu.cells[0], second = menu.cells[1];
            var left = Touch(first, 601, new Vector2(0.2f, 0.5f));
            var right = Touch(second, 602, new Vector2(0.3f, 0.4f));
            first.OnPointerDown(left);
            second.OnPointerDown(right);
            float initialProgress = first.scratchProgress;
            first.OnDrag(Touch(first, 602, new Vector2(0.5f, 0.85f)));
            Require(initialProgress > 0f && Mathf.Approximately(first.scratchProgress, initialProgress),
                "E19 another contact cannot scratch the first cell.");
            left.position = ScreenPoint(first, new Vector2(0.8f, 0.5f));
            first.OnDrag(left);
            first.OnPointerUp(left);
            second.OnPointerUp(right);
            yield return null;
            yield return null;
            Require(first.scratchRT != null && first.scratchRT.IsCreated() && second.scratchRT != null
                && ScratchCell.ActiveMaskCount == initialCount + 2 && ScratchCell.ActiveMaskBytes > initialBytes,
                "E19 each scratched cell owns one bounded Metal mask.");
            Require(first.scratchRT.width <= 256 && first.scratchRT.height <= 256
                && first.scratchProgress > initialProgress && GpuPixelsErased(first.scratchRT),
                "E19 real Metal texture reads back erased center coverage and untouched corner.");

            var downBeforeModal = Touch(first, 601, new Vector2(0.5f, 0.5f));
            first.OnPointerDown(downBeforeModal);
            float beforeModal = first.scratchProgress;
            var modal = Object.Instantiate(Resources.Load<GameObject>("ui/prefabs/GardenProtectionMenu"), host.transform, false);
            var moveAcrossModal = Touch(first, 601, new Vector2(0.5f, 0.88f));
            first.OnDrag(moveAcrossModal);
            Object.DestroyImmediate(modal);
            yield return null;
            first.OnDrag(moveAcrossModal);
            Require(Mathf.Approximately(first.scratchProgress, beforeModal),
                "E19 nested modal clears the existing scratch pointer even after it closes.");

            menu.Refresh(1);
            Require(first.GetScratchProgressSync() == 0f && second.GetScratchProgressSync() == 0f
                && ScratchCell.ActiveMaskCount == initialCount && ScratchCell.ActiveMaskBytes == initialBytes,
                "E19 resetting the authored row releases its masks and restores full coating.");
            first.DrawAtUV(new Vector2(0.5f, 0.5f));
            var allocated = first.scratchRT;
            Require(allocated != null && allocated.IsCreated(), "E19 scratch allocates again after reset.");
            menu.CloseMenu();
            Require(menu.gameObject.activeSelf && allocated.IsCreated(),
                "E19 an incomplete ticket stays open and retains its mask.");

            foreach (var cell in menu.cells.Where(cell => cell.Unlocked))
            {
                var stroke = Touch(cell, 601, new Vector2(0.1f, 0.5f));
                cell.OnPointerDown(stroke);
                stroke.position = ScreenPoint(cell, new Vector2(0.9f, 0.5f));
                cell.OnPointerUp(stroke);
                Require(cell.GetScratchProgressSync() >= 0.1f, "E19 a full stroke reveals the cell.");
            }

            menu.CloseMenu();
            Require(!menu.gameObject.activeSelf && !allocated.IsCreated() && ScratchCell.ActiveMaskCount == initialCount
                && ScratchCell.ActiveMaskBytes == initialBytes, "E19 closing releases mask memory synchronously.");
        }
        finally
        {
            Object.DestroyImmediate(host);
            if (eventHost != null) Object.DestroyImmediate(eventHost);
        }
        yield return null;
        Debug.Log("[E19 SCRATCH LIVE PASS] Authored menu, independent touch, real Metal mask readback, reset and release.");
    }

    private static PointerEventData Touch(ScratchCell cell, int id, Vector2 uv) => new PointerEventData(EventSystem.current)
    {
        pointerId = id,
        button = PointerEventData.InputButton.Left,
        position = ScreenPoint(cell, uv)
    };

    private static Vector2 ScreenPoint(ScratchCell cell, Vector2 uv)
    {
        var rect = (RectTransform)cell.transform;
        Vector2 point = rect.rect.min + Vector2.Scale(uv, rect.rect.size);
        return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(point));
    }

    private static bool GpuPixelsErased(RenderTexture mask)
    {
        RenderTexture previous = RenderTexture.active;
        RenderTexture copy = RenderTexture.GetTemporary(mask.width, mask.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        var pixels = new Texture2D(mask.width, mask.height, TextureFormat.RGBA32, false, true);
        try
        {
            Graphics.Blit(mask, copy);
            RenderTexture.active = copy;
            pixels.ReadPixels(new Rect(0, 0, copy.width, copy.height), 0, 0, false);
            return pixels.GetPixel(copy.width / 2, copy.height / 2).r < 0.1f
                && pixels.GetPixel(1, 1).r > 0.9f;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(copy);
            Object.DestroyImmediate(pixels);
        }
    }
}
