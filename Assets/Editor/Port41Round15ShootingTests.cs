using System.Collections;
using System.Linq;
using GameLevel.RogueShooting;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;

public static class Port41Round15ShootingTests
{
    private static readonly string[] Menus =
    {
        "ShootingLevelMenu", "GodShootingMenu", "GodShootingPlantMenu",
        "PlayerShootingMenu", "AlmanacShootingMenu"
    };

    private static GameObject MenuPrefab(string name) => Resources.Load<GameObject>("ui/prefabs/" + name);

    public static void Run()
    {
        var catalog = M13AlmanacBrowser.Read<ShootingAlmanacIndexFile>("ui/data/ShootingAlmanacIndex");
        Require(catalog?.entries?.Length == 88 && catalog.roots?.Length == 21
            && catalog.entries.All(entry => entry != null && !string.IsNullOrWhiteSpace(entry.title)),
            "E18 real shooting catalog contains all 88 entries and 21 roots.");
        Require(Mathf.Approximately(UISafeAreaAdapter.TouchTargetPixels(264f), 88f),
            "E18 iPad Retina hit targets are at least 88 px.");

        foreach (string name in Menus)
        {
            var prefab = MenuPrefab(name);
            CheckAsset(prefab, name);
            Require(prefab.GetComponent<BaseMenu>() != null, $"E18 authored shooting page {name} is a menu.");
            CheckSafeArea(prefab, 2732, 2048);
            CheckSafeArea(prefab, 2048, 1536);
            CheckSafeArea(prefab, 1920, 1080);
        }
        var playerPrefab = Resources.Load<GameObject>("playerprefabs/Player");
        CheckAsset(playerPrefab, "Player");
        var player = playerPrefab.GetComponent<Player>();
        Require(player != null && player.center != null && player.healthSlider != null
            && player.weaponTransforms.Count > 0, "E18 the authored Player has its aim origin and rig.");
        CheckAsset(Resources.Load<GameObject>("playerprefabs/ShootingPlayer"), "ShootingPlayer");
        CheckAsset(Resources.Load<GameObject>("playerprefabs/HealthSlider"), "HealthSlider");
        Debug.Log("[E18 SHOOTING ASSETS PASS] Five real menus, three player prefabs, 88 entries and three safe areas.");
    }

