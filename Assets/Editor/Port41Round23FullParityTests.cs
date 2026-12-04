using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GameLevel;
using GameLevel.Abyss;
using PvZ_Fusion_Evolution.MaLiang;
using RhythmGame;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ZenGarden;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static class Port41Round23FullParityTests
{
    private const int Side = MaLiangCanvasData.resolution;
    private static readonly Color32 Paper = new Color32(252, 252, 252, 255);
    private static readonly Color32 DarkInk = new Color32(24, 24, 24, 255);
    private static readonly Color32 LeafGreen = new Color32(44, 154, 52, 255);
    private static readonly Color32 PetalsGold = new Color32(236, 178, 34, 255);
    private static readonly Color32 CherryRed = new Color32(214, 38, 38, 255);
    private static readonly Color32 VioletCap = new Color32(138, 86, 178, 255);

    private static string ScreenshotDir => Environment.GetEnvironmentVariable("PORT41_E26_CAPTURE_ROOT")
        ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../Codex_Runs/R23_Screenshots"));

    public static void Run()
    {
        VerifyStickFigureCoreMLAndRejections();
        VerifyBatch1ApisAndLocalization();
        Debug.Log("[E26 PASS] Stick-figure CoreML parity (8+ minimal sketches), bidirectional 224 normalization, gap-closed shapes, and 4.1 Batch 1/2 contracts passed.");
    }

    public static IEnumerator RunLive() => Port41Round22ModeTests.Flatten(RunGallery(23, ScreenshotDir));

    internal static IEnumerator RunGallery(int round, string screenshotDirectory,
        Func<Camera, Port41Round20TouchInput, Action<string>, IEnumerator> additional = null,
        bool includeParityScreens = true)
    {
        string suite = $"E{round + 3}";
        const int width = 2048, height = 1536;
        Require(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Metal,
            $"{suite} gallery requires the actual Metal scene renderer.");
        Require(SceneManager.GetActiveScene().path == Port41Round20RealTouchTests.ScenePath,
            $"{suite} is running in the authored level0 scene opened by the PlayMode runner.");
        yield return WaitFor(() => Object.FindObjectOfType<MainMenu>() != null, "level0 title initialized");

        var camera = Camera.main;
        var events = EventSystem.current;
        var module = events != null ? events.GetComponent<StandaloneInputModule>() : null;
        Require(camera != null && module != null && module.isActiveAndEnabled,
            $"{suite} uses the production scene camera and touch input module.");
        foreach (var host in new[] { GameAPP.canvas, GameAPP.canvasUp })
        {
            Require(host != null && host.TryGetComponent<Canvas>(out var canvas)
                && canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera == camera
                && host.TryGetComponent<GraphicRaycaster>(out _), $"{suite} uses both actual scene canvases.");
        }

        using var viewport = IOSDisplayAdapter.UseEditorViewport(new Rect(0, 30, width, height - 60),
            width, height, dpi: 264f, letterbox: true);
        var input = events.gameObject.AddComponent<Port41Round20TouchInput>();
        var previousInput = module.inputOverride;
        bool previousFocus = events.isFocused;
        var previousTarget = camera.targetTexture;
        var previousRect = camera.rect;
        float previousAspect = camera.aspect;
        var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = $"{suite} Retina gallery" };
        var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
        var captured = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            Require(target.Create(), $"{suite} creates a 2048×1536 framebuffer.");
            camera.targetTexture = target;
            camera.rect = new Rect(0, 0, 1, 1);
            module.inputOverride = input;
            events.SendMessage("OnApplicationFocus", true);
            yield return null;
            yield return null;
            Require(camera.pixelWidth == width && camera.pixelHeight == 1152 && events.pixelDragThreshold == 37,
                $"{suite} real camera and Retina touch routing are active ({camera.pixelRect}).");

            void Capture(string name)
            {
                if (name.StartsWith("r23-", StringComparison.Ordinal))
                    name = $"r{round}-{name.Substring(4)}";
                string file = name.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? name : name + ".png";
                Port41Round21VisionLetterboxTests.Capture(camera, target, pixels, file, screenshotDirectory, suite);
                Port41Round22ModeTests.ValidateFrame(camera, file, suite);
                Require(captured.Add(file), $"{suite} capture is unique: {file}.");
            }

            IEnumerator Steps(IEnumerator mode) => Port41Round22ModeTests.Flatten(mode);
            if (includeParityScreens)
                yield return Port41Round4PlayRunner.RunSuites(round,
                    ("Almanac animated previews", Steps(VerifyAlmanac(camera, Capture))),
                    ("Evolution tree", Steps(VerifyEvolutionTree(Capture))),
                    ("Challenge entry", Steps(VerifyChallengeMenu(Capture))),
                    ("MaLiang physical strokes", Steps(Port41Round23StickTouchTests.RunLive(camera, input, Capture))),
                    ("Adventure and plant data", Steps(VerifyDayAndPlantData(camera, input, Capture))),
                    ("Pause navigation and time restoration", Steps(VerifyPause(camera, input, Capture))),
                    ("Defeat reward summary", Steps(VerifyDefeat(camera, input, Capture))),
                    ("Travel navigation and shop", Steps(VerifyTravel(camera, input, Capture))),
                    ("Abyss reinforcement and lottery", Steps(VerifyAbyss(camera, input, Capture))),
                    ("ScratchOff", Steps(VerifyScratchOff(camera, input, Capture))),
                    ("Chest challenge", Steps(VerifyChest(camera, input, Capture))),
                    ("IZ HUD", Steps(VerifyIz(Capture))),
                    ("Jigsaw previews", Steps(VerifyJigsaw(Capture))),
                    ("Rhythm controls", Steps(VerifyRhythm(camera, input, Capture))),
                    ("Remaining authored boards and modes", Steps(Port41Round23ModeSweepTests.RunLive(camera, input, Capture))));

            yield return ReturnToTitle();
            if (additional != null)
                yield return additional(camera, input, Capture);
            yield return ReturnToTitle();
            if (includeParityScreens)
                for (int number = 1; number <= 18; number++)
                    Require(captured.Any(file => file.StartsWith($"r{round}-{number:00}-", StringComparison.Ordinal)),
                        $"{suite} gallery includes required live view {number:00}.");
            Debug.Log($"[{suite} GALLERY PASS] {captured.Count} authored 2048×1536 frames passed bounds, raycasts and black-bar checks.");
        }
        finally
        {
            input.Release();
            module.inputOverride = previousInput;
            events.SendMessage("OnApplicationFocus", previousFocus);
            Object.DestroyImmediate(input);
            camera.targetTexture = previousTarget;
            var adapter = GameAPP.gameAPP.GetComponent<IOSDisplayAdapter>();
            if (adapter != null && adapter.ClearCamera is Camera clear && clear.targetTexture == target)
                clear.targetTexture = previousTarget;
            camera.rect = previousRect;
            camera.aspect = previousAspect;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(pixels);
        }
    }

    internal static IEnumerator ReturnToTitle()
    {
        UIMgr.EnterMainMenu();
        yield return null;
        yield return WaitFor(() => Board.Instance == null
            && UIModalInput.CanReceive(Object.FindObjectOfType<MainMenu>()), "the title is active and accessible");
    }

    private static IEnumerator VerifyAlmanac(Camera camera, Action<string> capture)
    {
        yield return ReturnToTitle();
        GameAPP.config.disableMenuAnim = false;
        Object.FindObjectOfType<MainMenu>().EnterNormalMenu("AlmanacMenu");
        yield return WaitFor(() => Object.FindObjectOfType<Almanac>() != null, "the authored Almanac opens");
        yield return null;
        var menu = Object.FindObjectOfType<Almanac>();
        foreach (var (preview, axis, buttonName) in new[]
        {
            (menu.plant, menu.plantAxis, "PlantButton"), (menu.zombie, menu.zombieAxis, "ZombieButton")
        })
        {
            Require(preview != null && preview.activeInHierarchy && preview.TryGetComponent<SortingGroup>(out _),
                "E26 Sunflower and NormalZombie use active, sorted preview rigs.");
            var renderers = preview.GetComponentsInChildren<SpriteRenderer>()
                .Where(renderer => renderer.enabled && !renderer.forceRenderingOff && renderer.sprite != null
                    && renderer.name.IndexOf("shadow", StringComparison.OrdinalIgnoreCase) < 0).ToArray();
            Require(renderers.Length > 0, $"E26 {preview.name} has a visible preview body.");
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            Vector3 body = camera.WorldToViewportPoint(bounds.center);
            Vector3 anchor = camera.WorldToViewportPoint(axis.position);
            var button = menu.transform.Find(buttonName) as RectTransform;
            float previewBottom = camera.WorldToScreenPoint(bounds.min).y;
            Require(body.z > camera.nearClipPlane && body.z < camera.farClipPlane
                && Mathf.Abs(body.x - anchor.x) < .075f && Mathf.Abs(body.y - anchor.y) < .17f
                && body.x > .05f && body.x < .95f && body.y > .15f && body.y < .8f
                && button != null && previewBottom > ScreenRect(camera, button).yMax + 2f,
                $"E26 Almanac preview {preview.name} occupies its actual panel: body={body}, anchor={anchor}.");
        }
        capture("r23-01-almanac");

        menu.PushMenuUp("AlmanacPlantMenu");
        yield return WaitFor(() => Object.FindObjectOfType<AlmanacPlantMenu>() != null, "nested plant Almanac opens");
        Require(!menu.plant.activeInHierarchy && !menu.zombie.activeInHierarchy,
            "E26 navigating below the Almanac hides the standing previews.");
        Object.FindObjectOfType<AlmanacPlantMenu>().PopMenu();
        yield return null;
        Require(menu.plant.activeInHierarchy && menu.zombie.activeInHierarchy && UIModalInput.CanReceive(menu),
            "E26 backs out to both active previews.");
    }

    private static IEnumerator VerifyEvolutionTree(Action<string> capture)
    {
        yield return ReturnToTitle();
        Object.FindObjectOfType<MainMenu>().EnterNormalMenu("AdvantureEvolutionMenu");
        yield return WaitFor(() => Object.FindObjectOfType<AdvantureEvolutionMenu>() != null, "authored evolution menu opens");
        var menu = Object.FindObjectOfType<AdvantureEvolutionMenu>();
        var view = M13ProgressionView.Mount(menu.gameObject, false);
        yield return null;
        var node = view.Nodes.FirstOrDefault(button => button.GetComponentInChildren<TMP_Text>(true)?.text == "究极机枪炮台");
        Require(node != null && !node.GetComponentInChildren<TMP_Text>(true).enableWordWrapping
            && ((RectTransform)node.transform).sizeDelta.x >= 200f,
            "E26 the actual long evolution name remains on one line in its widened node.");
        capture("r23-16-evolution-tree");
    }

    private static IEnumerator VerifyChallengeMenu(Action<string> capture)
    {
        yield return ReturnToTitle();
        Object.FindObjectOfType<MainMenu>().EnterNormalMenu("ChallengeMenu");
        yield return WaitFor(() => GameObject.Find("ChallengeMenu") != null, "authored Challenge menu opens");
        yield return null;
        var challenge = GameObject.Find("ChallengeMenu");
        Require(challenge != null && challenge.GetComponentsInChildren<Transform>(true).Any(t => t.name == "MiniGames"),
            "E26 authored ChallengeMenu exposes native MiniGames.");
        capture("r23-02-challenge-menu");

        yield return ReturnToTitle();
        Object.FindObjectOfType<MainMenu>().EnterNormalMenu("HotLevelMenu");
        yield return WaitFor(() => GameObject.Find("HotLevelMenu") != null, "authored HotLevelMenu opens");
        yield return null;
        var hot = GameObject.Find("HotLevelMenu");
        var maLiangBtn = hot != null ? hot.GetComponentsInChildren<Advanture_Btn>(true)
            .FirstOrDefault(btn => btn.levelType == (int)LevelType.Challenge && btn.buttonNumber == 197) : null;
        Require(maLiangBtn != null && maLiangBtn.GetComponent<Image>()?.sprite != null
            && maLiangBtn.transform.parent != null
            && maLiangBtn.transform.parent.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text.Contains("神笔马良")),
            "E26 HotLevelMenu's MaLiang entry uses its authored icon and Chinese caption.");
    }

    internal static IEnumerator EnterBattle(LevelType type, int id, Camera camera, Port41Round20TouchInput input)
    {
        UIMgr.EnterGame((int)type, id);
        yield return WaitFor(() => Board.Instance != null && GameAPP.theBoardType == (int)type
            && GameAPP.theBoardLevel == id && (GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame
                || GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting), $"battle {type}/{id} intro progresses");
        if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting)
        {
            var hud = InGameUIMgr.Instance;
            Require(hud != null && hud.CreateAndAddCard((int)PlantType.Peashooter, quick: true) != null,
                $"E26 {type}/{id} adds the authored introductory deck card.");
            yield return null;
            yield return Tap(input, camera, FindGraphic(hud.gameObject, "StartGameButton"));
            yield return WaitFor(() => GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
                $"battle {type}/{id} starts from the actual Start control");
        }
        yield return null;
    }

    private static IEnumerator VerifyDayAndPlantData(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        yield return EnterBattle(LevelType.Advanture, 1, camera, input);
        var hud = InGameUIMgr.Instance;
        Port41Round20RealTouchTests.VerifyCleanBattleHud(hud, camera, camera.pixelRect, "E26");
        var plant = CreatePlant.Instance.SetPlant(2, 2, (int)PlantType.Peashooter)?.GetComponent<Plant>();
        Require(plant != null, "E26 the Day board has a live Peashooter for its detail view.");
        yield return null;
        capture("r23-05-day-hud");

        UIResourcesLoader.Push<PlantDataMenu>(UIType.PlantDataMenu, out var data);
        Require(data != null, "E26 opens the authored plant data menu.");
        data.plant = plant;
        Time.timeScale = 0f;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.Pause;
        yield return null;
        capture("r23-extra-plant-data");
        data.PopMenu();
        yield return null;
        Require(Time.timeScale > 0f && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
            "E26 plant data closes back to running battle time.");
    }

    private static IEnumerator VerifyPause(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        yield return EnterBattle(LevelType.Advanture, 1, camera, input);
        UIMgr.EnterPauseMenu(0);
        yield return WaitFor(() => PauseMenu.Instance != null, "authored in-game Pause menu opens");
        var pause = PauseMenu.Instance;
        Require(pause.lookBuff != null && pause.lookTreasure != null && pause.travelBuff != null && Time.timeScale == 0f,
            $"E26 PauseMenu binds all affordances and pauses the board. Buff={pause.lookBuff != null}, treasure={pause.lookTreasure != null}, new buff={pause.travelBuff != null}, speed={Time.timeScale}.");
        Require(!pause.lookTreasure.activeSelf, "E26 PauseMenu hides lookTreasure on non-Treasure boards.");
        Require(pause.travelBuff.GetComponentsInChildren<TMP_Text>().Any(label => label.text == "新查看词条"),
            "E26 PauseMenu exposes the localized new buff affordance.");
        capture("r23-12-pause-menu");
        yield return Tap(input, camera, pause.travelBuff.GetComponent<Graphic>());
        yield return WaitFor(() => GameObject.Find("TravelLookMenu") != null, "the new Pause buff viewer opens");
        GameObject.Find("TravelLookMenu").GetComponent<BaseMenu>().PopMenu();
        yield return null;
        Require(Time.timeScale == 0f && UIModalInput.CanReceive(pause), "E26 the buff viewer backs out to paused battle.");
        pause.PopMenu();
        yield return null;
        Require(Time.timeScale > 0f && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
            "E26 closing pause restores the running board.");

        yield return ReturnToTitle();
        yield return EnterBattle(LevelType.Challenge, (int)ChallengeLevel.TreasureMiner, camera, input);
        UIMgr.EnterPauseMenu(0);
        yield return WaitFor(() => PauseMenu.Instance != null, "PauseMenu opens on Treasure board");
        yield return null;
        pause = PauseMenu.Instance;
        Require(pause.lookTreasure != null && pause.lookTreasure.activeSelf, "E26 PauseMenu shows lookTreasure on Treasure boards.");
        yield return Tap(input, camera, pause.lookTreasure.GetComponent<Graphic>());
        yield return WaitFor(() => GameObject.Find("TreasureWarehouseMenu") != null, "the Pause treasure view opens");
        GameObject.Find("TreasureWarehouseMenu").GetComponent<BaseMenu>().PopMenu();
        yield return null;
        Require(Time.timeScale == 0f && UIModalInput.CanReceive(pause), "E26 the treasure view backs out to paused battle.");
        pause.PopMenu();
        yield return null;
        Require(Time.timeScale > 0f && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
            "E26 closing pause restores the running board.");
    }

    private static IEnumerator VerifyDefeat(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        yield return EnterBattle(LevelType.Advanture, 1, camera, input);
        var board = Board.Instance;
        board.boardStatistics ??= new BoardStatistics(board);
        board.boardStatistics.hasGodCoinReward = true;
        board.boardStatistics.godCoinsEarned = 42;
        board.boardStatistics.godCoinRewardDescription = "关卡奖励";
        UIMgr.EnterLoseMenu();
        yield return WaitFor(() => Object.FindObjectOfType<LoseMenu>()?.title?.text.Contains("42诸神币") == true,
            "the actual defeat screen displays the earned reward");
        capture("r23-13-lose-menu");
    }

    private static IEnumerator VerifyTravel(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        Object.FindObjectOfType<MainMenu>().EnterNormalMenu("TravelMenu");
        yield return WaitFor(() => Object.FindObjectOfType<TravelMenu>() != null, "authored Travel menu opens");
        yield return null;
        var menu = Object.FindObjectOfType<TravelMenu>();
        var title = menu.transform.Find("Background/Name") as RectTransform;
        var rogue = menu.GetComponentsInChildren<Advanture_Btn>()
            .FirstOrDefault(b => b.gameObject.activeInHierarchy && b.levelType == (int)LevelType.Survival && b.buttonNumber == (int)SurvivalLevel.TravelRogue)
            ?.GetComponent<Graphic>();
        var look = FindGraphic(menu.gameObject, "Look");
        Require(title != null && rogue != null && look != null
            && !ScreenRect(camera, title).Overlaps(ScreenRect(camera, rogue.rectTransform))
            && !ScreenRect(camera, title).Overlaps(ScreenRect(camera, look.rectTransform))
            && !ScreenRect(camera, rogue.rectTransform).Overlaps(ScreenRect(camera, look.rectTransform)),
            "E26 Travel plaza title, TravelRogue entry and Look button have independent bounds.");
        capture("r23-06-travel-menu");

        yield return Tap(input, camera, rogue);
        yield return WaitFor(() => Object.FindObjectOfType<MultipleChoiceMenu3>() != null && TravelRogueManager.Run != null,
            "the real TravelRogue plaque opens its active opening shop");
        yield return null;
        capture("r23-07-travel-rogue");
    }

    private static IEnumerator VerifyAbyss(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        Object.FindObjectOfType<MainMenu>().EnterNormalMenu("AbyssMenu");
        yield return WaitFor(() => GameObject.Find("AbyssMenu") != null, "authored Abyss menu opens");
        var main = GameObject.Find("AbyssMenu").GetComponent<BaseMenu>();
        var warehouse = AbyssManager.Data;
        Require(warehouse != null, "E26 has an isolated Abyss inventory.");
        for (int i = 0; i < 6; i++) warehouse.AddPlant(PlantType.Peashooter);

        main.PushMenuUp("AbyssStorageMenu");
        yield return WaitFor(() => Object.FindObjectOfType<AbyssStorageMenu>() != null, "authored Abyss storage opens");
        var storage = Object.FindObjectOfType<AbyssStorageMenu>();
        yield return null;
        yield return Tap(input, camera, storage.switchReinforceButton.HitGraphic);
        Require(storage.ReinforceMode, "E26 real storage reinforcement button opens its panel.");
        var reinforce = storage.GetReinforceData(PlantType.Peashooter);
        Require(reinforce != null, "E26 Peashooter reinforcement record is available.");
        var before = (reinforce.healthLevel, reinforce.speedLevel, reinforce.damageLevel);
        foreach (var button in new[] { storage.healthButton, storage.speedButton, storage.damageButton })
        {
            storage.UpdateReinforceText(PlantType.Peashooter);
            yield return null;
            yield return Tap(input, camera, button.HitGraphic);
        }
        Require(reinforce.healthLevel == before.Item1 + 1 && reinforce.speedLevel == before.Item2 + 1
            && reinforce.damageLevel == before.Item3 + 1, "E26 each visible reinforcement control applies its own upgrade.");
        capture("r23-08-abyss-storage");
        yield return Tap(input, camera, storage.removeToggle.targetGraphic);
        Require(storage.removeMode, "E26 the actual discard toggle selects discard mode.");
        int copies = warehouse.currentPlants.Count(plant => plant == PlantType.Peashooter);
        var tile = storage.GetComponentsInChildren<TheCard>(true)
            .First(candidate => candidate != null && candidate.gameObject.activeInHierarchy && candidate.thePlantType == PlantType.Peashooter);
        yield return Tap(input, camera, tile.GetComponent<Graphic>());
        Require(warehouse.currentPlants.Count(plant => plant == PlantType.Peashooter) == copies - 1,
            "E26 tapping an owned tile in discard mode removes one matching card.");
        storage.PopMenu();
        yield return null;

        main.PushMenuUp("AbyssLotteryMenu");
        yield return WaitFor(() => Object.FindObjectOfType<AbyssLotteryMenu>() != null, "authored Abyss lottery opens");
        var lottery = Object.FindObjectOfType<AbyssLotteryMenu>();
        warehouse.silverTicket = 10;
        yield return null;
        var silver = lottery.GetComponentsInChildren<TheButton>(true).Single(button => button.name == "Pool_Day_silver");
        yield return Tap(input, camera, silver.HitGraphic);
        yield return Tap(input, camera, FindGraphic(lottery.gameObject, "Tengle"));
        yield return WaitFor(() => lottery.GetComponentsInChildren<AbyssLotteryAnim>(true).Length == 10,
            "the silver ten-pull mounts ten loot previews");
        Require(warehouse.silverTicket == 0, "E26 ten-pull spends ten of the selected tickets.");
        yield return new WaitForSecondsRealtime(5.2f);
        capture("r23-09-abyss-ten-pull");
        yield return TapPoint(input, camera.pixelRect.center);
        yield return null;
        Require(lottery.GetComponentsInChildren<AbyssLotteryAnim>().Length == 0 && UIModalInput.CanReceive(lottery),
            "E26 tapping after reveal dismisses the results modal and restores the lottery.");
    }

    private static IEnumerator VerifyScratchOff(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        yield return EnterBattle(LevelType.Challenge, (int)ChallengeLevel.ScratchOff, camera, input);
        Require(LevelManager.TryGetLevelData(out var data) && data is ScratchOffLevelData, "E26 uses the actual ScratchOff challenge.");
        var card = Object.FindObjectsOfType<SpecialCard>().Single(value => value.name == "普通刮刮乐");
        Require(card.transform.Find("Text")?.GetComponent<TMP_Text>()?.text == card.name && card.theSeedCost == 50,
            "E26 mounted scratch InfoCard exposes its localized tier and cost.");
        var board = Board.Instance;
        board.theSun = 5000;
        yield return null;
        yield return Tap(input, camera, card.GetComponent<Graphic>());
        yield return WaitFor(() => Object.FindObjectOfType<ScratchOffMenu>() != null, "real InfoCard opens ScratchOff");
        var menu = Object.FindObjectOfType<ScratchOffMenu>();
        Require(board.theSun == 4950 && Time.timeScale == 0f && menu.cells.Count > 0,
            "E26 ScratchOff charges the opening ticket and pauses the live board.");
        var cell = menu.cells[0];
        var mask = cell.GetComponent<Graphic>();
        Require(mask != null, "E26 scratch tile uses its authored hit surface.");
        var surface = ScreenRect(camera, mask.rectTransform);
        var start = surface.center + new Vector2(-surface.width * .18f, 0);
        var end = surface.center + new Vector2(surface.width * .18f, 0);
        input.Begin(start);
        yield return null;
        input.Move(end);
        yield return null;
        input.End(end);
        yield return null;
        input.Release();
        Require(cell.scratchProgress > 0f, "E26 physical scratch gesture reveals the ticket.");
        capture("r23-10-scratch-menu");
        yield return Tap(input, camera, menu.refreshButton1.HitGraphic);
        Require(board.theSun == 4900 && cell.scratchProgress == 0f,
            "E26 the actual refresh control spends sun and replaces its row.");
        var unlocked = menu.cells.Where(tile => tile != null && tile.Unlocked).ToArray();
        foreach (var match in unlocked.Take(2))
        {
            menu.UpdateCell(match, PlantType.Peashooter);
            Reveal(match);
        }
        Require(menu.GetScratchData().TryGetValue(PlantType.Peashooter, out int matched) && matched == 2,
            "E26 two revealed matching scratch tiles are counted.");
        var finish = FindGraphic(menu.gameObject, "Exit");
        int priorPeashooters = PeashooterRewards();
        for (int attempt = 0; attempt < 2; attempt++)
        {
            yield return Tap(input, camera, finish);
            Require(menu.isActiveAndEnabled && Time.timeScale == 0f && board.theSun == 4900
                && PeashooterRewards() == priorPeashooters,
                "E26 an incomplete ticket stays open without awarding its exposed matches.");
        }
        var otherSymbols = menu.GetPlants().Where(type => type != PlantType.Peashooter).Distinct().ToArray();
        Require(otherSymbols.Length >= unlocked.Length - 2, "E26 the ticket has enough distinct authored symbols.");
        for (int i = 2; i < unlocked.Length; i++)
        {
            menu.UpdateCell(unlocked[i], otherSymbols[i - 2]);
            Reveal(unlocked[i]);
        }
        yield return Tap(input, camera, finish);
        Require(board.theSun == 4900 && PeashooterRewards() == priorPeashooters + 1,
            "E26 settling the fully revealed ticket delivers its matching plant card.");
        yield return null;
        Require(Time.timeScale > 0f && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
            "E26 scratch settlement restores running battle time.");

        static void Reveal(ScratchCell tile)
        {
            for (int row = 0; row < 10 && tile.scratchProgress < .4f; row++)
            for (int column = 0; column < 10; column++)
                tile.DrawAtUV(new Vector2((column + .5f) / 10f, (row + .5f) / 10f));
        }

        static int PeashooterRewards() => Object.FindObjectsOfType<DroppedCard>()
            .Count(card => card.theSeedType == (int)PlantType.Peashooter);
    }

    private static IEnumerator VerifyChest(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        yield return EnterBattle(LevelType.Challenge, (int)ChallengeLevel.ChestChallenge, camera, input);
        Require(LevelManager.TryGetLevelData(out var data) && data is ChestChallenge, "E26 uses the actual Chest challenge.");
        var hud = InGameUIMgr.Instance;
        var cards = hud.GetComponentsInChildren<SpecialCard>(true);
        var buy = cards.Single(card => card.name == "购买木质箱子");
        var silver = cards.Single(card => card.name == "购买白银箱子");
        var lucky = cards.Single(card => card.name == "升级幸运值");
        Require(!silver.gameObject.activeSelf && buy.theSeedCost == 100 && lucky.theSeedCost == 300,
            "E26 live challenge deck hides locked silver and displays the authored costs.");
        var board = Board.Instance;
        board.theSun = 1000;
        yield return null;
        yield return Tap(input, camera, buy.GetComponent<Graphic>());
        yield return Tap(input, camera, lucky.GetComponent<Graphic>());
        Require(Lawnf.Get1x1Plants(0, 0).Any(plant => plant != null && plant.thePlantType == 1410)
            && board.theSun == 600 && lucky.theSeedCost == 800,
            "E26 the real controls spawn the wooden chest, spend 400 sun, and set the next Luck price to 800.");
        capture("r23-11-chest-board");
    }

    private static IEnumerator VerifyIz(Action<string> capture)
    {
        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.IZ, 1);
        yield return WaitFor(() => Object.FindObjectOfType<InGameUI_IZ>() != null && Board.Instance?.isIZ == true,
            "authored IZ battle and seed bar are active");
        yield return null;
        capture("r23-17-iz-hud");
    }

    private static IEnumerator VerifyJigsaw(Action<string> capture)
    {
        yield return ReturnToTitle();
        var title = Object.FindObjectOfType<MainMenu>();
        Require(M16ModeMenuEntry.TryLaunch(title, M16ModeMenuEntry.Mode.Jigsaw, out var close, out var error),
            $"E26 Jigsaw opens its authored world: {error}.");
        try
        {
            yield return WaitFor(() => Object.FindObjectOfType<JigsawManager>() != null, "real Jigsaw scene is active");
            yield return null;
            var manager = Object.FindObjectOfType<JigsawManager>();
            var labels = manager.jigsawClips.Where(clip => clip != null)
                .Select(clip => clip.GetComponentInChildren<TextMeshPro>(true)?.text)
                .Where(label => !string.IsNullOrWhiteSpace(label)).Distinct().ToArray();
            Require(labels.Length >= 2, $"E26 Jigsaw correctly previews distinct buff labels: {string.Join(",", labels)}.");
            capture("r23-14-jigsaw");
        }
        finally { close?.Invoke(); }
    }

    private static IEnumerator VerifyRhythm(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        yield return EnterBattle(LevelType.Challenge, (int)ChallengeLevel.RhythmGame, camera, input);
        var manager = Object.FindObjectOfType<RhythmGameManager>();
        Require(manager != null && manager.tracks.Count == 4 && manager.tracks.All(t => t != null)
            && Board.Instance.GetComponentsInChildren<Canvas>(true).All(c => c.name != "Rhythm touch lanes"),
            "E26 real rhythm board renders four world-space tracks without surrogate lane UI.");
        for (int i = 1; i < manager.tracks.Count; i++)
            Require(Mathf.Abs(manager.tracks[i].transform.position.x - manager.tracks[i - 1].transform.position.x) > 0.5f,
                $"E26 rhythm tracks {i - 1} and {i} have independent world X coordinates.");
        yield return WaitFor(() => Object.FindObjectsOfType<FallingNote>().Any(note => note != null && note.gameObject.activeInHierarchy),
            "an actual chart note is visible in the highway");
        foreach (var note in Object.FindObjectsOfType<FallingNote>().Where(item => item != null && item.gameObject.activeInHierarchy))
        {
            Require(note.trackIndex >= 0 && note.trackIndex < manager.tracks.Count
                && Mathf.Abs(note.transform.position.x - manager.tracks[note.trackIndex].transform.position.x) < 0.05f,
                "E26 each falling note is aligned with its own world-space track.");
        }
        capture("r23-15-rhythm");
    }

    private static Graphic FindGraphic(GameObject root, string name)
    {
        var target = root.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(node => node.name == name && node.gameObject.activeInHierarchy);
        if (target == null) return null;
        if (target.TryGetComponent<Selectable>(out var action)) return action.targetGraphic;
        if (target.TryGetComponent<TheButton>(out var legacy)) return legacy.HitGraphic;
        if (target.TryGetComponent<UIButton>(out var sceneButton)) return sceneButton.HitGraphic;
        return target.GetComponent<Graphic>();
    }

    internal static IEnumerator Tap(Port41Round20TouchInput input, Camera camera, Graphic surface)
    {
        Require(surface != null && surface.isActiveAndEnabled, $"E26 touch target {surface?.name ?? "missing"} has an active authored graphic.");
        if (surface.depth < 0) yield return null;
        Canvas.ForceUpdateCanvases();
        var eventCamera = surface.canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : camera;
        Vector2 point = RectTransformUtility.WorldToScreenPoint(eventCamera,
            surface.rectTransform.TransformPoint(surface.rectTransform.rect.center));
        var data = new PointerEventData(EventSystem.current) { position = point };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, hits);
        var hit = hits.FirstOrDefault(result => result.module is GraphicRaycaster).gameObject;
        Require(hit != null && (hit == surface.gameObject || hit.transform.IsChildOf(surface.transform)),
            $"E26 touch at {point} reaches {surface.name}: first hit is {hit?.name ?? "none"}.");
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

    private static IEnumerator TapPoint(Port41Round20TouchInput input, Vector2 point)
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

    private static Rect ScreenRect(Camera camera, RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var low = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        var high = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        foreach (var corner in corners)
        {
            Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corner);
            low = Vector2.Min(low, point);
            high = Vector2.Max(high, point);
        }
        return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
    }

    private static void VerifyStickFigureCoreMLAndRejections()
    {
        MaLiangLocalRequest.ReleaseCoreML();
        try
        {
            MaLiangLocalRequest.WarmUpCoreML();
            Require(MaLiangCoreMLNative.IsLoaded() == 1, "E26 CoreML model loaded.");

            // Test bidirectional 224 upscale on small 60x80 sketch
            var smallImg = new byte[Side * Side * 3];
            for (int i = 0; i < smallImg.Length; i++) smallImg[i] = 255;
            for (int y = 90; y < 170; y++)
            for (int x = 100; x < 160; x++)
            {
                if (y == 90 || y == 169 || x == 100 || x == 159)
                {
                    int p = (y * Side + x) * 3;
                    smallImg[p] = smallImg[p + 1] = smallImg[p + 2] = 20;
                }
            }
            byte[] normSmall = MaLiangCoreMLEngine.NormalizedImage224(smallImg, Side, Side);
            int minY = 224, maxY = -1;
            for (int y = 0; y < 224; y++)
            for (int x = 0; x < 224; x++)
            {
                int p = (y * 224 + x) * 3;
                if (normSmall[p] < 244) { if (y < minY) minY = y; if (y > maxY) maxY = y; }
            }
            Require(maxY - minY >= 170, $"E26 NormalizedImage224 upscales small sketch (span={maxY - minY + 1}).");

            // Test gap-closed silhouette directly on a 224x224 open circle with a 6px finger gap
            byte[] normOpen = Build224OpenCircleWithGap();
            float tightMean = MaLiangCoreMLEngine.ComputeShapeDescriptor(normOpen).Average();
            float closedMean = MaLiangCoreMLEngine.ComputeGapClosedShapeDescriptor(normOpen).Average();
            Require(closedMean > tightMean * 1.8f,
                $"E26 ComputeGapClosedShapeDescriptor closes open finger gaps (tight={tightMean:F3}, closed={closedMean:F3}).");

            // Test 8 minimalist stick-figure sketches -> 0 rejections + reasonable Top-3 recognition
            var sketches = new (string Name, Color32[] Pixels, bool ExpectZombie, PlantType? ExpectedPlant)[]
            {
                ("Stick_Peashooter_Small", DrawStickPeashooter(), false, PlantType.Peashooter),
                ("Stick_SunFlower", DrawStickSunflower(), false, PlantType.SunFlower),
                ("Stick_WallNut_Oval", DrawStickWallNut(), false, PlantType.WallNut),
                ("Stick_CherryBomb", DrawStickCherryBomb(), false, PlantType.CherryBomb),
                ("Stick_TallNut_Skinny", DrawStickTallNut(), false, PlantType.TallNut),
                ("Stick_StarFruit", DrawStickStarFruit(), false, PlantType.StarFruit),
                ("Stick_PuffShroom", DrawStickPuffShroom(), false, PlantType.SmallPuff),
                ("Stick_Zombie", DrawStickZombie(), true, null),
            };

            using var req = new MaLiangLocalRequest();
            int accepted = 0;
            int expectedMatched = 0;
            foreach (var s in sketches)
            {
                req.Begin(s.Pixels, Side, Side, topDown: true);
                var res = req.Read();
                var top3 = res.GetTopCandidates(3);
                string summary = string.Join(", ", top3.Select(c => $"{c.name}[{(c.isZombie ? "Z" : "P")}:{c.type}]={c.similarity:F3}"));
                Debug.Log($"[E26 STICK] {s.Name}: recognized={res.recognized} rej={res.rejectionReason} sim={res.similarity:F3} top3=[{summary}]");
                Require(res.recognized && res.appearance.valid && top3.Length >= 1,
                    $"E26 minimalist stick figure {s.Name} accepted with candidates (rej={res.rejectionReason}).");
                accepted++;
                if (s.ExpectZombie ? top3.Any(c => c.isZombie) : top3.Any(c => !c.isZombie && c.plantType == s.ExpectedPlant.Value))
                    expectedMatched++;
            }
            Debug.Log($"[E26 STICK SUMMARY] accepted={accepted}/8, exactTop3={expectedMatched}/8");
            Require(accepted == sketches.Length && expectedMatched == sketches.Length,
                $"E26 every fixed minimalist sketch must match in Top-3 (accepted={accepted}/{sketches.Length}, top3={expectedMatched}/{sketches.Length}).");

            // Invalid drawings still rejected
            req.Begin(new Color32[Side * Side], Side, Side, topDown: true);
            var blankRes = req.Read();
            Require(!blankRes.recognized && blankRes.rejectionReason == "blank",
                $"E26 blank still rejected (got rec={blankRes.recognized}, rej={blankRes.rejectionReason}).");
            req.Begin(Port41Round21RecognitionTests.DrawNarrowLine(), Side, Side, topDown: true);
            var narrowRes = req.Read();
            Require(!narrowRes.recognized && narrowRes.rejectionReason == "narrow",
                $"E26 narrow 2px line still rejected (got rec={narrowRes.recognized}, rej={narrowRes.rejectionReason}, app={narrowRes.appearance.valid}).");
            req.Begin(Port41Round21RecognitionTests.DrawSolidFilled(), Side, Side, topDown: true);
            var solidRes = req.Read();
            Require(!solidRes.recognized && solidRes.rejectionReason == "solid",
                $"E26 solid block still rejected (got rec={solidRes.recognized}, rej={solidRes.rejectionReason}).");
        }
        finally
        {
            MaLiangLocalRequest.ReleaseCoreML();
        }
    }

    private static void VerifyBatch1ApisAndLocalization()
    {
        Require(Lawnf.GetName((int)PlantType.Peashooter) == "豌豆射手", "E26 Lawnf.GetName returns localized Chinese name.");
        Require(Lawnf.GetName((int)PlantType.Pumpkin) == "南瓜", $"E26 Pumpkin localized (got {Lawnf.GetName((int)PlantType.Pumpkin)}).");
        Require(Lawnf.GetName(29) == "大蒜", $"E26 id 29 localized (got {Lawnf.GetName(29)}).");
        Require(typeof(IClickable).IsAssignableFrom(typeof(GardenPrize)), "E26 GardenPrize implements IClickable.");
        Require(typeof(AbyssSword).GetMethod("OnTriggerEnter2D", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public) != null,
            "E26 AbyssSword implements OnTriggerEnter2D.");
        Require(typeof(AbyssSwordStar).GetMethod("CheckStatus", new[] { typeof(Zombie) }) != null,
            "E26 AbyssSwordStar implements CheckStatus(Zombie).");
        Require(typeof(AdvantureMenu).GetMethod("UpdateStarCount", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null,
            "E26 AdvantureMenu implements UpdateStarCount.");
        Require(typeof(LoseMenu).GetMethod("RefreshGodCoins", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public) != null,
            "E26 LoseMenu implements RefreshGodCoins.");
        Require(typeof(ScratchOffMenu).GetMethod("OnEndScratch", BindingFlags.Instance | BindingFlags.Public) != null
            && typeof(ScratchOffMenu).GetMethod("ScratchDataSettle", BindingFlags.Instance | BindingFlags.Public) != null,
            "E26 ScratchOffMenu implements OnEndScratch & ScratchDataSettle.");
        Require(typeof(AbyssStorageMenu).GetMethod("DoHealth", BindingFlags.Instance | BindingFlags.Public) != null
            && typeof(AbyssStorageMenu).GetMethod("DoDamage", BindingFlags.Instance | BindingFlags.Public) != null,
            "E26 AbyssStorageMenu implements DoHealth & DoDamage.");
        Require(typeof(ChestChallenge).GetMethod("ExecuteCommission", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public) != null,
            "E26 ChestChallenge implements ExecuteCommission.");
        Require(typeof(CreateZombie).GetMethod("SetZombieInAlmanac", new[] { typeof(Vector3), typeof(ZombieType) }) != null,
            "E26 CreateZombie implements SetZombieInAlmanac.");
    }

    internal static IEnumerator WaitFor(Func<bool> predicate, string failMessage, float timeout = 12f)
    {
        float deadline = Time.realtimeSinceStartup + timeout;
        while (Time.realtimeSinceStartup < deadline)
        {
            if (predicate()) yield break;
            yield return null;
        }
        throw new TimeoutException(failMessage);
    }

    private static byte[] ToTopDownRGB(Color32[] pixels)
    {
        byte[] rgb = new byte[pixels.Length * 3];
        for (int i = 0; i < pixels.Length; i++)
        {
            rgb[i * 3] = pixels[i].r;
            rgb[i * 3 + 1] = pixels[i].g;
            rgb[i * 3 + 2] = pixels[i].b;
        }
        return rgb;
    }

    private static Color32[] NewPaper()
    {
        var img = new Color32[Side * Side];
        Array.Fill(img, Paper);
        return img;
    }

    private static void DrawDot(Color32[] img, int cx, int cy, int r, Color32 c)
    {
        for (int y = Math.Max(0, cy - r); y <= Math.Min(Side - 1, cy + r); y++)
        for (int x = Math.Max(0, cx - r); x <= Math.Min(Side - 1, cx + r); x++)
        {
            int dx = x - cx, dy = y - cy;
            if (dx * dx + dy * dy <= r * r) img[y * Side + x] = c;
        }
    }

    private static void DrawLine(Color32[] img, int x0, int y0, int x1, int y1, int r, Color32 c)
    {
        int steps = Math.Max(1, Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)));
        for (int s = 0; s <= steps; s++)
            DrawDot(img, x0 + (x1 - x0) * s / steps, y0 + (y1 - y0) * s / steps, r, c);
    }

    private static void DrawArc(Color32[] img, int cx, int cy, int rx, int ry, float startDeg, float endDeg, int r, Color32 c)
    {
        int steps = 96;
        int prevX = 0, prevY = 0;
        for (int i = 0; i <= steps; i++)
        {
            float a = Mathf.Lerp(startDeg, endDeg, i / (float)steps) * Mathf.Deg2Rad;
            int x = Mathf.RoundToInt(cx + Mathf.Cos(a) * rx);
            int y = Mathf.RoundToInt(cy + Mathf.Sin(a) * ry);
            if (i > 0) DrawLine(img, prevX, prevY, x, y, r, c);
            prevX = x; prevY = y;
        }
    }

    private static byte[] Build224OpenCircleWithGap()
    {
        byte[] img = new byte[224 * 224 * 3];
        for (int i = 0; i < img.Length; i++) img[i] = 255;
        for (int y = 0; y < 224; y++)
        for (int x = 0; x < 224; x++)
        {
            float dx = x - 112f, dy = y - 112f;
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            if (Mathf.Abs(dist - 82f) <= 1.2f && !(x > 112 && Mathf.Abs(dy) <= 3.5f))
            {
                int p = (y * 224 + x) * 3;
                img[p] = img[p + 1] = img[p + 2] = 20;
            }
        }
        return img;
    }

    // 1. Small 70x80 unclosed Peashooter stick figure (open circle head + snout + stem + 2 leaves)
    private static Color32[] DrawStickPeashooter()
    {
        var img = NewPaper();
        DrawArc(img, 122, 112, 16, 15, 25f, 345f, 2, LeafGreen);
        DrawLine(img, 136, 112, 154, 112, 3, LeafGreen); // snout
        DrawDot(img, 127, 108, 2, DarkInk);               // eye
        DrawLine(img, 120, 127, 120, 164, 2, LeafGreen); // stem
        DrawLine(img, 120, 162, 102, 156, 2, LeafGreen); // left leaf
        DrawLine(img, 120, 162, 138, 156, 2, LeafGreen); // right leaf
        return img;
    }

    // 2. Minimal stick Sunflower (center circle + 8 dash petals + stem + leaves)
    private static Color32[] DrawStickSunflower()
    {
        var img = NewPaper();
        DrawArc(img, 128, 102, 20, 20, 15f, 355f, 2, DarkInk);
        for (int k = 0; k < 8; k++)
        {
            float a = k * Mathf.PI / 4f;
            DrawLine(img,
                Mathf.RoundToInt(128 + Mathf.Cos(a) * 24), Mathf.RoundToInt(102 + Mathf.Sin(a) * 24),
                Mathf.RoundToInt(128 + Mathf.Cos(a) * 38), Mathf.RoundToInt(102 + Mathf.Sin(a) * 38),
                3, PetalsGold);
        }
        DrawDot(img, 121, 98, 2, DarkInk);
        DrawDot(img, 135, 98, 2, DarkInk);
        DrawLine(img, 128, 122, 128, 192, 2, LeafGreen);
        DrawLine(img, 128, 180, 106, 170, 2, LeafGreen);
        DrawLine(img, 128, 180, 150, 170, 2, LeafGreen);
        return img;
    }

    // 3. Minimal oval + eyes WallNut
    private static Color32[] DrawStickWallNut()
    {
        var img = NewPaper();
        DrawArc(img, 128, 128, 36, 52, 10f, 350f, 2, DarkInk);
        DrawDot(img, 114, 116, 4, DarkInk);
        DrawDot(img, 142, 116, 4, DarkInk);
        DrawLine(img, 118, 140, 138, 140, 2, DarkInk);
        return img;
    }

    // 4. Two circles + V-stem CherryBomb
    private static Color32[] DrawStickCherryBomb()
    {
        var img = NewPaper();
        DrawArc(img, 96, 152, 24, 22, 15f, 350f, 2, CherryRed);
        DrawArc(img, 160, 152, 24, 22, 15f, 350f, 2, CherryRed);
        DrawLine(img, 96, 130, 128, 72, 2, LeafGreen);
        DrawLine(img, 160, 130, 128, 72, 2, LeafGreen);
        DrawDot(img, 89, 150, 2, DarkInk);
        DrawDot(img, 153, 150, 2, DarkInk);
        return img;
    }

    // 5. Tall skinny TallNut (narrow tall nut outline + heavy brow + eyes)
    internal static Color32[] DrawStickTallNut()
    {
        var img = NewPaper();
        DrawArc(img, 128, 128, 30, 74, 10f, 355f, 2, DarkInk);
        DrawLine(img, 108, 92, 126, 98, 2, DarkInk);
        DrawLine(img, 148, 92, 130, 98, 2, DarkInk);
        DrawDot(img, 118, 104, 3, DarkInk);
        DrawDot(img, 138, 104, 3, DarkInk);
        DrawLine(img, 118, 124, 138, 124, 2, DarkInk);
        return img;
    }

    // 6. 5-stroke star StarFruit
    private static Color32[] DrawStickStarFruit()
    {
        var img = NewPaper();
        var pts = new Vector2[5];
        for (int i = 0; i < 5; i++)
        {
            float a = (-90f + i * 72f) * Mathf.Deg2Rad;
            pts[i] = new Vector2(128 + Mathf.Cos(a) * 56, 128 + Mathf.Sin(a) * 56);
        }
        int[] order = { 0, 2, 4, 1, 3, 0 };
        for (int i = 0; i < 5; i++)
            DrawLine(img, (int)pts[order[i]].x, (int)pts[order[i]].y, (int)pts[order[i + 1]].x, (int)pts[order[i + 1]].y, 2, PetalsGold);
        DrawDot(img, 120, 124, 3, DarkInk);
        DrawDot(img, 136, 124, 3, DarkInk);
        return img;
    }

    // 7. Cap + stem PuffShroom
    private static Color32[] DrawStickPuffShroom()
    {
        var img = NewPaper();
        DrawArc(img, 128, 128, 34, 24, 180f, 360f, 2, VioletCap);
        DrawLine(img, 94, 128, 162, 128, 2, VioletCap);
        DrawLine(img, 116, 128, 116, 162, 2, DarkInk);
        DrawLine(img, 140, 128, 140, 162, 2, DarkInk);
        DrawLine(img, 116, 162, 140, 162, 2, DarkInk);
        DrawDot(img, 122, 145, 2, DarkInk);
        DrawDot(img, 134, 145, 2, DarkInk);
        return img;
    }

    // 8. Stick Zombie (round head + torso + forward reaching arms + 2 legs)
    private static Color32[] DrawStickZombie()
    {
        var img = NewPaper();
        DrawArc(img, 128, 72, 22, 22, 10f, 355f, 2, DarkInk);
        DrawDot(img, 118, 70, 2, DarkInk);
        DrawDot(img, 132, 70, 2, DarkInk);
        DrawLine(img, 128, 94, 128, 158, 3, DarkInk);   // torso
        DrawLine(img, 128, 112, 78, 118, 2, DarkInk);   // arm 1
        DrawLine(img, 128, 122, 82, 132, 2, DarkInk);   // arm 2
        DrawLine(img, 128, 158, 108, 210, 3, DarkInk);  // leg 1
        DrawLine(img, 128, 158, 148, 210, 3, DarkInk);  // leg 2
        return img;
    }
}
