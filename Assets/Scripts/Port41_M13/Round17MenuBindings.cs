using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

/// <summary>Connects the authored 4.1 controls to navigation and the existing game commands.</summary>
internal static class Round17MenuBindings
{
    private const int PortraitLayer = 30;
    private const int PortraitSize = 128;
    private static readonly Dictionary<int, Sprite> plantPortraits = new Dictionary<int, Sprite>();
    private static readonly Dictionary<(int, int), Sprite> skinPortraits = new Dictionary<(int, int), Sprite>();
    private static readonly Dictionary<(int, int), Sprite> compositePortraits = new Dictionary<(int, int), Sprite>();
    private static readonly Dictionary<int, Sprite> zombiePortraits = new Dictionary<int, Sprite>();
    private static int portraitThreadId;

#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
#endif
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void InitializePortraits()
    {
        plantPortraits.Clear();
        skinPortraits.Clear();
        compositePortraits.Clear();
        zombiePortraits.Clear();
        Volatile.Write(ref portraitThreadId, Thread.CurrentThread.ManagedThreadId);
    }

    internal static Transform Find(Transform root, string name) =>
        root.GetComponentsInChildren<Transform>(true).FirstOrDefault(item => item.name == name);

    internal static UIButton Bind(GameObject target, UnityAction action)
    {
        if (target == null || action == null) return null;
        var image = target.GetComponent<Image>();
        if (image == null) return null;
        image.raycastTarget = true;
        if (!target.TryGetComponent<UIButton>(out var button))
            button = target.AddComponent<UIButton>();
        button.image = image;
        button.clickEvent ??= new UnityEvent();
        button.clickEvent.AddListener(action);
        UISafeAreaAdapter.EnsureTouchTarget(image);
        return button;
    }

