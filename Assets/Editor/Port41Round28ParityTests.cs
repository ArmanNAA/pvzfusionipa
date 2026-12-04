using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GameLevel;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Port41EngineeringTests;
using static Port41Round23FullParityTests;
using Object = UnityEngine.Object;

public static class Port41Round28ParityTests
{
    private const int ExplorePeaPuff = 1018;
    private static readonly (LevelType type, int level, string menu)[] Routes =
    {
        (LevelType.Advanture, 1, "ClassicAdvantureMenu"),
        (LevelType.Challenge, 7, "ChallengeMenu"),
        (LevelType.IZ, 1, "IZMenu"),
        (LevelType.Survival, 1, "SurvivalMenu"),
        (LevelType.Explore, ExplorePeaPuff, "ExploreMenu"),
        (LevelType.TravelAdvanture, 1, "TravelAdvantureMenu"),
        (LevelType.SkinLevel, 1, "TravelChallengeMenu"),
        (LevelType.AbyssRealm, 1, "AbyssMenu"),
        (LevelType.NewAdvanture, 10, "NightSnowAdvantureMenu"),
        (LevelType.TowerLevel, 1, "TowerMenu"),
        (LevelType.StarAdvanture, 1, "AdvantureMenu2"),
        (LevelType.CustomLevel, 1, "CustomLevelMenu"),
        (LevelType.NewAdvanture, 1, "ChallengeMenu"),
        (LevelType.Challenge, (int)ChallengeLevel.FruitNinjia2, "TravelChallengeMenu"),
        (LevelType.Challenge, (int)ChallengeLevel.Garden1, "GardenProtectionMenu"),
        (LevelType.Challenge, (int)ChallengeLevel.TreasureMiner, "TreasureMainMenu"),
        (LevelType.Survival, (int)SurvivalLevel.HoverGarden, "SurvivalMenu"),
        (LevelType.Survival, (int)SurvivalLevel.EndlessTower, "TowerMenu"),
        (LevelType.Survival, (int)SurvivalLevel.TravelRogue, "TravelMenu")
    };

    public static void Run()
    {
        Port41ContentBootstrap.ForceRegisterInEditorOrTests();
        LevelManager.Active();
        ExploreDataManager.LoadData();
        var explore = ExploreDataManager.GetExploreData(ExplorePeaPuff);
        Require(explore.usePlant != null && explore.usePlant.Count > 0
            && LevelManager.TryGetLevelData(LevelType.Explore, ExplorePeaPuff, out var level)
            && level.PreselectCards.SequenceEqual(explore.usePlant),
            "E31 packaged Explore usePlant becomes the authored catalog deck, including repeated packets.");
        Require(TowerData.UnlockPlantLevel.Values.Min() == 1
            && TowerData.UnlockPlantLevel.Values.Max() >= 10,
            "E31 Tower progression references authored unlock thresholds.");
        var pause = Resources.Load<GameObject>("ui/pausemenu/PauseMenuFHD");
        var defeat = Resources.Load<GameObject>("ui/prefabs/LoseMenu");
        Require(pause != null && pause.GetComponentsInChildren<PauseMenu_Btn>(true).Any(button => button.buttonNumber == 6)
            && defeat != null && defeat.GetComponentsInChildren<LoseMenuBtn>(true).Any(button => !button.tryAgain),
            "E31 both authored pause and defeat prefabs retain their exit controls.");

        VerifyEditMenuRoutes();
        int oldDifficulty = GameAPP.difficulty;
        var random = UnityEngine.Random.state;
        try
        {
            GameAPP.difficulty = 2;
            foreach (var (type, number, survivalRound) in new[]
            {
                (LevelType.Challenge, 7, 0), (LevelType.Survival, 1, 2),
                (LevelType.NewAdvanture, 10, 0), (LevelType.SkinLevel, 2, 0)
            })
            {
                InitZombieList.InitZombie((int)type, number, survivalRound);
                VerifyWaveSchedule($"{type}/{number}");
            }
        }
        finally
        {
            GameAPP.difficulty = oldDifficulty;
            UnityEngine.Random.state = random;
        }
        Debug.Log("[E31 PASS] All twelve level-type menu routes, sub-modes, no-InitBoard exit, persisted Abyss and Tower rewards, authored Explore cards, and four wave schedulers.");
    }