    private static void CheckAsset(GameObject prefab, string name)
    {
        Require(prefab != null, $"E18 authored asset {name} loads.");
        foreach (var child in prefab.GetComponentsInChildren<Transform>(true))
            Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0,
                $"E18 {name}/{child.name} must have no missing components.");
        foreach (var text in prefab.GetComponentsInChildren<TMP_Text>(true))
            Require(text.font != null && text.fontSharedMaterial != null,
                $"E18 {name}/{text.name} must have valid TMP font and material.");
    }

    private static void CheckSafeArea(GameObject prefab, int width, int height)
    {
        var host = new GameObject("E18 shooting viewport", typeof(RectTransform), typeof(Canvas));
        host.SetActive(false);
        host.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var parent = (RectTransform)host.transform;
        parent.sizeDelta = new Vector2(1920f, 1920f / width * height);
        try
        {
            var instance = Object.Instantiate(prefab, parent, false);
            var adapter = UISafeAreaAdapter.Attach(instance);
            var safe = new Rect(40f, 27f, width - 92f, height - 70f);
            Require(adapter.ApplyViewport(safe, width, height),
                $"E18 apply the safe area of {width}x{height} to {prefab.name}.");
            if (!adapter.TryGetInteractiveBounds(out var bounds)) return;
            Vector2 min = parent.rect.min + Vector2.Scale(parent.rect.size,
                new Vector2(safe.xMin / width, safe.yMin / height));
            Vector2 max = parent.rect.min + Vector2.Scale(parent.rect.size,
                new Vector2(safe.xMax / width, safe.yMax / height));
            Require(bounds.xMin >= min.x - 1f && bounds.xMax <= max.x + 1f
                && bounds.yMin >= min.y - 1f && bounds.yMax <= max.y + 1f,
                $"E18 {prefab.name} controls stay within the {width}x{height} safe area.");
        }
        finally { Object.DestroyImmediate(host); }
    }

    public static IEnumerator RunLive()
    {
        var host = new GameObject("E18 shooting menu canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        GameObject events = EventSystem.current == null ? new GameObject("E18 shooting events", typeof(EventSystem)) : null;
        ShootingManager session = null;
        try
        {
            var menu = Object.Instantiate(MenuPrefab("ShootingLevelMenu"), host.transform, false);
            yield return null;
            Require(menu.GetComponent<UISafeAreaAdapter>() != null && menu.GetComponent<UIModalInput>() != null
                && UIModalInput.BlocksWorldInput, "E18 real menu mounts safe area and blocks lawn input.");
            Require(ShootingManager.TryBeginTouchSession(host.transform, () => menu.SetActive(true), out session, out var shootErr),
                $"E18 TryBeginTouchSession launches from the shooting menu: {shootErr}");
            menu.SetActive(false);
            yield return null;
            yield return null;
            session = ShootingManager.Instance;
            Require(session != null && session.board != null && session.ShootingPlayer != null
                && session.board.SceneLayout != null, "E18 opens the real player and Day arena from the menu.");
            var controls = session.TouchControls;
            var player = session.ShootingPlayer;
            var board = session.board;
            Canvas.ForceUpdateCanvases();
            var pad = controls.transform.Find("Safe shooting controls");
            var move = pad.Find("MoveStick").GetComponent<RogueShootingPointer>();
            var aim = pad.Find("AimStick").GetComponent<RogueShootingPointer>();
            var moveFinger = InputFor(move, 71, Vector2.right);
            var aimFinger = InputFor(aim, 72, Vector2.up);
            var wrongFinger = InputFor(aim, 73, Vector2.left);
            Vector3 initial = player.transform.position;
            move.OnPointerDown(moveFinger);
            aim.OnPointerDown(aimFinger);
            aim.OnDrag(wrongFinger);
            aim.OnPointerUp(wrongFinger);
            Require(controls.MoveFinger == 71 && controls.AimFinger == 72 && controls.Movement.x > 0.5f
                && controls.AimDirection.y > 0.5f,
                "E18 independent finger IDs, no stealing by another drag or release.");
            float deadline = Time.realtimeSinceStartup + 3f;
            while (player.transform.position.x <= initial.x + 0.02f && Time.realtimeSinceStartup < deadline)
                yield return null;
            Require(player.transform.position.x > initial.x + 0.02f,
                "E18 real player moves while a second finger aims.");
            int before = board.currentBulletNum;
            aim.OnPointerUp(aimFinger);
            var projectile = board.bulletArray.LastOrDefault(bullet => bullet != null && bullet.FreeAim);
            Require(controls.MoveFinger == 71 && !controls.AimFinger.HasValue
                && board.currentBulletNum > before && projectile != null
                && projectile.GetComponent<Port41DirectionalBulletMover>()?.direction.y > 0.5f,
                "E18 releasing right stick fires the real aimed projectile while left remains held.");

            controls.SetAimMode(ShootingAimMode.Automatic);
            yield return null;
            Require(controls.MoveFinger == 71 && !controls.AimFinger.HasValue
                && controls.AimDirection.x > 0.5f, "E18 automatic aim selects the existing arena target without consuming left input.");
            controls.SetAimMode(ShootingAimMode.Tap);
            var tap = pad.Find("TapAim").GetComponent<RogueShootingPointer>();
            var tapFinger = new PointerEventData(EventSystem.current)
            {
                pointerId = 81, button = PointerEventData.InputButton.Left,
                position = Camera.main.WorldToScreenPoint(player.AimOrigin + Vector3.up * 2f)
            };
            tap.OnPointerDown(tapFinger);
            tap.OnPointerUp(tapFinger);
            Require(controls.MoveFinger == 71 && !controls.AimFinger.HasValue
                && controls.AimDirection.y > 0.5f,
                "E18 a tap aims in world space independently of left input.");

            Rect bounds = board.SceneLayout.Bounds;
            player.transform.position = new Vector3(bounds.xMax + 8f, bounds.yMax + 8f, player.transform.position.z);
            yield return null;
            Require(bounds.Contains(player.transform.position), "E18 the player remains inside the authored board.");
            controls.SetAimMode(ShootingAimMode.Stick);
            aim.OnPointerDown(aimFinger);
            Require(controls.AimFinger == 72, "E18 right stick reacquires a new pointer after aim-mode change.");

            session.OpenLoadout();
            var modal = host.GetComponentInChildren<PlayerShootingMenu>();
            Require(modal != null && UIModalInput.BlocksWorldInput && !controls.MoveFinger.HasValue
                && !controls.AimFinger.HasValue && controls.Movement == Vector2.zero,
                "E18 opening the real choice menu immediately cancels both active touches.");
            move.OnPointerDown(moveFinger);
            Require(!controls.MoveFinger.HasValue, "E18 modal rejects new lawn movement.");
            var option = modal.options.FirstOrDefault(w => w != null && w.gameObject.activeInHierarchy && w.set);
            if (option != null) modal.SetOption(option);
            else modal.PopMenu();
            yield return null;
            yield return null;
            move.OnPointerDown(moveFinger);
            Require(controls.MoveFinger == 71, "E18 restored input accepts a fresh finger gesture.");
            move.OnCancel(new BaseEventData(EventSystem.current));
            Require(!controls.MoveFinger.HasValue && !controls.AimFinger.HasValue,
                "E18 a canceled gesture resets both controls.");
            move.OnPointerDown(moveFinger);
            aim.OnPointerDown(aimFinger);
            session.CloseTouchSession(true);
            Require(!controls.MoveFinger.HasValue && !controls.AimFinger.HasValue,
                "E18 leaving the shooting mode clears stored contact IDs synchronously.");
            yield return null;
            yield return null;
            Require(menu.activeSelf && Board.Instance == null && ShootingManager.Instance == null,
                "E18 shooting releases its board and returns to the actual shooting menu.");
        }
        finally
        {
            if (session != null) session.CloseTouchSession(returnToMenu: false);
            Object.DestroyImmediate(host);
            if (events != null) Object.DestroyImmediate(events);
        }
        yield return null;
        Debug.Log("[E18 SHOOTING LIVE PASS] Real arena, dual pointers, three aim modes, clamped movement and modal cleanup.");
    }

    private static PointerEventData InputFor(RogueShootingPointer pointer, int finger, Vector2 axis)
    {
        var rect = (RectTransform)pointer.transform;
        var point = rect.TransformPoint(rect.rect.center + axis * (rect.rect.width * 0.37f));
        return new PointerEventData(EventSystem.current)
        {
            pointerId = finger, button = PointerEventData.InputButton.Left,
            position = RectTransformUtility.WorldToScreenPoint(null, point)
        };
    }
}