    internal static void ShowPortrait(Transform anchor, Sprite sprite, Image frame = null)
    {
        if (frame == null && anchor == null) return;
        Transform parent = frame != null ? frame.rectTransform : anchor;
        if (!(parent is RectTransform))
        {
            var preview = parent.Find("Almanac portrait")?.GetComponent<SpriteRenderer>();
            if (preview == null)
            {
                var child = new GameObject("Almanac portrait", typeof(SpriteRenderer));
                child.layer = parent.gameObject.layer;
                child.transform.SetParent(parent, false);
                preview = child.GetComponent<SpriteRenderer>();
                var renderer = parent.GetComponentInParent<SpriteRenderer>();
                if (renderer != null)
                {
                    preview.sortingLayerID = renderer.sortingLayerID;
                    preview.sortingOrder = renderer.sortingOrder + 1;
                }
            }
            preview.sprite = sprite;
            preview.enabled = sprite != null;
            if (sprite != null)
            {
                float fit = 1.8f / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y, .001f);
                preview.transform.localScale = Vector3.one * fit;
                preview.transform.localPosition = -sprite.bounds.center * fit;
            }
            return;
        }
        var image = parent.Find("Almanac portrait")?.GetComponent<Image>();
        if (image == null)
        {
            var rect = EvolutionCardPanel.MakeRect("Almanac portrait", parent);
            if (frame != null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.one * 12f;
                rect.offsetMax = -Vector2.one * 12f;
            }
            else
            {
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.sizeDelta = new Vector2(174f, 174f);
            }
            image = rect.gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
        }
        image.sprite = sprite;
        image.enabled = sprite != null;
    }

    // Both Unity resource loading and camera rendering must run on the main thread.
    private static bool CanResolvePortrait(int type) =>
        type >= 0 && Thread.CurrentThread.ManagedThreadId == Volatile.Read(ref portraitThreadId);

    internal static Sprite GetPlantPortrait(int type) => GetPlantPortrait(type, 0, false);

    internal static Sprite GetPlantPortrait(int type, int skinIndex) => GetPlantPortrait(type, skinIndex, false);

    internal static Sprite GetPlantPortrait(int type, int skinIndex, bool composite)
    {
        if (!CanResolvePortrait(type)) return null;
        var registry = GameAPP.resourcesManager;
        if (composite)
        {
            var key = (type, skinIndex);
            if (compositePortraits.TryGetValue(key, out var cached) && cached != null) return cached;
            Sprite hero = null;
            if (skinIndex > 0 && registry != null)
            {
                hero = ResolveCompositePortrait(GetSkinPrefab(registry._plantPreviews, type, skinIndex));
                if (hero == null)
                    hero = ResolveCompositePortrait(GetSkinPrefab(registry._plantPrefabs, type, skinIndex));
            }
            if (hero == null)
                hero = ResolveCompositePortrait(GameAPP.prePlantPrefab[type]);
            if (hero == null)
                hero = ResolveCompositePortrait(GameAPP.plantPrefab[type]);
            if (hero != null) compositePortraits[key] = hero;
            return hero;
        }
        if (skinIndex > 0 && registry != null)
        {
            var key = (type, skinIndex);
            if (skinPortraits.TryGetValue(key, out var skin) && skin != null) return skin;
            skin = ResolveFastPortrait(GetSkinPrefab(registry._plantPreviews, type, skinIndex));
            if (skin == null)
                skin = ResolveFastPortrait(GetSkinPrefab(registry._plantPrefabs, type, skinIndex));
            if (skin != null)
            {
                skinPortraits[key] = skin;
                return skin;
            }
        }
        if (plantPortraits.TryGetValue(type, out var portrait) && portrait != null) return portrait;
        portrait = ResolveFastPortrait(GameAPP.prePlantPrefab[type]);
        if (portrait == null)
            portrait = ResolveFastPortrait(GameAPP.plantPrefab[type]);
        if (portrait != null) plantPortraits[type] = portrait;
        return portrait;
    }

    private static GameObject GetSkinPrefab(Dictionary<PlantType, List<GameObject>> variants, int type, int skinIndex) =>
        variants.TryGetValue((PlantType)type, out var skins) && skins != null && skinIndex < skins.Count
            ? skins[skinIndex] : null;

    internal static Sprite GetZombiePortrait(int type)
    {
        if (!CanResolvePortrait(type)) return null;
        if (zombiePortraits.TryGetValue(type, out var portrait) && portrait != null) return portrait;
        portrait = ResolveCompositePortrait(GameAPP.preZombiePrefab[type]);
        if (portrait == null)
            portrait = ResolveCompositePortrait(GameAPP.zombiePrefab[type]);
        if (portrait == null)
            portrait = EvolutionZombieIndex.GetPortrait(type);
        if (portrait != null) zombiePortraits[type] = portrait;
        return portrait;
    }

    private static Sprite ResolveFastPortrait(GameObject prefab)
    {
        if (prefab == null) return null;
        var fast = FindPrimarySprite(prefab);
        if (fast != null) return fast;
        return RenderPortrait(prefab);
    }

    private static Sprite ResolveCompositePortrait(GameObject prefab)
    {
        if (prefab == null) return null;
        var portrait = FindPortrait(prefab, out var part);
        return portrait != null ? portrait : part;
    }

    private static Sprite FindPrimarySprite(GameObject prefab)
    {
        if (prefab == null) return null;
        if (prefab.TryGetComponent<SpriteRenderer>(out var rootSr)
            && rootSr.enabled && IsVisibleSprite(rootSr)
            && rootSr.sprite.rect.width >= 16f && rootSr.sprite.rect.height >= 16f)
            return rootSr.sprite;

        Sprite bestLarge = null;
        float bestLargeArea = 0f;
        Sprite bestAny = null;
        float bestAnyArea = 0f;
        Sprite bestFallback = null;
        float bestFallbackArea = 0f;
        foreach (var sr in prefab.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr == null || sr.sprite == null) continue;
            if (sr.enabled && IsPortraitPart(sr.transform, prefab.transform) && IsVisibleSprite(sr))
            {
                Rect rect = sr.sprite.rect;
                float area = rect.width * rect.height;
                if (rect.width >= 16f && rect.height >= 16f)
                {
                    if (bestLarge == null || area > bestLargeArea)
                    {
                        bestLarge = sr.sprite;
                        bestLargeArea = area;
                    }
                }
                else if (bestAny == null || area > bestAnyArea)
                {
                    bestAny = sr.sprite;
                    bestAnyArea = area;
                }
            }
            else if (ZombiePreview.HasRenderableGeometry(sr.sprite)
                && sr.sprite.texture != null
                && !IsShadow(sr.name) && !IsShadow(sr.sprite.name))
            {
                Rect rect = sr.sprite.rect;
                float area = rect.width * rect.height;
                if (bestFallback == null || area > bestFallbackArea)
                {
                    bestFallback = sr.sprite;
                    bestFallbackArea = area;
                }
            }
        }
        return bestLarge ?? bestAny ?? bestFallback;
    }

    private static Sprite FindPortrait(GameObject prefab, out Sprite primary)
    {
        primary = null;
        if (prefab == null) return null;
        Bounds combined = default;
        Bounds primaryBounds = default;
        float primaryArea = 0f;
        bool meshRig = prefab.GetComponentsInChildren<SkeletonRenderer>(true)
            .Any(skeleton => skeleton.enabled && IsPortraitPart(skeleton.transform, prefab.transform));
        foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
        {
            if (!renderer.enabled || !IsPortraitPart(renderer.transform, prefab.transform)) continue;
            if (renderer is MeshRenderer)
            {
                if (renderer.GetComponent<TMPro.TMP_Text>() == null && renderer.GetComponent<TextMesh>() == null)
                    meshRig = true;
                continue;
            }
            if (!(renderer is SpriteRenderer sprite) || !IsVisibleSprite(sprite)) continue;
            Bounds bounds = sprite.bounds;
            float area = bounds.size.x * bounds.size.y;
            if (primary == null) combined = bounds;
            else combined.Encapsulate(bounds);
            if (primary == null || area > primaryArea)
            {
                primary = sprite.sprite;
                primaryArea = area;
                primaryBounds = bounds;
            }
        }

        float combinedArea = combined.size.x * combined.size.y;
        if (!meshRig && primary != null && primaryArea >= combinedArea * 0.45f
            && combined.size.x <= primaryBounds.size.x * 1.45f
            && combined.size.y <= primaryBounds.size.y * 1.45f)
            return primary;
        return RenderPortrait(prefab);
    }

    private static bool IsPortraitPart(Transform part, Transform root)
    {
        for (var node = part; node != root; node = node.parent)
            if (!node.gameObject.activeSelf || IsShadow(node.name)) return false;
        return true;
    }

    private static bool IsShadow(string name) => name.IndexOf("shadow", StringComparison.OrdinalIgnoreCase) >= 0;

    private static bool IsVisibleSprite(SpriteRenderer renderer) =>
        renderer.color.a > 0f && ZombiePreview.HasRenderableGeometry(renderer.sprite)
            && renderer.sprite.texture != null && !IsShadow(renderer.sprite.name);

    private static Sprite RenderPortrait(GameObject prefab)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return null;
        GameObject stage = null;
        Camera camera = null;
        RenderTexture target = null;
        Texture2D texture = null;
        var previousTarget = RenderTexture.active;