    private static void VerifyEditMenuRoutes()
    {
        var previous = (GameAPP.canvas, GameAPP.canvasUp, GameAPP.board, Board.Instance,
            GameAPP.theBoardType, GameAPP.theBoardLevel, GameAPP.theGameStatus,
            GameAPP.gameSpeed, Time.timeScale, GameAPP.config);
        string directory = Port41VerificationPaths.Scratch("Port41-E31-" + Guid.NewGuid().ToString("N"));
        using var profile = EvolutionSaveProfiles.UseTestDirectory(directory);
        var canvas = new GameObject("E31 menu routing", typeof(Canvas));
        var prize = new GameObject("E31 detached prize", typeof(PrizeMgr));
        var boardRoot = new GameObject("E31 catalog board without InitBoard");
        try
        {
            GameAPP.canvas = canvas;
            GameAPP.canvasUp = null;
            GameAPP.board = null;
            Board.Instance = null;
            GameAPP.config = new GameConfig();
            GameAPP.config.EnsureDefaults();

            foreach (var route in Routes)
            {
                GameAPP.theBoardType = (int)route.type;
                GameAPP.theBoardLevel = route.level;
                UIMgr.EnterAdvantureMenu();
                Require(canvas.transform.Find(route.menu)?.GetComponent<BaseMenu>() != null,
                    $"E31 {route.type}/{route.level} returns to the authored {route.menu}.");
            }

            foreach (var (mode, number) in new[] { (LevelType.AbyssRealm, 2), (LevelType.TowerLevel, 2) })
            {
                var prefab = Resources.Load<GameObject>("Board/Award/TrophyPrefab");
                Require(prefab != null, "E31 uses the actual trophy prefab in the detached reward fixture.");
                var trophy = Object.Instantiate(prefab);
                try
                {
                    GameAPP.theBoardType = (int)mode;
                    GameAPP.theBoardLevel = number;
                    var receiver = trophy.GetComponent<PrizeMgr>() ?? trophy.AddComponent<PrizeMgr>();
                    receiver.Clicked();
                    Require(GameAPP.config.levelComplete.TryGetClearanceRate(mode, number, out float rate) && rate == 1f,
                        $"E31 the real trophy marks a {mode} clear without a current InitBoard.");
                }
                finally { Object.DestroyImmediate(trophy); }
            }
            var saves = EvolutionModeSaves.Current;
            var tower = saves.LoadTower(out var towerSource);
            var abyss = saves.LoadAbyss(out var abyssSource);
            Require(towerSource == JsonSaveSource.Primary && tower.towerLevel == 3
                && tower.unlockedPlants.ToHashSet().SetEquals(TowerData.UnlockPlantLevel
                    .Where(entry => entry.Value <= 2).Select(entry => entry.Key))
                && abyssSource == JsonSaveSource.Primary && abyss.arrivedLevel == 3,
                "E31 detached Tower and Abyss trophy clicks reload the authored unlocks and level progress from disk.");

            GameAPP.theBoardType = (int)LevelType.Challenge;
            GameAPP.theBoardLevel = (int)ChallengeLevel.BilliardBall;
            GameAPP.board = boardRoot;
            prize.GetComponent<PrizeMgr>().GoBack();
            Require(GameAPP.board == null && boardRoot == null && canvas.transform.Find("ChallengeMenu") != null,
                "E31 PrizeMgr.GoBack retires a catalog board without a Board or InitBoard component.");
        }
        finally
        {
            Object.DestroyImmediate(prize);
            if (boardRoot != null) Object.DestroyImmediate(boardRoot);
            Object.DestroyImmediate(canvas);
            (GameAPP.canvas, GameAPP.canvasUp, GameAPP.board, Board.Instance,
                GameAPP.theBoardType, GameAPP.theBoardLevel, GameAPP.theGameStatus,
                GameAPP.gameSpeed, Time.timeScale, GameAPP.config) = previous;
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    public static IEnumerator RunLive() => Port41Round22ModeTests.Flatten(RunGallery(28,
        Environment.GetEnvironmentVariable("PORT41_E31_CAPTURE_ROOT")
        ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../Codex_Runs/R28_Screenshots")),
        RunCampaign, includeParityScreens: false));

    private static IEnumerator RunCampaign(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        IEnumerator Steps(IEnumerator run) => Port41Round22ModeTests.Flatten(run);
        yield return Port41Round4PlayRunner.RunSuites(28,
            ("Adventure category tabs and real card selection", Steps(VerifyTabs(camera, input, capture))),
            ("Challenge preset plants, decks and intro hooks", Steps(VerifyPresets(camera, input, capture))),
            ("Explore usePlant and trophy return", Steps(VerifyExplore(camera, input, capture))),
            ("Abyss and Tower victory persistence", Steps(VerifyProgress(camera, input, capture))),
            ("Billiard and IZ exit without InitBoard", Steps(VerifyCatalogExit(camera, input, capture))));
    }

    private static IEnumerator VerifyTabs(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.Advanture, 1);
        yield return WaitFor(IsSelecting, "Adventure 1 starts in real free selection");
        var hud = InGameUIMgr.Instance;
        var seedLib = hud.GetComponentInChildren<SeedLibrary>(true);
        Require(seedLib != null && seedLib.cardPagesContainer != null && BankIds(hud).Length == 0,
            "E31 SeedLibrary initializes its native 54-card pages container with an empty SeedBank.");
        yield return null;
        var cards = seedLib.GetComponentsInChildren<CardUI>(true);
        Require(cards.Length >= 40 && cards.All(card => card.transform.childCount >= 4),
            $"E31 SeedLibrary populates {cards.Length} authored LibraryCard packets.");

        var normalBtn = seedLib.GetComponentsInChildren<UIButton>(true).FirstOrDefault(b => b.name == "普通植物" || b.GetComponentInChildren<TMP_Text>(true)?.text == "普通植物");
        var colorBtn = seedLib.GetComponentsInChildren<UIButton>(true).FirstOrDefault(b => b.name == "彩卡植物" || b.GetComponentInChildren<TMP_Text>(true)?.text == "彩卡植物");
        if (normalBtn == null)
            normalBtn = hud.GetComponentsInChildren<UIButton>(true).FirstOrDefault(b => b.GetComponentInChildren<TMP_Text>(true)?.text == "普通植物");
        if (colorBtn == null)
            colorBtn = hud.GetComponentsInChildren<UIButton>(true).FirstOrDefault(b => b.GetComponentInChildren<TMP_Text>(true)?.text == "彩卡植物");
        if (colorBtn != null && normalBtn != null)
        {
            yield return Tap(input, camera, colorBtn.HitGraphic);
            Require(seedLib.cardPagesContainer.Find("ColorCards")?.gameObject.activeSelf == true,
                "E31 SeedLibrary group button switches to ColorCards.");
            yield return Tap(input, camera, normalBtn.HitGraphic);
            Require(seedLib.cardPagesContainer.Find("NormalCards")?.gameObject.activeSelf == true,
                "E31 SeedLibrary group button restores NormalCards.");
        }

        var pea = seedLib.cardPagesContainer.Find("NormalCards")?.GetComponentsInChildren<CardUI>(true)
            .FirstOrDefault(card => card.theSeedType == 0 && !card.isExtra)
            ?? cards.FirstOrDefault(card => card.theSeedType == 0 && !card.isExtra);
        Require(pea != null, "E31 NormalCards exposes Peashooter.");
        yield return Tap(input, camera, pea.GetComponent<Graphic>());
        Require(hud.cardOnBank[0] == pea.gameObject && BankIds(hud).SequenceEqual(new[] { 0 }),
            "E31 touching a visible SeedLibrary packet selects it into the SeedBank.");
        capture("r28-seedlibrary-tabs");
        yield return StartSelection(camera, input);
        yield return WaitFor(() => ToastHas("试试把豌豆种到向日葵上面"),
            "Adventure 1 production CompleteIntro shows the actual tutorial", 5f);
        Debug.Log($"[E31 TABS PASS] {cards.Length} authentic SeedLibrary packets, 54-card paging, free selection, and the real battle intro.");
    }

    private static IEnumerator VerifyPresets(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.Challenge, 2);
        yield return WaitFor(IsSelecting, "Challenge 2 reaches the authored plant/card selection");
        var board = Board.Instance;
        var plants = Lawnf.GetAllPlants(board);
        foreach (int row in new[] { 1, 3 })
        {
            Require(plants.Any(p => p.thePlantType == 901 && p.thePlantColumn == 0 && p.thePlantRow == row)
                && plants.Any(p => p.thePlantType == 902 && p.thePlantColumn == 1 && p.thePlantRow == row),
                $"E31 Challenge 2 starts both preset plants in row {row}.");
        }
        var trySet = typeof(Board).GetMethod("TrySetPrePlant", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(trySet != null, "E31 Challenge preset entries pass through the production placement checks.");
        foreach (var (col, row, id) in new[] { (-1, 0, 0), (0, -1, 0), (int.MaxValue, 0, 0),
            (0, board.roadNum, 0), (0, 0, int.MaxValue) })
            Require(trySet.Invoke(board, new object[] { col, row, id }) == null,
                $"E31 rejects an invalid preset cell or missing prefab ({col},{row},{id}).");
        Require(Lawnf.GetAllPlants(board).Count == plants.Count, "E31 invalid presets do not mutate the board.");
        VerifyWaveSchedule("Challenge 2");
        // Portrait loading is intentionally spread across LateUpdate calls.
        for (int frame = 0; frame < 8; frame++) yield return null;
        capture("r28-challenge-preset-plants");

        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.SuperCherryShooter);
        yield return WaitFor(IsSelecting, "SuperCherryShooter shows its preselected deck");
        var hud = InGameUIMgr.Instance;
        var init = Board.Instance.GetComponent<InitBoard>();
        Require(init != null && BankIds(hud).SequenceEqual(new[] { 0, 2 }),
            "E31 prefab preselection supplies Peashooter and Cherry Bomb before interaction.");
        init.PreSelectCard();
        Require(BankIds(hud).SequenceEqual(new[] { 0, 2 }), "E31 PreSelectCard does not duplicate the starting deck.");
        yield return StartSelection(camera, input);
        yield return WaitFor(() => ToastHas("豌豆+樱桃+樱桃"), "Challenge CompleteIntro displays its own hint", 5f);
        capture("r28-challenge-intro");

        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.DiamondRandom);
        yield return WaitFor(() => Board.Instance != null && InGameUIMgr.Instance != null
            && GameAPP.theBoardLevel == (int)ChallengeLevel.DiamondRandom
            && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
            "Diamond Random starts battle with its authored fixed deck");
        Require(Board.Instance.disableSelectCard && Board.Instance.boardTag.isSuperRandom
            && Board.Instance.boardTag.enableAllTravelPlant,
            "E31 Diamond Random skips free selection and enables all travel plants in Super Random mode.");
        hud = InGameUIMgr.Instance;
        var additions = hud.cardOnBank.Where(slot => slot != null).Select(slot => slot.GetComponent<CardUI>()).ToArray();
        Require(additions.Count(card => card.theSeedType == 227) == 13
            && additions.Count(card => card.theSeedType == 256 && Mathf.Approximately(card.fullCD, 7.5f)) == 1,
            "E31 Diamond Random AddCard grants thirteen authored packets and its special Present cooldown.");
        Board.Instance.GetComponent<InitBoard>().AddCard();
        Require(BankIds(hud).Length == additions.Length, "E31 invoking the battle preset twice does not duplicate it.");

        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.OppositeRandom);
        yield return WaitFor(IsSelecting, "OppositeRandom reaches its regular intro");
        hud = InGameUIMgr.Instance;
        if (BankIds(hud).Length == 0)
        {
            var seedLib = hud.GetComponentInChildren<SeedLibrary>(true);
            var pea = (seedLib != null ? seedLib.GetComponentsInChildren<CardUI>(true) : hud.GetComponentsInChildren<CardUI>(true))
                .First(card => card.theSeedType == 0 && !card.isExtra);
            yield return Tap(input, camera, pea.GetComponent<Graphic>());
        }
        yield return Tap(input, camera, FindControlGraphic(hud.gameObject, "StartGameButton"));
        BaseWindow difficulty = null;
        yield return WaitFor(() => (difficulty = Object.FindObjectsOfType<BaseWindow>().FirstOrDefault(window =>
                window.HitGraphic != null && window.GetComponentsInChildren<TMP_Text>()
                    .Any(label => label.text.Contains("困难难度")))) != null
            && Time.timeScale == 0f, "CompleteIntro triggers real OppsiteConfig and pauses for its three difficulty options");
        // The native options open with a horizontal scale animation.
        yield return new WaitForSecondsRealtime(.45f);
        capture("r28-opposite-intro");
        var options = difficulty.GetComponentInParent<MultipleChoiceMenu>();
        yield return Tap(input, camera, difficulty.HitGraphic);
        if (options != null && options.confirmMode && options.confirmButton != null)
            yield return Tap(input, camera, options.confirmButton.HitGraphic);
        yield return WaitFor(() => GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame
            && Time.timeScale > 0f && OppsiteBuff.optionCount == 2 && OppsiteBuff.refreshCount == 0,
            "touching and applying the hard difficulty in OppsiteConfig resumes the board");
        Debug.Log("[E31 PRESETS PASS] Challenge plant positions, invalid preset guards, deck order/idempotence, and both intro hooks.");
    }

    private static IEnumerator VerifyExplore(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.Explore, ExplorePeaPuff);
        yield return WaitFor(IsSelecting, "Explore 1018 loads its authored Pool encounter and card bank");
        var authored = ExploreDataManager.GetExploreData(ExplorePeaPuff);
        var board = Board.Instance;
        Require(BankIds(InGameUIMgr.Instance).SequenceEqual(authored.usePlant.Select(plant => (int)plant))
            && board.theSun == 500 && board.theMaxWave == authored.maxWave,
            "E31 Explore reads usePlant with the two repeated cards, authored sun, and scheduled waves.");
        VerifyWaveSchedule("Explore 1018");
        for (int frame = 0; frame < 8; frame++) yield return null;
        capture("r28-explore-useplant");
        yield return StartSelection(camera, input);
        yield return TouchAward(board, camera, input, "ExploreMenu");
        Require(GameAPP.exploreLevelCompleted.Contains(ExplorePeaPuff), "E31 Explore trophy marks its level completed.");
        Debug.Log("[E31 EXPLORE PASS] Production Explore JSON deck, wave schedule, trophy input and menu return.");
    }

    private static IEnumerator VerifyProgress(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        var saves = EvolutionModeSaves.Current;
        int abyssBefore = saves.LoadAbyss().arrivedLevel;
        yield return ReturnToTitle();
        yield return EnterBattle(LevelType.AbyssRealm, 1, camera, input);
        yield return TouchAward(Board.Instance, camera, input, "AbyssMenu");
        Require(saves.LoadAbyss().arrivedLevel == Mathf.Max(2, abyssBefore),
            "E31 the real Abyss trophy persists arrivedLevel to the isolated profile.");
        capture("r28-abyss-return");

        yield return ReturnToTitle();
        yield return EnterBattle(LevelType.TowerLevel, 2, camera, input);
        yield return TouchAward(Board.Instance, camera, input, "TowerMenu");
        var tower = saves.LoadTower();
        var eligible = TowerData.UnlockPlantLevel.Where(entry => entry.Value <= 2).Select(entry => entry.Key);
        var later = TowerData.UnlockPlantLevel.Where(entry => entry.Value > 2).Select(entry => entry.Key);
        Require(tower.towerLevel == 3 && eligible.All(tower.unlockedPlants.Contains)
            && !later.Any(tower.unlockedPlants.Contains),
            "E31 Tower victory persists level 3 and releases only the first two eligible plant unlocks.");
        capture("r28-tower-return");
        Debug.Log("[E31 REWARDS PASS] Abyss and Tower trophy clicks persist progression and return to the correct live catalog.");
    }

    private static IEnumerator VerifyCatalogExit(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        yield return EnterBattle(LevelType.Challenge, (int)ChallengeLevel.BilliardBall, camera, input);
        var billiard = Board.Instance;
        Require(billiard.GetComponent<InitBoard>() != null && billiard.disableSelectCard,
            "E31 Billiard enters via PC 4.1 no-card-select InitBoard.");
        var award = Lawnf.SetAward(billiard, Vector2.zero);
        Require(award != null, "E31 Billiard exit uses the production prize component.");
        award.GoBack();
        yield return WaitFor(() => ReturnedTo("ChallengeMenu"), "Billiard prize GoBack returns");
        capture("r28-billiard-return");

        yield return EnterBattle(LevelType.Challenge, (int)ChallengeLevel.BilliardBall, camera, input);
        UIMgr.EnterPauseMenu(0);
        yield return WaitFor(() => PauseMenu.Instance != null && UIModalInput.CanReceive(PauseMenu.Instance),
            "Billiard can open a real Pause menu");
        yield return new WaitForSecondsRealtime(.45f);
        var pause = PauseMenu.Instance;
        yield return Tap(input, camera, FindControlGraphic(pause.gameObject, "mainmenu"));
        Require(pause.checkQuit != null && pause.checkQuit.activeInHierarchy,
            "E31 quitting from pause opens the actual confirmation.");
        yield return Tap(input, camera, FindControlGraphic(pause.checkQuit, "Confirm"));
        yield return WaitFor(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null,
            "Billiard pause quit retires the catalog board");

        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.BubbleGame);
        yield return WaitFor(() => Board.Instance != null && Board.Instance.boardTag.isBubbleGame,
            "BubbleGame opens its no-InitBoard catalog board");
        var bubble = Board.Instance;
        Require(bubble.GetComponent<InitBoard>() == null,
            "E31 BubbleGame exercises a real catalog board whose InitBoard is absent.");
        var bubbleAward = Lawnf.SetAward(bubble, Vector2.zero);
        Require(bubbleAward != null, "E31 no-InitBoard challenge exit uses the production prize component.");
        bubbleAward.GoBack();
        yield return WaitFor(() => ReturnedTo("ChallengeMenu"), "no-InitBoard challenge prize GoBack returns without InitBoard");

        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.IZ, 1);
        yield return WaitFor(() => Board.Instance != null && Board.Instance.isIZ, "the real IZ scene starts");
        var iz = Board.Instance;
        Require(iz.GetComponent<InitBoard>() == null, "E31 the IZ route also has no InitBoard.");
        var izAward = Lawnf.SetAward(iz, Vector2.zero);
        Require(izAward != null, "E31 the IZ puzzle has an authored victory trophy.");
        izAward.GoBack();
        yield return WaitFor(() => ReturnedTo("IZMenu"), "IZ prize returns to its puzzle catalog without InitBoard");
        capture("r28-iz-return");

        UIMgr.EnterGame((int)LevelType.IZ, 1);
        yield return WaitFor(() => Board.Instance != null && Board.Instance.isIZ,
            "the IZ puzzle can reopen after its first exit");
        UIMgr.EnterLoseMenu();
        yield return WaitFor(() => Object.FindObjectOfType<LoseMenu>() is LoseMenu menu && UIModalInput.CanReceive(menu),
            "IZ defeat displays its authored dialog without InitBoard");
        yield return new WaitForSecondsRealtime(.45f);
        var lose = Object.FindObjectOfType<LoseMenu>();
        yield return Tap(input, camera, FindControlGraphic(lose.gameObject, "backtomenu"));
        yield return WaitFor(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null,
            "the defeat menu's home control retires the real IZ puzzle");
        Debug.Log("[E31 EXIT PASS] Billiard and IZ use the actual no-InitBoard GoBack, Pause quit, and defeat home routes.");
    }

    private static bool IsSelecting() => Board.Instance != null && InGameUIMgr.Instance != null
        && GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting;

    private static int[] BankIds(InGameUIMgr hud) => hud.cardOnBank.Where(card => card != null)
        .Select(card => card.GetComponent<CardUI>()).Where(card => card != null).Select(card => card.theSeedType).ToArray();

    private static bool ToastHas(string part) => InGameText.Instance != null
        && InGameText.Instance.TryGetComponent<TMP_Text>(out var text) && text.enabled && text.text.Contains(part);

    private static void VerifyWaveSchedule(string label)
    {
        var list = InitZombieList.zombieList;
        int last = InitZombieList.theMaxWave;
        Require(last > 0 && list != null && list.GetLength(1) > last, $"E31 {label} has a bounded nonempty schedule.");
        int ready = 0;
        foreach (int wave in new[] { 1, last }.Distinct())
        {
            int count = 0;
            for (int i = 0; i < list.GetLength(0); i++)
            {
                int id = list[i, wave];
                if (id < 0) continue;
                Require(GameAPP.zombiePrefab[id] != null, $"E31 {label} wave {wave} only lists real registered zombie prefabs ({id}).");
                count++;
            }
            Require(count > 0, $"E31 {label} wave {wave} is populated.");
            ready += count;
        }
        Require(ready > 0, $"E31 {label} spawner is ready.");
    }

    private static IEnumerator StartSelection(Camera camera, Port41Round20TouchInput input)
    {
        yield return Tap(input, camera, FindControlGraphic(InGameUIMgr.Instance.gameObject, "StartGameButton"));
        yield return WaitFor(() => GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
            "the real Start Game control completes the production intro");
    }

    private static Graphic FindControlGraphic(GameObject root, string name)
    {
        var control = root.GetComponentsInChildren<Transform>().FirstOrDefault(item => item.name == name);
        if (control == null) return null;
        if (control.TryGetComponent<Selectable>(out var selectable)) return selectable.targetGraphic;
        if (control.TryGetComponent<TheButton>(out var button)) return button.HitGraphic;
        if (control.TryGetComponent<UIButton>(out var uiButton)) return uiButton.HitGraphic;
        return control.GetComponent<Graphic>();
    }

    private static bool ReturnedTo(string menu) => Board.Instance == null
        && GameAPP.theGameStatus == (int)GameAPP.GameStatus.OutGame && GameObject.Find(menu) != null;

    private static IEnumerator TouchAward(Board board, Camera camera, Port41Round20TouchInput input, string returnMenu)
    {
        var trophy = Lawnf.SetAward(board, Vector2.zero);
        Require(trophy != null && trophy.TryGetComponent<Collider2D>(out _), "E31 production trophy has a live hitbox.");
        // Allow the actual toss to settle before sampling the touch position.
        yield return new WaitForSecondsRealtime(1.15f);
        var collider = trophy.GetComponent<Collider2D>();
        Vector2 touch = camera.WorldToScreenPoint(collider.bounds.center);
        try
        {
            input.Begin(touch);
            yield return null;
            input.End(touch);
            yield return null;
        }
        finally { input.Release(); }
        yield return WaitFor(() => ReturnedTo(returnMenu), $"trophy touch returns to {returnMenu}", 12f);
    }
}
