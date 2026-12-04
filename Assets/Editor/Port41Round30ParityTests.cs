using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using GameLevel;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static Port41EngineeringTests;
using static Port41Round23FullParityTests;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static class Port41Round30ParityTests
{
    private const string PlaquePath = "ui/spirte/gamemenu/SeedChooser_Button2";
    private const int CursorOrder = 1000;
    private const int WheelLevel = (int)ChallengeLevel.WheelChallenge;
    private static readonly string[] SelectionActions = { "SaveCardGroup", "ShowLawn", "LookZombieInfo" };

    public static void Run()
    {
        CheckPlaque();
        CheckLevelLabels();

        var host = new GameObject("E33 drawing controls", typeof(RectTransform));
        try
        {
            var mode = host.AddComponent<MaLiangModeInput>();
            mode.ConfigureRecognition(host.transform, () => { });
            Require(host.GetComponentsInChildren<Button>(true).Length == 0,
                "E33 Standard MaLiang uses the authored brush cards without a floating shortcut.");
            mode.ConfigureCustom(host.transform, () => { });
            var button = host.GetComponentsInChildren<Button>(true).SingleOrDefault();
            Require(button != null && button.name == "绘制贴图"
                && button.GetComponentInChildren<TMP_Text>().text == "绘制贴图",
                "E33 Custom MaLiang retains the touch alternative to the D shortcut.");
        }
        finally { Object.DestroyImmediate(host); }
        Debug.Log("[E33 PASS] Authored plaque, adventure label bounds and MaLiang shortcut parity.");
    }

    private static void CheckPlaque()
    {
        var sprite = Resources.Load<Sprite>(PlaquePath);
        var style = typeof(EvolutionCardPanel).GetMethod("StyleButton",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        Require(sprite != null && style != null, "E33 the packaged plaque and shared styling API resolve.");
        var fixture = new GameObject("E33 plaque", typeof(RectTransform), typeof(Button));
        try
        {
            int clicks = 0;
            var button = fixture.GetComponent<Button>();
            style.Invoke(null, new object[] { button, "更多小游戏", (Action)(() => clicks++) });
            var image = button.targetGraphic as Image;
            var label = button.GetComponentInChildren<TMP_Text>();
            Require(image != null && image.sprite == sprite && image.type == Image.Type.Sliced
                && image.color == Color.white, "E33 the shared Button targets a white sliced authored plaque.");
            Require(label != null && !label.raycastTarget && !label.enableWordWrapping && label.enableAutoSizing
                && (label.fontStyle & FontStyles.Bold) != 0 && label.fontSizeMin == 16f && label.fontSizeMax == 24f
                && ((Color32)label.color).Equals(new Color32(28, 32, 68, 255))
                && label.rectTransform.offsetMin.x > 0 && label.rectTransform.offsetMax.x < 0,
                "E33 the plaque caption has padding, dark bold type and a clear touch target.");
            button.targetGraphic.color = new Color32(255, 224, 144, 255);
            button.onClick.Invoke();
            Require(image.color != Color.white && clicks == 1, "E33 state tint and click remain connected to the plaque.");
        }
        finally { Object.DestroyImmediate(fixture); }
    }

    private static void CheckLevelLabels()
    {
        var prefab = Resources.Load<GameObject>("ui/prefabs/MainMenu");
        Require(prefab != null, "E33 the authored main menu asset resolves.");
        string directory = Port41VerificationPaths.Scratch("e33-adventure-labels-" + Guid.NewGuid().ToString("N"));
        using var profile = EvolutionSaveProfiles.UseTestDirectory(directory);
        var original = GameAPP.advLevelCompleted;
        int originalRun = GameAPP.advantureZhouMu;
        var title = Object.Instantiate(prefab);
        var rgb = new Color(.23f, .42f, .61f, .25f);
        try
        {
            GameAPP.advLevelCompleted = new bool[46];
            SetLabel("BigLevel", "1");
            SetLabel("SmallLevel", "1");
            // First uncompleted 19 must display chapter 3 and sublevel 1.
            for (int i = 1; i < 19; i++) GameAPP.advLevelCompleted[i] = true;
            SetLabel("BigLevel", "3");
            SetLabel("SmallLevel", "1");
            for (int i = 19; i < 45; i++) GameAPP.advLevelCompleted[i] = true;
            SetLabel("BigLevel", "5");
            SetLabel("SmallLevel", "9");
            GameAPP.advLevelCompleted[45] = true;
            SetLabel("BigLevel", "1");
            SetLabel("SmallLevel", "1");
            Require(GameAPP.advantureZhouMu == 2, "E33 a fully cleared legacy campaign displays stage 1-1 of the second run.");

            void SetLabel(string name, string expected)
            {
                var node = Named(title, name);
                var label = node != null ? node.GetComponent<TMP_Text>() : null;
                var level = node != null ? node.GetComponent<AdvantureLevelText>() : null;
                Require(label != null && level != null, $"E33 {name} owns the authored text and refresh controller.");
                label.color = rgb;
                level.Refresh();
                Require(label.text == expected && label.overflowMode == TextOverflowModes.Overflow
                    && !label.enableWordWrapping && label.color == new Color(rgb.r, rgb.g, rgb.b, 1f),
                    $"E33 {name} displays {expected} as one complete opaque number.");
            }
        }
        finally
        {
            GameAPP.advLevelCompleted = original;
            Object.DestroyImmediate(title);
            GameAPP.advantureZhouMu = originalRun;
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    public static IEnumerator RunLive()
    {
        string directory = Environment.GetEnvironmentVariable("PORT41_E33_CAPTURE_ROOT")
            ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../Codex_Runs/R30_Screenshots"));
        return Port41Round22ModeTests.Flatten(RunGallery(30, directory, RunCampaign, includeParityScreens: false));
    }

    private static IEnumerator RunCampaign(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        IEnumerator Steps(IEnumerator scene) => Port41Round22ModeTests.Flatten(scene);
        yield return Port41Round4PlayRunner.RunSuites(30,
            ("Adventure selection, ordered world overlays and real tool use", Steps(CheckAdventure(camera, input, capture))),
            ("Title, playable plaques and authored Almanacs", Steps(CheckMenus(camera, input, capture))));
    }

    private static IEnumerator CheckAdventure(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        bool oldGlove = GameAPP.advLevelCompleted[3], oldHammer = GameAPP.advLevelCompleted[30];
        bool oldWheel = GameAPP.clgLevelCompleted[WheelLevel];
        bool oldDeveloper = GameAPP.developerMode;
        int oldDifficulty = GameAPP.difficulty;
        try
        {
            GameAPP.developerMode = false;
            GameAPP.difficulty = 2;
            GameAPP.advLevelCompleted[3] = GameAPP.advLevelCompleted[30] =
                GameAPP.clgLevelCompleted[WheelLevel] = false;
            UIMgr.EnterGame((int)LevelType.Advanture, 1);
            yield return WaitFor(() => InGameUIMgr.Instance != null
                && GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting,
                "Adventure 1-1 opens native free card selection");
            var hud = InGameUIMgr.Instance;
            var ui = hud.GetComponent<InGameUI>();
            var seedLib = hud.GetComponentInChildren<SeedLibrary>(true);
            Require(ui != null && seedLib != null && seedLib.cardPagesContainer != null
                && seedLib.transform.Find("CardLibraryTabs") == null,
                "E33 Adventure uses the native SeedLibrary without surrogate tab bars.");
            Require(ToolBanks(ui).All(bank => bank != null && !bank.activeInHierarchy),
                "E33 card selection suppresses all four battle tools.");
            AssertClean(GameAPP.canvas);
            AssertClean(GameAPP.canvasUp);
            var startRect = ScreenBounds(camera, Named(hud.gameObject, "StartGameButton"));
            var lower = Separate(camera, SelectionActions.Select(name => Named(hud.gameObject, name)).ToArray());
            Require(lower.All(rect => rect.center.y < camera.pixelRect.center.y && rect.xMin > startRect.xMax)
                && lower[0].center.y > lower[1].center.y
                && Mathf.Abs(lower[1].center.y - lower[2].center.y) <= 5f,
                "E33 authentic SeedLibrary places SaveCardGroup above the bottom ShowLawn/LookZombieInfo row.");
            for (int frame = 0; frame < 8; frame++) yield return null;
            capture("r30-card-selection-clean");

            var pea = seedLib.GetComponentsInChildren<CardUI>(true)
                .FirstOrDefault(card => card.gameObject.activeInHierarchy && card.theSeedType == (int)PlantType.Peashooter && card.CanSelectFromLibrary)
                ?? seedLib.GetComponentsInChildren<CardUI>(true)
                    .FirstOrDefault(card => card.theSeedType == (int)PlantType.Peashooter && card.CanSelectFromLibrary);
            Require(pea != null, "E33 the first authored SeedLibrary page contains selectable Peashooter.");
            yield return Tap(input, camera, pea.GetComponent<Graphic>());
            yield return Tap(input, camera, GraphicOn(Named(hud.gameObject, "StartGameButton")));
            yield return WaitFor(() => GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
                "the real Start button advances Adventure 1-1 to combat");
            var board = Board.Instance;
            board.newZombieWaveCountDown = 100f;
            board.theSun = Mathf.Max(board.theSun, 500);
            VerifyToolSet(camera, hud, ui, 1);
            AssertClean(GameAPP.canvas);
            AssertClean(GameAPP.canvasUp);
            capture("r30-tools-fresh-profile");

            yield return CheckHeldCard(camera, input, capture, hud, pea, board);
            yield return CheckSun(camera, input, capture, hud, board);

            GameAPP.advLevelCompleted[3] = true;
            hud.ShowBattleHud();
            yield return null;
            VerifyToolSet(camera, hud, ui, 2);
            GameAPP.advLevelCompleted[30] = true;
            hud.ShowBattleHud();
            yield return null;
            VerifyToolSet(camera, hud, ui, 3);
            var hammer = ui.HammerBank.GetComponentInChildren<Hammer>();
            Require(hammer != null && hammer.avaliable && hammer.CD <= .001f
                && hammer.cdMask != null && hammer.cdMask.fillAmount <= .001f,
                "E33 the first unlocked Hammer is ready, with no cooldown mask fill.");
            GameAPP.clgLevelCompleted[WheelLevel] = true;
            hud.ShowBattleHud();
            yield return null;
            VerifyToolSet(camera, hud, ui, 4);
            yield return CheckWideHud(camera, hud, ui);
            VerifyToolSet(camera, hud, ui, 4);
            capture("r30-tools-all-unlocked");

            yield return CheckTools(camera, input, board, ui, hammer);
            Debug.Log("[E33 HUD LIVE PASS] Real selections, cursor/coin visual ordering, both display sizes, locked tools and touch actions.");
        }
        finally
        {
            GameAPP.advLevelCompleted[3] = oldGlove;
            GameAPP.advLevelCompleted[30] = oldHammer;
            GameAPP.clgLevelCompleted[WheelLevel] = oldWheel;
            GameAPP.developerMode = oldDeveloper;
            GameAPP.difficulty = oldDifficulty;
        }
        yield return ReturnToTitle();
    }

    private static IEnumerator CheckHeldCard(Camera camera, Port41Round20TouchInput input, Action<string> capture,
        InGameUIMgr hud, CardUI pea, Board board)
    {
        var mouse = Mouse.Instance;
        Vector2 lawn = CellPoint(camera, board, 2, 2);
        Rect bank = ScreenBounds(camera, hud.SeedBank.transform);
        // Keep the real finger down, let the tile ghost settle, then drag its cursor above the bank.
        try
        {
            input.Begin(ScreenBounds(camera, pea.transform).center);
            yield return null;
            input.Move(lawn);
            yield return null;
            yield return null;
            var ghost = mouse.plantShadow != null ? mouse.plantShadow.GetComponent<SpriteRenderer>() : null;
            Require(ghost != null && ghost.sortingLayerName == "Default", "E33 the live placement shadow stays on the lawn layer.");
            input.Move(bank.center);
            yield return null;
            yield return null;
            var held = mouse.theItemOnMouse != null ? mouse.theItemOnMouse.GetComponent<SpriteRenderer>() : null;
            Require(held != null && held.sortingLayerName == "UI" && held.sortingOrder == CursorOrder
                && held.sortingOrder > GameAPP.canvas.GetComponent<Canvas>().sortingOrder
                && bank.Contains(camera.WorldToScreenPoint(held.transform.position)) && ghost.sortingLayerName == "Default",
                "E33 the held plant is physically over the SeedBank and sorts above its UI without elevating the ghost.");
            capture("r30-held-plant-over-seedbank");
            input.Move(lawn);
            yield return null;
            input.End(lawn);
            yield return null;
        }
        finally { input.Release(); }
        yield return WaitFor(() => FindPlant(board, 2, 2) is PeaShooter, "the same drag releases a real Peashooter onto the lawn");

        var cursor = ZombiePreview.CreateCursor((int)ZombieType.NormalZombie);
        try
        {
            var actor = cursor != null ? cursor.GetComponent<SpriteRenderer>() : null;
            Require(actor != null && actor.sortingLayerName == "UI" && actor.sortingOrder == CursorOrder,
                "E33 the I-Zombie preview uses the same above-HUD sorting contract.");
        }
        finally { if (cursor != null) Object.Destroy(cursor); }
    }

    private static IEnumerator CheckSun(Camera camera, Port41Round20TouchInput input, Action<string> capture,
        InGameUIMgr hud, Board board)
    {
        bool autoCollect = GameAPP.autoCollect;
        float delta = Time.captureDeltaTime;
        try
        {
            GameAPP.autoCollect = false;
            // Sample the fast native pickup animation in small, deterministic frame steps.
            Time.captureDeltaTime = 1f / 240f;
            int sunBefore = board.theSun;
            Require(Mouse.Instance.theItemOnMouse == null, "E33 the preceding plant drag releases the cursor before collection.");
            var coin = CreateCoin.Instance.SetCoin(2, 2, (int)ItemType.NormalSun, 0)?.GetComponent<Coin>();
            Require(coin != null, "E33 the real coin factory spawns a normal collectible sun.");
            yield return null;
            try
            {
                var screen = (Vector2)camera.WorldToScreenPoint(coin.transform.position);
                input.Begin(screen);
                yield return null;
                Require(coin != null && coin.theMoveType == 1, "E33 touching the live sun starts collection.");
                input.End(screen);
                yield return null;
            }
            finally { input.Release(); }
            Rect bank = ScreenBounds(camera, hud.SeedBank.transform);
            yield return WaitFor(() => coin != null && bank.Contains(camera.WorldToScreenPoint(coin.transform.position)),
                "the retained collection animation reaches the SeedBank before the sun is deposited", 3f);
            var renderers = coin.GetComponentsInChildren<Renderer>(true);
            var groups = coin.GetComponentsInChildren<SortingGroup>(true);
            Require(renderers.Length > 0 && renderers.All(item => OnCoinLayer(item.sortingLayerName, item.sortingOrder))
                && groups.All(item => OnCoinLayer(item.sortingLayerName, item.sortingOrder)),
                "E33 all world sun sprites and sorting groups render above the HUD and below the held cursor.");
            capture("r30-sun-over-seedbank");
            yield return WaitFor(() => coin == null && board.theSun == sunBefore + 25,
                "the sun completes the real collection and credits exactly 25");
        }
        finally
        {
            Time.captureDeltaTime = delta;
            GameAPP.autoCollect = autoCollect;
        }
    }

    private static bool OnCoinLayer(string layer, int order) => layer == "UI" && order >= 100 && order <= 900
        && order > GameAPP.canvas.GetComponent<Canvas>().sortingOrder
        && order > GameAPP.canvasUp.GetComponent<Canvas>().sortingOrder && order < CursorOrder;

    private static IEnumerator CheckWideHud(Camera camera, InGameUIMgr hud, InGameUI ui)
    {
        var retina = camera.targetTexture;
        var clear = GameAPP.gameAPP.GetComponent<IOSDisplayAdapter>().ClearCamera;
        var wide = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
        try
        {
            Require(wide.Create(), "E33 the alternate 1920x1080 framebuffer is ready.");
            using (IOSDisplayAdapter.UseEditorViewport(new Rect(0, 0, 1920, 1080), 1920, 1080, dpi: 264f, letterbox: true))
            {
                camera.targetTexture = wide;
                yield return null;
                yield return null;
                Require(camera.pixelWidth == 1920 && camera.pixelHeight == 1080, "E33 the wide HUD uses an actual 1920x1080 viewport.");
                VerifyToolSet(camera, hud, ui, 4);
            }
        }
        finally
        {
            camera.targetTexture = retina;
            if (clear != null) clear.targetTexture = retina;
            wide.Release();
            Object.DestroyImmediate(wide);
        }
        yield return null;
        yield return null;
        Require(camera.pixelWidth == 2048 && camera.pixelHeight == 1152, "E33 the gallery returns to the 2048x1536 iPad viewport.");
    }

    private static IEnumerator CheckTools(Camera camera, Port41Round20TouchInput input, Board board, InGameUI ui, Hammer hammer)
    {
        var mouse = Mouse.Instance;
        var shovel = ui.ShovelBank.GetComponentInChildren<ShovelMgr>();
        var glove = ui.GloveBank.GetComponentInChildren<GloveMgr>();
        Require(shovel != null && glove != null, "E33 the native unlocked tools have real controllers.");
        yield return Tap(input, camera, ToolGraphic(shovel));
        Require(mouse.theItemOnMouse == shovel.gameObject, "E33 real tap picks up the shovel.");
        yield return WorldTap(input, CellPoint(camera, board, 2, 2));
        Require(FindPlant(board, 2, 2) == null && !shovel.isPickUp, "E33 real lawn tap removes the planted Peashooter.");

        var plant = board.createPlant.SetPlant(2, 2, (int)PlantType.Peashooter)?.GetComponent<Plant>();
        Require(plant != null, "E33 the actual board creates the glove test plant.");
        yield return WaitFor(() => glove.avaliable, "the unlocked glove becomes usable");
        yield return Tap(input, camera, ToolGraphic(glove));
        Require(mouse.theItemOnMouse == glove.gameObject, "E33 real tap picks up the glove.");
        yield return WorldTap(input, CellPoint(camera, board, 2, 2));
        Require(mouse.thePlantOnGlove == plant.gameObject, "E33 the glove touch lifts the real plant.");
        yield return WorldTap(input, CellPoint(camera, board, 3, 2));
        Require(FindPlant(board, 2, 2) == null && FindPlant(board, 3, 2) == plant && mouse.thePlantOnGlove == null,
            "E33 the glove touch moves the same plant to the new tile.");

        Vector2 cell = CellPoint(camera, board, 5, 3);
        float x = board.SceneLayout?.WorldX(5) ?? mouse.GetBoxXFromColumn(5);
        var victim = board.createZombie.SetZombie(0, 3, (int)ZombieType.NormalZombie, x)?.GetComponent<Zombie>();
        Require(victim != null, "E33 Hammer has a real hostile target in its lane.");
        yield return null;
        victim.theOriginSpeed = victim.theSpeed = 0f;
        victim.theMaxHealth = 6000;
        victim.theHealth = 6000f;
        yield return Tap(input, camera, ToolGraphic(hammer));
        Require(mouse.theItemOnMouse == hammer.gameObject, "E33 real tap picks up the Hammer.");
        try
        {
            input.Begin(cell);
            yield return null;
            yield return null;
            Require(Vector2.Distance(camera.WorldToScreenPoint(hammer.transform.position), cell) < 85f,
                "E33 the held Hammer follows the finger onto the lawn.");
            input.End(cell);
            yield return null;
        }
        finally { input.Release(); }
        yield return WaitFor(() => (victim == null || victim.theStatus == 1 || victim.theHealth <= 0f)
            && hammer.CD > 0f && !hammer.avaliable && hammer.cdMask.fillAmount > 0f && !hammer.isPickUp,
            "the real Hammer strike executes its 1,000,000 MaxDamage bonk on AnimCrush and starts its visible cooldown");
    }

    private static IEnumerator CheckMenus(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        bool prevAdv9 = GameAPP.advLevelCompleted[9];
        GameAPP.advLevelCompleted[9] = true;
        try
        {
            yield return ReturnToTitle();
            var title = Object.FindObjectOfType<MainMenu>();
            yield return WaitFor(() => Port41Round29MenuTests.TitleIsIdle(title), "the real title enters its authored idle pose");
            AssertClean(title.gameObject);
            foreach (var (name, maximum) in new[] { ("BigLevel", 5), ("SmallLevel", 9) })
            {
                var label = Named(title.gameObject, name)?.GetComponent<TMP_Text>();
                Require(label != null && int.TryParse(label.text, out int number) && number >= 1 && number <= maximum
                    && !label.enableWordWrapping && label.overflowMode == TextOverflowModes.Overflow && label.color.a == 1f,
                    $"E33 {name} renders a complete legal Adventure level number.");
            }
            capture("r30-mainmenu-clean");
            yield return Tap(input, camera, GraphicOn(Named(title.gameObject, "ChallengeLevels")));
            yield return WaitFor(() => GameObject.Find("ChallengeMenu") != null, "the original title opens the native Challenge menu");
            var challenge = GameObject.Find("ChallengeMenu");
            Require(challenge != null, "E33 the original title opens the native Challenge menu.");
            yield return Tap(input, camera, GraphicOn(Named(challenge, "MiniGames")));
            var pageMini = Named(challenge, "PageMiniGames");
            Require(pageMini != null && pageMini.gameObject.activeInHierarchy
                && Named(challenge, "ModeHubGrid") == null,
                "E33 native MiniGames opens PageMiniGames without any surrogate ModeHubGrid.");
            AssertClean(challenge);
            capture("r30-challenge-minigames-clean");
            UIMgr.EnterOtherMenu();
            yield return null;
            var other = Object.FindObjectOfType<OtherMenu>();
            Require(other != null && UIModalInput.CanReceive(other) && Named(other.gameObject, "ModeHubGrid") == null,
                "E33 OtherMenu stays clean without any surrogate ModeHubGrid.");
            var close = other.transform.Find("Image");
            Require(close != null && close.GetComponentsInChildren<TMP_Text>().Any(label => label.text == "确定"),
                "E33 the original footer remains a clearly labeled close action.");
            capture("r30-othermenu-clean");
            other.PopMenu();
            yield return null;

            yield return ReturnToTitle();
            title = Object.FindObjectOfType<MainMenu>();
            yield return WaitFor(() => Port41Round29MenuTests.TitleIsIdle(title), "the restored title settles before Almanac navigation");
            yield return Tap(input, camera, GraphicOn(title.transform.Find("Grave/LowerButtons/Almanac")));
            var almanac = Object.FindObjectOfType<Almanac>();
            Require(almanac != null && UIModalInput.CanReceive(almanac), "E33 the original Almanac opens by touch.");
            AssertClean(almanac.gameObject);
            capture("r30-almanac-clean");
            yield return Tap(input, camera, GraphicOn(Named(almanac.gameObject, "PlantButton")));
            var plants = Object.FindObjectOfType<AlmanacPlantMenu>();
            Require(plants != null && UIModalInput.CanReceive(plants), "E33 the native plant Almanac still opens.");
            yield return WaitFor(() => !plants.TryGetComponent<Animator>(out var anim)
                || !anim.isActiveAndEnabled || anim.runtimeAnimatorController == null
                || (!anim.IsInTransition(0) && anim.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f),
                "AlmanacPlantMenu entrance settles");
            yield return null;
            AssertClean(plants.gameObject);
            capture("r30-almanac-plant-clean");
        }
        finally
        {
            GameAPP.advLevelCompleted[9] = prevAdv9;
        }
    }

    private static GameObject[] ToolBanks(InGameUI ui) => new[] { ui.ShovelBank, ui.GloveBank, ui.HammerBank, ui.WheelBank };

    private static void VerifyToolSet(Camera camera, InGameUIMgr hud, InGameUI ui, int expected)
    {
        var banks = ToolBanks(ui);
        for (int index = 0; index < banks.Length; index++)
            Require(banks[index] != null && banks[index].activeInHierarchy == (index < expected),
                $"E33 {banks[index]?.name ?? "missing tool"} matches the {expected}-tool unlock stage.");
        var tray = hud.SeedBank.activeInHierarchy ? hud.SeedBank : ui.ConveyorBelt;
        var row = Separate(camera, new[] { tray.transform }.Concat(banks.Take(expected).Select(bank => bank.transform))
            .Concat(new[] { hud.IngameMenu.transform, hud.SlowTrigger.transform, hud.ZombieNum.transform }).ToArray());
        for (int index = 1; index <= expected; index++)
            Require(row[index].xMin >= row[index - 1].xMax - 1f && row[index].center.y > camera.pixelRect.center.y,
                "E33 unlocked tools are packed in order after the top seed tray.");
    }

    private static void AssertClean(GameObject root)
    {
        bool Retired(string value) => !string.IsNullOrEmpty(value)
            && (value.StartsWith("演进", StringComparison.Ordinal) || value == "EvolutionMoney"
                || value == "Almanac evolution controls" || value == "图鉴检索"
                || value == "词条检索" || value == "全关卡浏览");
        Require(!root.GetComponentsInChildren<Transform>(true).Any(node => Retired(node.name))
            && !root.GetComponentsInChildren<TMP_Text>(true).Any(label => Retired(label.text?.Trim())),
            $"E33 {root.name} has no retired floating controls.");
    }

    private static Rect[] Separate(Camera camera, params Transform[] nodes)
    {
        Canvas.ForceUpdateCanvases();
        var frame = camera.pixelRect;
        var bounds = new Rect[nodes.Length];
        for (int i = 0; i < nodes.Length; i++)
        {
            Require(nodes[i] is RectTransform && nodes[i].gameObject.activeInHierarchy, "E33 the authored layout item is present and active.");
            var rect = bounds[i] = ScreenBounds(camera, nodes[i]);
            Require(rect.width > 0f && rect.height > 0f && rect.xMin >= frame.xMin - 2f && rect.xMax <= frame.xMax + 2f
                && rect.yMin >= frame.yMin - 2f && rect.yMax <= frame.yMax + 2f,
                $"E33 {nodes[i].name} stays inside the viewport ({rect}).");
            for (int j = 0; j < i; j++)
            {
                var other = bounds[j];
                bool overlaps = Mathf.Min(rect.xMax, other.xMax) - Mathf.Max(rect.xMin, other.xMin) > 1f
                    && Mathf.Min(rect.yMax, other.yMax) - Mathf.Max(rect.yMin, other.yMin) > 1f;
                Require(!overlaps, $"E33 {nodes[i].name} and {nodes[j].name} do not overlap.");
            }
        }
        return bounds;
    }

    private static Rect ScreenBounds(Camera camera, Transform node)
    {
        var rect = (RectTransform)node;
        var points = new Vector3[4];
        rect.GetWorldCorners(points);
        var canvas = rect.GetComponentInParent<Canvas>();
        Camera projection = canvas != null && canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : camera;
        var low = RectTransformUtility.WorldToScreenPoint(projection, points[0]);
        var high = low;
        foreach (var point in points)
        {
            var screen = RectTransformUtility.WorldToScreenPoint(projection, point);
            low = Vector2.Min(low, screen);
            high = Vector2.Max(high, screen);
        }
        return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
    }

    private static Transform Named(GameObject root, string name) =>
        root.GetComponentsInChildren<Transform>(true).FirstOrDefault(node => node.name == name);

    private static Graphic GraphicOn(Transform node)
    {
        if (node == null) return null;
        if (node.TryGetComponent<UIButton>(out var sceneButton)) return sceneButton.HitGraphic;
        if (node.TryGetComponent<TheButton>(out var legacyButton)) return legacyButton.HitGraphic;
        if (node.TryGetComponent<Selectable>(out var button)) return button.targetGraphic;
        return node.GetComponent<Graphic>();
    }

    private static Graphic ToolGraphic(Component tool) =>
        tool.GetComponentsInChildren<Graphic>().FirstOrDefault(graphic => graphic.isActiveAndEnabled && graphic.raycastTarget);

    private static Plant FindPlant(Board board, int column, int row) =>
        Lawnf.GetAllPlants(board).FirstOrDefault(plant => plant.thePlantColumn == column && plant.thePlantRow == row);

    private static Vector2 CellPoint(Camera camera, Board board, int column, int row) =>
        camera.WorldToScreenPoint(board.SceneLayout?.VisualCellCenter(column, row)
            ?? new Vector2(Mouse.Instance.GetBoxXFromColumn(column), 3.7f - (row + .5f) * 1.67f));

    private static IEnumerator WorldTap(Port41Round20TouchInput input, Vector2 point)
    {
        try
        {
            input.Begin(point);
            yield return null;
            input.End(point);
            yield return null;
        }
        finally { input.Release(); }
        yield return null;
    }
}