#if UNITY_EDITOR
        var previewScene = default(UnityEngine.SceneManagement.Scene);
#endif
        try
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                previewScene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
                stage = UnityEditor.EditorUtility.CreateGameObjectWithHideFlags("Portrait stage", HideFlags.HideAndDontSave);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(stage, previewScene);
            }
#endif
            if (stage == null) stage = new GameObject("Portrait stage") { hideFlags = HideFlags.HideAndDontSave };
            stage.SetActive(false);
            stage.transform.position = new Vector3(0f, -200f, 0f);
            var clone = Object.Instantiate(prefab, stage.transform, false);
            clone.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            clone.transform.localScale = Vector3.one;
            foreach (var node in clone.GetComponentsInChildren<Transform>(true))
                node.gameObject.layer = PortraitLayer;
            // Remove combat scripts before the clone can receive Awake or OnEnable.
            foreach (var behaviour in clone.GetComponentsInChildren<Behaviour>(true))
            {
                if (behaviour == null || behaviour is SkeletonRenderer) continue;
                if (behaviour is MonoBehaviour) Object.DestroyImmediate(behaviour);
                else behaviour.enabled = false;
            }

            clone.SetActive(true);
            stage.SetActive(true);
            foreach (var skeleton in clone.GetComponentsInChildren<SkeletonRenderer>())
            {
                skeleton.Initialize(false, true);
                if (skeleton is SkeletonAnimation animation) animation.Update(0f);
                skeleton.LateUpdate();
            }

            Bounds bounds = default;
            bool hasBounds = false;
            foreach (var renderer in clone.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled) continue;
                bool visible = IsPortraitPart(renderer.transform, clone.transform);
                if (renderer is SpriteMask && visible) continue;
                visible &= (renderer is SpriteRenderer sprite && IsVisibleSprite(sprite))
                    || (renderer is MeshRenderer && renderer.GetComponent<MeshFilter>()?.sharedMesh != null);
                Bounds part = renderer.bounds;
                if (!visible || !(part.size.x > 0f && part.size.y > 0f))
                {
                    renderer.enabled = false;
                    continue;
                }
                if (!hasBounds) bounds = part;
                else bounds.Encapsulate(part);
                hasBounds = true;
            }
            if (!hasBounds) return null;

            var cameraObject = new GameObject("Portrait camera");
            cameraObject.transform.SetParent(stage.transform, false);
            camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
