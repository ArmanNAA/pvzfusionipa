using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Port41EngineeringTests;

public static class Port41Round13TouchTests
{
    public static void Run()
    {
        foreach (var assetPath in new[]
        {
            "Assets/Resources/ui/prefabs/MainMenu.prefab",
            "Assets/Resources/ui/mainmenu/MainMenuFHD.prefab",
            "Assets/Resources/ui/prefabs/InGameUI.prefab",
            "Assets/Resources/ui/prefabs/AlmanacMenu.prefab",
            "Assets/Resources/ui/prefabs/AdvantureMenu.prefab"
        })
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            Require(asset != null, "E16 authored UI asset: " + assetPath);
            foreach (var node in asset.GetComponentsInChildren<Transform>(true))
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) == 0,
                    "E16 authored UI script references: " + assetPath + "/" + node.name);
            foreach (var text in asset.GetComponentsInChildren<TMP_Text>(true))
                Require(text.font != null && text.fontSharedMaterial != null,
                    "E16 authentic text reference: " + assetPath + "/" + text.name);
            TestLayout(asset, 2732, 2048);
            TestLayout(asset, 2048, 1536);
            TestLayout(asset, 1920, 1080);
        }

        Require(Mathf.Approximately(UISafeAreaAdapter.TouchTargetPixels(264f), 88f),
            "E16 44-point hit target on a Retina iPad.");
        Debug.Log("[E16 UI EDIT PASS] Authentic menu assets, actual control bounds and Retina safe-area layout.");
    }

    private static void TestLayout(GameObject asset, int width, int height)
    {
        var root = new GameObject("E16 layout fixture", typeof(RectTransform), typeof(Canvas));
        root.SetActive(false);
        root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var parent = root.GetComponent<RectTransform>();
        parent.sizeDelta = new Vector2(1920f, 1920f / width * height);
        try
        {
            var menu = Object.Instantiate(asset, root.transform, false);
            var rect = menu.GetComponent<RectTransform>();
            Require(rect != null, "E16 authored RectTransform: " + asset.name);
            var initialMin = rect.anchorMin;
            var initialMax = rect.anchorMax;
            var adapter = UISafeAreaAdapter.Attach(menu);
            var safe = new Rect(40, 30, width - 90, height - 90);
            Require(adapter.ApplyViewport(safe, width, height), "E16 applies authored layout: " + asset.name);
            Vector2 min = new Vector2(safe.xMin / width, safe.yMin / height);
            Vector2 max = new Vector2(safe.xMax / width, safe.yMax / height);
            Require(Vector2.Distance(rect.anchorMin, UISafeAreaAdapter.RemapAnchor(initialMin, min, max)) < 0.001f &&
                Vector2.Distance(rect.anchorMax, UISafeAreaAdapter.RemapAnchor(initialMax, min, max)) < 0.001f,
                "E16 preserves authored anchors inside simulated safe area: " + asset.name);
            if (menu.GetComponent<BaseMenu>() != null && adapter.TryGetInteractiveBounds(out var actual))
            {
                Vector2 localMin = parent.rect.min + Vector2.Scale(parent.rect.size, min);
                Vector2 localMax = parent.rect.min + Vector2.Scale(parent.rect.size, max);
                Require(actual.xMin >= localMin.x - 0.5f && actual.xMax <= localMax.x + 0.5f &&
                    actual.yMin >= localMin.y - 0.5f && actual.yMax <= localMax.y + 0.5f,
                    $"E16 authored button bounds for {asset.name} fit {width}x{height} safe area.");
            }
        }
        finally { Object.DestroyImmediate(root); }
    }

    public static IEnumerator RunLive()
    {
        using var field = new Port41Round8BattleFixture();
        var root = new GameObject("E16 real menu fixtures", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        GameObject events = null;
        if (EventSystem.current == null)
            events = new GameObject("E16 event system", typeof(EventSystem));
        var ev = EventSystem.current;
        try
        {
            var hud = InstantiateUi<InGameUI>("UI/prefabs/InGameUI", root.transform);
            Require(hud != null && hud.seed.Count > 0, "E16 new HUD references its real packet holders.");
            GameAPP.theGameStatus = 3;
            var bank = InstantiateUi<CardUI>("UI/cards/prefab/LibraryCard", hud.transform);
            var oldParent = bank.transform.parent;
            bank.OnPointerClick(Press(ev, 2, Vector2.zero));
            Require(bank.isSelected && hud.Cards.Contains(bank), "E16 authored HUD receives a pointer selection.");
            bank.OnPointerClick(Press(ev, 3, Vector2.zero));
            Require(!bank.isSelected && bank.transform.parent == oldParent,
                "E16 authored HUD returns the packet to its previous source.");
            Object.Destroy(bank.gameObject);

            var special = InstantiateUi<SpecialCard>("UI/cards/prefab/specialcard/StartBattle", hud.transform);
            Require(special != null, "E16 authored special packet loads.");
            GameAPP.theGameStatus = 0;
            special.cool = true;
            // A short configured cooldown runs the actual frame-update path.
            special.fullCD = special.CD = 0.20f;
            int activations = 0;
            special.onClicked += () => activations++;
            yield return null;
            var click = Press(ev, 6, Vector2.zero);
            special.OnPointerDown(click);
            special.OnPointerUp(click);
            special.OnPointerClick(click);
            Require(activations == 1 && !special.isAvailable && special.CooldownSlider != null
                && special.CooldownSlider.value > 0.9f && special.CooldownMask.activeSelf,
                "E16 authored special packet routes click and shows cooldown on real slider/mask.");
            special.ClickedEvent();
            Require(activations == 1, "E16 cooling packet cannot fire a second click.");
            float deadline = Time.realtimeSinceStartup + 2.0f;
            while (!special.isAvailable && Time.realtimeSinceStartup < deadline) yield return null;
            Require(special.isAvailable && special.CooldownSlider.value < 0.01f && !special.CooldownMask.activeSelf,
                "E16 cooldown visuals recover with real elapsed frames.");

            // Both layers are authored UI components. A newer modal owns the pointer.
            hud.PushMenuUp("MaLiangMenu");
            var drawMenu = root.GetComponentInChildren<MaLiangMenu>();
            Require(drawMenu != null && !hud.gameObject.activeSelf,
                "E16 authored menu opens through BaseMenu navigation.");
            var surface = drawMenu.Surface;
            Require(surface != null && surface.Drawing?.Texture != null, "E16 authored drawing surface has active pixels.");
            yield return null;
            Canvas.ForceUpdateCanvases();
            Require(UIModalInput.BlocksWorldInput && !UIModalInput.CanReceive(special) && UIModalInput.CanReceive(surface),
                "E16 drawing modal blocks lower HUD/world interactions.");
            var modalProperty = typeof(TouchSkillRouter).GetProperty("ModalOpen", BindingFlags.Static | BindingFlags.NonPublic);
            Require(modalProperty != null && (bool)modalProperty.GetValue(null),
                "E16 board touch router and camera panning see the authored modal.");
            var sheet = surface.GetComponent<RectTransform>();
            Vector2 start = At(sheet, 0.2f, 0.4f);
            Vector2 finish = At(sheet, 0.8f, 0.4f);
            var touch = Press(ev, 7, start);
            surface.OnPointerDown(touch);
            surface.OnPointerDown(Press(ev, 8, At(sheet, 0.5f, 0.9f)));
            touch.position = finish;
            surface.OnDrag(touch);
            surface.OnPointerUp(touch);
            var center = new Vector2(127.5f, 0.4f * 255f);
            Require(surface.Drawing.Sample(center).a > 0 && surface.Drawing.Sample(new Vector2(127.5f, 229.5f)).a == 0,
                "E16 continuous line fills its midpoint and ignores the second finger.");
            drawMenu.undoButton.onClick.Invoke();
            Require(surface.Drawing.Sample(center).a == 0, "E16 authored undo button reverts stroke.");
            drawMenu.redoButton.onClick.Invoke();
            Require(surface.Drawing.Sample(center).a > 0, "E16 authored redo button restores stroke.");
            var clear = drawMenu.GetComponentsInChildren<Button>(true).FirstOrDefault(button => button.name == "新建");
            Require(clear != null, "E16 the authored drawing asset owns its clear button.");
            clear.onClick.Invoke();
            Require(surface.Drawing.Sample(center).a == 0, "E16 authored clear button clears the drawing.");
            drawMenu.PopMenu();
            Require(UIModalInput.BlocksWorldInput, "E16 pointer-up frame stays blocked when modal closes.");
            yield return null;
            Require(!UIModalInput.BlocksWorldInput && hud.gameObject.activeSelf,
                "E16 modal close returns to the actual HUD and releases world input on the following frame.");
        }
        finally
        {
            Object.DestroyImmediate(root);
            if (events != null) Object.DestroyImmediate(events);
        }
        Debug.Log("[E16 TOUCH LIVE PASS] Real packets, timed cooldown, SafeArea modals and authored drawing actions.");
    }

    private static T InstantiateUi<T>(string path, Transform parent) where T : Component
    {
        var asset = Resources.Load<GameObject>(path);
        Require(asset != null, "E16 expected real prefab " + path);
        var result = Object.Instantiate(asset, parent, false).GetComponentInChildren<T>(true);
        Require(result != null, "E16 expected authored class " + typeof(T).Name + " in " + path);
        return result;
    }

    private static Vector2 At(RectTransform rect, float x, float y)
    {
        var box = rect.rect;
        return RectTransformUtility.WorldToScreenPoint(null,
            rect.TransformPoint(new Vector2(Mathf.Lerp(box.xMin, box.xMax, x), Mathf.Lerp(box.yMin, box.yMax, y))));
    }

    private static PointerEventData Press(EventSystem current, int id, Vector2 position) =>
        new PointerEventData(current) { pointerId = id, button = PointerEventData.InputButton.Left, position = position };
}
