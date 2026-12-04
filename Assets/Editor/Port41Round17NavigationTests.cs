using System.Collections;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;

public static class Port41Round17NavigationTests
{
    public static void Run()
    {
        Require(UIMgr.MainMenuResource == "ui/prefabs/MainMenu" &&
                UIMgr.AdventureMenuResource == "ui/prefabs/AdvantureMenu" &&
                UIMgr.PauseMenuResource == "ui/prefabs/PauseMenu", "E20 primary defaults point to authored 4.1 assets.");
        var host = new GameObject("E20 menu viewport", typeof(Canvas));
        var parent = (RectTransform)host.transform;
        try
        {
            foreach (string name in new[]
            {
                "MainMenu", "MainMenu_travel", "AdvantureMenu", "AdvantureMenu2", "ChallengeMenu", "IZMenu",
                "IZBottomMenu", "SurvivalMenu", "InGameUI", "InGameUI_IZ", "PauseMenu", "LoseMenu",
                "OtherMenu", "OptionMenu", "AlmanacMenu", "AlmanacPlantMenu", "AlmanacZombieMenu"
            })
            {
                var prefab = Resources.Load<GameObject>("ui/prefabs/" + name);
                Require(prefab != null && prefab.GetComponent<BaseMenu>() != null, "E20 loads authored " + name);
                Require(prefab.GetComponentsInChildren<TMP_Text>(true).All(label => label.font != null),
                    "E20 authored fonts on " + name);
                Require(prefab.GetComponentsInChildren<Transform>(true).All(item =>
                    GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject) == 0),
                    "E20 authored scripts on " + name);
                var instance = Object.Instantiate(prefab, parent, false);
                var adapter = UISafeAreaAdapter.Attach(instance);
                CheckViewport(adapter, parent, 2732, 2048, new Rect(74, 27, 2621, 1990));
                CheckViewport(adapter, parent, 1920, 1080, new Rect(64, 26, 1801, 1028));
                Object.DestroyImmediate(instance);
            }
        }
        finally
        {
            Object.DestroyImmediate(host);
        }
        Debug.Log("[E20 NAV ASSETS PASS] Authored menu defaults, 17 Prefabs, fonts, 4:3 and 16:9 SafeArea.");
    }

    private static void CheckViewport(UISafeAreaAdapter adapter, RectTransform parent, int width, int height, Rect safe)
    {
        parent.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        parent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        Require(adapter.ApplyViewport(safe, width, height), $"E20 {adapter.name} updates its layout at {width}x{height}.");
        if (!adapter.TryGetInteractiveBounds(out Rect controls)) return;
        Vector2 origin = parent.rect.min;
        Rect allowed = new Rect(origin + safe.position, safe.size);
        Require(controls.xMin >= allowed.xMin - 2 && controls.xMax <= allowed.xMax + 2
            && controls.yMin >= allowed.yMin - 2 && controls.yMax <= allowed.yMax + 2,
            $"E20 {adapter.name} controls {controls} inside {width}x{height} safe area {allowed}.");
    }

    public static IEnumerator RunLive()
    {
        var previous = (GameAPP.canvas, GameAPP.canvasUp, GameAPP.gameAPP, GameAPP.board, GameAPP.theGameStatus,
            GameAPP.theBoardType, GameAPP.theBoardLevel, GameAPP.gameSpeed, Time.timeScale);
        var host = new GameObject("E20 navigation");
        var canvas = new GameObject("Main canvas", typeof(Canvas), typeof(GraphicRaycaster));
        var upper = new GameObject("Upper canvas", typeof(Canvas), typeof(GraphicRaycaster));
        canvas.transform.SetParent(host.transform, false);
        upper.transform.SetParent(host.transform, false);
        canvas.GetComponent<Canvas>().renderMode = upper.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var audio = new GameObject("E20 audio", typeof(AudioSource));
        audio.transform.SetParent(host.transform);
        var events = EventSystem.current ?? host.AddComponent<EventSystem>();
        var camera = Camera.main;
        Vector3 priorCamera = camera.transform.position;
        float priorSize = camera.orthographicSize;
        var sandbox = Port41VerificationPaths.Scratch("E20-menu-" + System.Guid.NewGuid().ToString("N"));
        using var profile = EvolutionSaveProfiles.UseTestDirectory(sandbox);
        try
        {
            GameAPP.canvas = canvas;
            GameAPP.canvasUp = upper;
            GameAPP.gameAPP = audio;
            GameAPP.board = null;
            GameAPP.gameSpeed = 3f;
            UIMgr.EnterMainMenu();
            yield return null;
            var title = canvas.GetComponentInChildren<MainMenu>();
            Require(title != null && title.name == "MainMenu" && canvas.transform.Find("MainMenuFHD") == null,
                "E20 startup executes the authored 4.1 source.");
            Require(Find(title, "演进入口") == null, "E20 main menu preserves authentic 4.1 artwork without debug entry overlay.");
            Require(Find(title, "AdvantureLevels") != null && Find(title, "ChallengeLevels") != null
                && Find(title, "Travel") != null && Find(title, "UpdateInfoButton") != null,
                "E20 main menu exposes the authentic 4.1 navigation buttons.");

            Tap(Find(title, "Almanac")?.GetComponent<UIButton>(), events);
            yield return null;
            var almanac = canvas.GetComponentInChildren<Almanac>();
            Require(almanac != null && almanac.name == "AlmanacMenu" && !title.gameObject.activeSelf,
                "E20 authored Almanac opens above the same title.");
            Tap(Find(almanac, "PlantButton")?.GetComponent<UIButton>(), events);
            yield return null;
            var plant = canvas.GetComponentInChildren<AlmanacPlantMenu>();
            Require(plant != null && plant.GetComponentsInChildren<AlmanacCardUI>(true).Length > 0,
                "E20 authored Plant Almanac is bound to real content.");
            Tap(Find(plant, "Goback")?.GetComponent<UIButton>(), events);
            yield return null;
            Tap(Find(almanac, "Goback")?.GetComponent<UIButton>(), events);
            yield return null;
            Require(title.isActiveAndEnabled, "E20 Almanac Back restores the existing title.");

            title.EnterNormalMenu("AdvantureMenu");
            yield return null;
            var levels = canvas.GetComponentInChildren<AdvantureMenu>();
            Require(levels != null && levels.name == "AdvantureMenu" && UIModalInput.CanReceive(levels),
                "E20 authored AdvantureMenu opens its real pages.");
            Tap(Find(levels, "Goback")?.GetComponent<UIButton>(), events);
            yield return null;
            Require(title.isActiveAndEnabled, "E20 AdvantureMenu Back restores title.");
            Tap(Find(title, "AdvantureLevels")?.GetComponent<UIButton>(), events);
            yield return null;
            var classicAdv = canvas.GetComponentsInChildren<BaseMenu>(true).FirstOrDefault(item => item.name == "ClassicAdvantureMenu" && item.isActiveAndEnabled);
            Require(classicAdv != null && UIModalInput.CanReceive(classicAdv), "E20 AdvantureLevels opens the 45-level ClassicAdvantureMenu.");
            var firstAdvBtn = classicAdv.GetComponentsInChildren<Advanture_Btn>(true)
                .FirstOrDefault(btn => btn.levelType == 0 && btn.buttonNumber == 1)?.GetComponent<UIButton>();
            Require(firstAdvBtn != null, "E20 ClassicAdvantureMenu exposes selectable Lv1.");
            Tap(firstAdvBtn, events);
            float until = Time.realtimeSinceStartup + 12;
            while (GameAPP.theGameStatus != (int)GameAPP.GameStatus.Selecting && Time.realtimeSinceStartup < until)
                yield return null;
            Require(GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting && Board.Instance != null
                && Board.Instance.theInGameUI?.GetComponent<InGameUI>() != null &&
                Board.Instance.theInGameUI.name == "InGameUI", "E20 level opens the authored card selection HUD.");
            UIMgr.EnterPauseMenu(0);
            yield return null;
            var pause = canvas.GetComponentInChildren<PauseMenu>();
            Require(pause != null && pause.name == "PauseMenu" && Time.timeScale == 0f,
                "E20 pause defaults to the 4.1 panel and pauses time.");
            Tap(Find(pause, "backtogame")?.GetComponent<UIButton>(), events);
            yield return null;
            Require(GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting && Time.timeScale == 3f,
                "E20 Resume restores the prior selection state.");
            Board.Instance.theInGameUI.GetComponent<InGameUI>().OnStartBattleButtonClick();
            until = Time.realtimeSinceStartup + 12;
            while (GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame && Time.realtimeSinceStartup < until)
                yield return null;
            Require(GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
                "E20 real Start Battle transitions through the authored HUD.");
            UIMgr.EnterPauseMenu(0);
            yield return null;
            pause = canvas.GetComponentInChildren<PauseMenu>();
            Tap(Find(pause, "mainmenu")?.GetComponent<UIButton>(), events);
            yield return null;
            Tap(Find(pause.checkQuit, "Confirm")?.GetComponent<UIButton>(), events);
            yield return null;
            Require(canvas.GetComponentInChildren<MainMenu>() != null && GameAPP.board == null,
                "E20 Confirm Quit returns to the real title and releases the active board.");
        }
        finally
        {
            if (GameAPP.board != null && GameAPP.board != previous.Item4) Object.DestroyImmediate(GameAPP.board);
            Object.DestroyImmediate(host);
            (GameAPP.canvas, GameAPP.canvasUp, GameAPP.gameAPP, GameAPP.board, GameAPP.theGameStatus,
                GameAPP.theBoardType, GameAPP.theBoardLevel, GameAPP.gameSpeed, Time.timeScale) = previous;
            camera.transform.position = priorCamera;
            camera.orthographicSize = priorSize;
            if (System.IO.Directory.Exists(sandbox)) System.IO.Directory.Delete(sandbox, true);
        }
        yield return null;
        Debug.Log("[E20 NAV LIVE PASS] Title, Almanac stack, adventure, authored selection and battle HUD, pause, resume and quit.");
    }

    private static Transform Find(Component root, string name) =>
        root.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == name);

    private static Transform Find(GameObject root, string name) =>
        root.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == name);

    private static void Tap(UIButton button, EventSystem events)
    {
        Require(button != null && button.isActiveAndEnabled, "E20 authored touchscreen control is active.");
        var pointer = new PointerEventData(events) { button = PointerEventData.InputButton.Left, pointerId = 4 };
        button.OnPointerDown(pointer);
        button.OnPointerUp(pointer);
        button.OnPointerClick(pointer);
    }
}