#if UNITY_EDITOR
            if (previewScene.IsValid()) camera.scene = previewScene;
#endif
            camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, bounds.min.z - 10f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = bounds.size.z + 20f;
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(bounds.size.x, bounds.size.y) * 0.56f;
            camera.aspect = 1f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.cullingMask = 1 << PortraitLayer;
            camera.allowHDR = false;
            camera.allowMSAA = false;

            target = new RenderTexture(PortraitSize, PortraitSize, 24, RenderTextureFormat.ARGB32);
            if (!target.Create()) return null;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var rect = new Rect(0, 0, PortraitSize, PortraitSize);
            texture = new Texture2D(PortraitSize, PortraitSize, TextureFormat.RGBA32, false)
            {
                name = prefab.name + " portrait",
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild,
            };
            texture.ReadPixels(rect, 0, 0, false);
            if (!texture.GetPixels32().Any(pixel => pixel.a > 16)) return null;
            texture.Apply(false, true);
            var portrait = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            portrait.name = texture.name;
            portrait.hideFlags = texture.hideFlags;
            texture = null; // The cached sprite owns the texture.
            return portrait;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Could not render portrait for {prefab.name}: {exception.Message}");
            return null;
        }
        finally
        {
            RenderTexture.active = previousTarget;
            if (camera != null) camera.targetTexture = null;
            if (target != null) target.Release();
            if (stage != null) stage.SetActive(false);
            DestroyPortraitObject(texture);
            DestroyPortraitObject(target);
            DestroyPortraitObject(stage);
#if UNITY_EDITOR
            if (previewScene.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(previewScene);
#endif
        }
    }

    private static void DestroyPortraitObject(Object value)
    {
        if (value == null) return;
        if (Application.isPlaying) Object.Destroy(value);
        else Object.DestroyImmediate(value);
    }

    internal static void BindLegacy(BaseMenu menu, string prefabName)
    {
        if (menu == null) return;

        foreach (var source in menu.GetComponentsInChildren<Advanture_Btn>(true))
        {
            if (!source.enabled && source.GetComponent<TheButton>() != null) continue;
            source.enabled = false;
            var captured = source;
            var button = Bind(captured.gameObject, () =>
            {
                if (captured.buttonNumber == -1) menu.PopMenu();
                else if (captured.buttonNumber > 0)
                {
                    if (captured.levelType == (int)LevelType.Advanture && !CheckAdv.CanEnter(captured.buttonNumber)) return;
                    if (captured.levelType == (int)LevelType.NewAdvanture && !CheckNewAdv.CanEnter(captured.buttonNumber)) return;
                    if (captured.levelType == (int)LevelType.StarAdvanture && !CheckAdv2.CanEnter(captured.buttonNumber)) return;
                    if (captured.levelType == (int)LevelType.TowerLevel && !TowerWindowCheck.IsUnlocked(captured.buttonNumber)) return;
                    UIMgr.EnterGame(captured.levelType, captured.buttonNumber, menu.gameObject);
                }
                else if (captured.levelCtrl != null && captured.levelCtrl.transform.childCount > 0)
                {
                    int next = captured.levelCtrl.currentPage + (captured.buttonNumber == -2 ? 1 : -1);
                    captured.levelCtrl.ChangePage(Mathf.Clamp(next, 0, captured.levelCtrl.transform.childCount - 1));
                }
            });
            if (button != null && captured.highLightSprite != null) button.highLightSprite = captured.highLightSprite;
            if (captured.buttonNumber > 0 && (
                (captured.levelType == (int)LevelType.Advanture && !CheckAdv.CanEnter(captured.buttonNumber))
                || (captured.levelType == (int)LevelType.NewAdvanture && !CheckNewAdv.CanEnter(captured.buttonNumber))
                || (captured.levelType == (int)LevelType.StarAdvanture && !CheckAdv2.CanEnter(captured.buttonNumber))))
            {
                var slotObj = captured.name == "Window" && captured.transform.parent != null
                    ? captured.transform.parent.gameObject
                    : captured.gameObject;
                slotObj.SetActive(false);
                continue;
            }
            if (captured.buttonNumber <= 0 || captured.transform.childCount < 2) continue;
            var trophyChild = captured.transform.GetChild(1);
            if (trophyChild != null && trophyChild.GetComponent<TMPro.TextMeshProUGUI>() == null)
                trophyChild.gameObject.SetActive(UIMgr.IsLevelComplete(captured.levelType, captured.buttonNumber));
        }

        foreach (var entry in menu.GetComponentsInChildren<FirstBtns>(true))
        {
            entry.enabled = false;
            var captured = entry;
            var btn = Bind(captured.gameObject, () =>
            {
                if (captured.pageToOpen == null) return;
                if (captured.firstBtns != null) captured.firstBtns.SetActive(false);
                captured.pageToOpen.SetActive(true);
            });
            if (btn != null && captured.highLightSprite != null) btn.highLightSprite = captured.highLightSprite;
        }

        foreach (var back in menu.GetComponentsInChildren<BackToIndex>(true))
        {
            back.enabled = false;
            var captured = back;
            var btn = Bind(captured.gameObject, () =>
            {
                Transform page = captured.transform.parent;
                if (page != null && page != menu.transform) page.gameObject.SetActive(false);
                GameObject fb = captured.firstBtns;
                if (fb == null) fb = Find(menu.transform, "FirstBtns")?.gameObject;
                if (fb != null) fb.SetActive(true);
            });
            if (btn != null && captured.highLightSprite != null) btn.highLightSprite = captured.highLightSprite;
        }

        foreach (var pageBtn in menu.GetComponentsInChildren<PageBtn>(true))
        {
            pageBtn.enabled = false;
            var captured = pageBtn;
            var btn = Bind(captured.gameObject, () =>
            {
                var ctrl = captured.clgLevel;
                if (ctrl == null && captured.transform.parent != null)
                    ctrl = captured.transform.parent.GetComponentInChildren<ClgLevelMgr>(true);
                if (ctrl == null || ctrl.transform.childCount == 0) return;
                int max = captured.maxPage > 0
                    ? Mathf.Min(captured.maxPage, ctrl.transform.childCount - 1)
                    : ctrl.transform.childCount - 1;
                int next = Mathf.Clamp(ctrl.currentPage + (captured.next ? 1 : -1), 0, max);
                ctrl.ChangePage(next);
            });
            if (btn != null && captured.highLightSprite != null) btn.highLightSprite = captured.highLightSprite;
        }

        foreach (var pauseBtn in menu.GetComponentsInChildren<PauseMenu_Btn>(true))
        {
            if (pauseBtn == null || !pauseBtn.enabled) continue;
            if (!(menu is PauseMenu) && pauseBtn.buttonNumber == 10)
            {
                pauseBtn.enabled = false;
                var target = pauseBtn.thisMenu != null ? pauseBtn.thisMenu : menu.gameObject;
                Bind(pauseBtn.gameObject, () =>
                {
                    GameAPP.PlaySound(19);
                    UIMgr.BackToGame(target);
                });
            }
        }

        // Ensure every legacy UIBtn without native IPointerClickHandler responds reliably to Canvas touch.
        foreach (var legacyBtn in menu.GetComponentsInChildren<UIBtn>(true))
        {
            if (legacyBtn == null || !legacyBtn.enabled || legacyBtn is IPointerClickHandler) continue;
            if (legacyBtn.GetComponent<UIButton>() != null) continue;
            var img = legacyBtn.GetComponent<Graphic>();
            if (img != null)
            {
                img.raycastTarget = true;
                UISafeAreaAdapter.EnsureTouchTarget(img);
            }
            if (legacyBtn.GetComponent<LegacyUIBtnPointerRelay>() == null)
                legacyBtn.gameObject.AddComponent<LegacyUIBtnPointerRelay>();
        }

        foreach (var uiButton in menu.GetComponentsInChildren<UIButton>(true))
        {
            if (uiButton == null || !uiButton.enabled) continue;
            var hit = uiButton.HitGraphic;
            if (hit != null)
            {
                hit.raycastTarget = true;
                UISafeAreaAdapter.EnsureTouchTarget(hit);
            }
        }
    }
}

internal sealed class LegacyUIBtnPointerRelay : MonoBehaviour, IPointerClickHandler, IPointerUpHandler
{
    public void OnPointerClick(PointerEventData eventData)
    {
        if (TryGetComponent<UIBtn>(out var btn) && btn.enabled && eventData != null
            && RetinaPointerInput.IsTap(eventData, btn, eventData.pressPosition))
        {
            btn.TriggerTapFromCanvas();
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (TryGetComponent<UIBtn>(out var btn) && btn.enabled && eventData != null
            && RetinaPointerInput.CommitOnPointerUp(eventData, btn, eventData.pressPosition))
        {
            btn.TriggerTapFromCanvas();
        }
    }
}
