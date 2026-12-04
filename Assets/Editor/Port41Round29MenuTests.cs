using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using GameLevel;
using PvZ_Fusion_Evolution.MaLiang;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Port41EngineeringTests;
using static Port41Round23FullParityTests;
using Object = UnityEngine.Object;

public static class Port41Round29MenuTests
{
    private const string Prefabs = "ui/prefabs/";
    private const string FrameRateKey = "Evolution.Display.FrameRate";
    private const string TitleIdle = "Base Layer.idle";

    public static void Run()
    {
        foreach (string name in new[] { "MainMenu", "MainMenu_travel" })
        {
            var prefab = Resources.Load<GameObject>(Prefabs + name);
            Require(prefab != null && prefab.TryGetComponent<MainMenu>(out _)
                && prefab.transform.localScale == Vector3.one * 1.8f
                && prefab.transform.Find("Background")?.localScale == Vector3.one * .59f
                && prefab.transform.Find("Leaves") != null
                && prefab.GetComponent<Animator>()?.runtimeAnimatorController?.animationClips
                    .Any(clip => clip.name == "Enter" && Mathf.Approximately(clip.length, 1.5f)) == true,
                $"E32 the original {name} prefab preserves its 1.8 scale, .59 background and Leaves group.");
        }
        var title = Resources.Load<GameObject>(Prefabs + "MainMenu");
        Require(title.transform.Find("Leaves/info2")?.GetComponent<TMP_Text>()?.text.Contains("蓝飘飘") == true
            && title.transform.Find("Leaves/info4")?.GetComponent<TMP_Text>()?.text.Contains("机鱼吐司") == true,
            "E32 credits for the original author and illustrator remain authored.");
        foreach (string file in Directory.EnumerateFiles(Path.Combine(Application.dataPath, "Resources/ui"), "*.prefab", SearchOption.AllDirectories))
            Require(!File.ReadAllText(file).Contains("演进入口"), $"E32 retired engineering menu entry is absent from {Path.GetFileName(file)}.");

        var notice = Resources.Load<GameObject>(Prefabs + "NoticePauseMenu");
        Require(notice != null && notice.GetComponent<BaseMenu>() != null
            && notice.transform.Find("Image")?.GetComponent<PauseMenu_Btn>()?.buttonNumber == 10,
            "E32 the authored Notice confirmation is routed through the menu-return button.");
        var option = Resources.Load<GameObject>(Prefabs + "OptionMenu");
        var confirm = Resources.Load<GameObject>(Prefabs + "ConfirmMenu");
        Require(option != null && option.GetComponent<OptionMenu>() != null
            && option.transform.Find("Buttons/Saves_1")?.GetComponent<OptionBtn>()?.optionType == 2
            && confirm != null && confirm.GetComponent<ConfirmMenu>() != null
            && confirm.transform.Find("Image2")?.GetComponent<UIButton>() != null,
            "E32 the complete-all option and cancelable Almanac confirmation use authored controls.");
        VerifyColdCoreMLWarmup();
        Debug.Log("[E32 MENU EDIT PASS] Authored menu assets, confirmation wiring and cold async CoreML initialization.");
    }

    private static void VerifyColdCoreMLWarmup()
    {
        MaLiangLocalRequest.ReleaseCoreML();
        Require(MaLiangCoreMLNative.IsLoaded() == 0, "E32 warmup starts with CoreML unloaded.");
        var errors = new System.Collections.Concurrent.ConcurrentQueue<string>();
        void Observe(string text, string _, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Enqueue(text);
        }

        var coreLock = typeof(MaLiangLocalRequest).GetField("coreMlLock", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
        Require(coreLock != null, "E32 the CoreML loader has a native-state lock.");
        using var held = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        int forcedRelease = 0;
        var owner = Task.Factory.StartNew(() =>
        {
            lock (coreLock)
            {
                held.Set();
                if (!release.Wait(TimeSpan.FromSeconds(5)))
                    Volatile.Write(ref forcedRelease, 1);
            }
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        Application.logMessageReceivedThreaded += Observe;
        try
        {
            Task warmup;
            try
            {
                Require(held.Wait(TimeSpan.FromSeconds(5)), "E32 a background thread controls the native-state lock.");
                warmup = MaLiangLocalRequest.WarmUpCoreMLAsync();
                var repeated = MaLiangLocalRequest.WarmUpCoreMLAsync();
                Require(Volatile.Read(ref forcedRelease) == 0 && !warmup.IsCompleted && ReferenceEquals(repeated, warmup),
                    "E32 repeated UI warmup returns the same pending task while a background thread owns the native-state lock.");
            }
            finally { release.Set(); }
            Require(owner.Wait(TimeSpan.FromSeconds(5)) && warmup != Task.CompletedTask
                && warmup.Wait(TimeSpan.FromSeconds(10))
                && MaLiangCoreMLNative.IsLoaded() != 0
                && errors.IsEmpty,
                "E32 cold warmup completes native loading on its scheduled task and reports no threaded Unity errors: "
                + string.Join(", ", errors));
        }
        finally
        {
            Application.logMessageReceivedThreaded -= Observe;
            MaLiangLocalRequest.ReleaseCoreML();
        }
    }

    public static IEnumerator RunLive(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return Port41Round4PlayRunner.RunSuites(29,
            ("Authored title, Notice and modal navigation", Port41Round22ModeTests.Flatten(VerifyMenus(camera, input, capture))),
            ("Option confirmation and 32500 toast", Port41Round22ModeTests.Flatten(VerifyOptions(camera, input, capture))),
            ("MaLiang intro and real brush touch feedback", Port41Round22ModeTests.Flatten(VerifyMaLiang(camera, input, capture))));
    }

    private static IEnumerator VerifyMenus(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        var main = Object.FindObjectOfType<MainMenu>();
        yield return WaitFor(() => TitleIsIdle(main), "E32 the classic title has advanced its authored animator to idle");
        VerifyTitle(main, "MainMenu");
        capture("r29-mainmenu");

        yield return Tap(input, camera, GraphicAt(main, "Grave/UpdateInfoButton"));
        var notice = ActiveMenu("NoticePauseMenu");
        Require(notice != null && UIModalInput.CanReceive(notice) && !UIModalInput.CanReceive(main),
            "E32 real 更新公告 tap opens a foreground modal and reserves its touch input.");
        capture("r29-notice-open");
        yield return Tap(input, camera, GraphicAt(notice, "Image"));
        Require(ActiveMenu("NoticePauseMenu") == null && main.isActiveAndEnabled && UIModalInput.CanReceive(main),
            "E32 real 确定 tap returns focus and visibility to the same title.");
        VerifyTitle(main, "MainMenu");
        capture("r29-notice-closed");

        yield return Tap(input, camera, GraphicAt(main, "Grave/UpdateInfoButton"));
        notice = ActiveMenu("NoticePauseMenu");
        Require(notice != null, "E32 notice can be reopened after confirming.");
        Object.Destroy(notice.gameObject);
        yield return WaitFor(() => main != null && main.isActiveAndEnabled && UIModalInput.CanReceive(main),
            "E32 an externally destroyed notice hands focus back to its live title");
        Require(TitleIsIdle(main), "E32 the destroy fallback restores the already-settled title pose.");

        yield return Tap(input, camera, GraphicAt(main, "Grave/LowerButtons/Almanac"));
        var almanac = Object.FindObjectOfType<Almanac>();
        Require(almanac != null && UIModalInput.CanReceive(almanac), "E32 the authored Almanac is touch-opened.");
        yield return Tap(input, camera, GraphicAt(almanac, "Goback"));
        Require(ActiveMenu("AlmanacMenu") == null && UIModalInput.CanReceive(main), "E32 Almanac dismisses by touch.");

        var prevAdvSnapshot = (bool[])GameAPP.advLevelCompleted.Clone();
        bool prevDeveloperMode = GameAPP.developerMode;
        try
        {
            Array.Clear(GameAPP.advLevelCompleted, 0, GameAPP.advLevelCompleted.Length);
            GameAPP.developerMode = false;
            main.OnBackEnter();
            Canvas.ForceUpdateCanvases();

            Require(new[] { main.hotLevelEnter, main.TravelEnter, main.MystriousEnter, main.RecipeEnter, main.GardenEnter }
                    .All(go => go != null && go.activeInHierarchy)
                && main.challengeLevel != null && main.challengeLevel.Interactable
                && main.izLevel != null && main.izLevel.Interactable
                && main.survivalLevel != null && main.survivalLevel.Interactable,
                "E32 fresh save keeps all extra title entries and Challenge/IZ/Survival tombstones unlocked without Adventure progress.");

            yield return Tap(input, camera, GraphicAt(main, "Grave/GraveButtons/AdvantureLevels"));
            var classic = ActiveMenu("ClassicAdvantureMenu");
            var advPage = classic != null ? classic.transform.Find("Levels/PageAdvantureLevel") : null;
            Require(classic != null && UIModalInput.CanReceive(classic)
                && advPage != null && advPage.gameObject.activeInHierarchy
                && advPage.Find("BackToIndex")?.gameObject.activeSelf == false
                && classic.transform.Find("Background/Name")?.GetComponent<TMP_Text>()?.text == "冒险模式",
                "E32 tapping AdvantureLevels opens ClassicAdvantureMenu directly on PageAdvantureLevel without BackToIndex.");
            var allAdvBtns = classic.GetComponentsInChildren<Advanture_Btn>(true)
                .Where(btn => btn.levelType == (int)LevelType.Advanture && btn.buttonNumber >= 1 && btn.buttonNumber <= 45)
                .OrderBy(btn => btn.buttonNumber).ToArray();
            Require(allAdvBtns.Select(btn => btn.buttonNumber).SequenceEqual(Enumerable.Range(1, 45))
                && allAdvBtns.All(btn => btn.transform.parent.TryGetComponent<CheckAdv>(out _)),
                "E32 ClassicAdvantureMenu retains all 45 authored Adventure controls and their progression gates.");
            yield return null;
            Require(allAdvBtns.Where(btn => btn.gameObject.activeInHierarchy).Select(btn => btn.buttonNumber)
                    .SequenceEqual(new[] { 1 }), "E32 a fresh Classic Adventure save offers only stage 1.");
            capture("r29-classic-adventure-page1");

            // Seed the preceding stages before the gates on pages 2 and 3 initialize.
            GameAPP.advLevelCompleted[18] = GameAPP.advLevelCompleted[44] = true;
            yield return Tap(input, camera, GraphicAt(advPage, "Nextpage"));
            yield return null;
            Require(allAdvBtns.Where(btn => btn.gameObject.activeInHierarchy).Select(btn => btn.buttonNumber)
                    .SequenceEqual(new[] { 19 }), "E32 Nextpage reaches Page 2 and clearing stage 18 makes stage 19 accessible.");
            yield return Tap(input, camera, GraphicAt(advPage, "Nextpage"));
            yield return null;
            Require(allAdvBtns.Where(btn => btn.gameObject.activeInHierarchy).Select(btn => btn.buttonNumber)
                    .SequenceEqual(new[] { 45 }), "E32 Nextpage reaches Page 3 and clearing stage 44 makes stage 45 accessible.");
            capture("r29-classic-adventure-page3");
            yield return Tap(input, camera, GraphicAt(classic, "Goback"));
            Require(ActiveMenu("ClassicAdvantureMenu") == null && UIModalInput.CanReceive(main),
                "E32 ClassicAdvantureMenu dismisses back to MainMenu by touch.");
        }
        finally
        {
            Array.Copy(prevAdvSnapshot, GameAPP.advLevelCompleted, Mathf.Min(prevAdvSnapshot.Length, GameAPP.advLevelCompleted.Length));
            GameAPP.developerMode = prevDeveloperMode;
            if (main != null) main.OnBackEnter();
        }

        bool prevAdv9 = GameAPP.advLevelCompleted[9], prevAdv45 = GameAPP.advLevelCompleted[45];
        try
        {
            GameAPP.advLevelCompleted[9] = true;
            GameAPP.advLevelCompleted[45] = true;
            main.OnBackEnter();
            Canvas.ForceUpdateCanvases();

            yield return Tap(input, camera, GraphicAt(main, "Grave/RecipeLevel/Enter"));
            var explore = Object.FindObjectOfType<ExploreMenu>();
            Require(explore != null && UIModalInput.CanReceive(explore), "E32 the authored Explore menu is touch-opened.");
            yield return Tap(input, camera, GraphicAt(explore, "Goback"));
            Require(ActiveMenu("ExploreMenu") == null && UIModalInput.CanReceive(main), "E32 Explore dismisses by touch.");

            yield return Tap(input, camera, GraphicAt(main, "Grave/LowerButtons/Travel"));
            var travel = ActiveMenu("MainMenu_travel") as MainMenu;
            yield return WaitFor(() => TitleIsIdle(travel), "E32 the travel title performs its authored entrance and reaches idle");
            VerifyTitle(travel, "MainMenu_travel");
            capture("r29-mainmenu-travel");
            yield return Tap(input, camera, GraphicAt(travel, "Grave/GraveButtons/TravelAdvanture"));
            var travelAdventure = Object.FindObjectOfType<TravelAdvantureMenu>();
            Require(travelAdventure != null && UIModalInput.CanReceive(travelAdventure), "E32 travel Adventure touch-opens.");
            yield return Tap(input, camera, GraphicAt(travelAdventure, "Goback"));
            Require(ActiveMenu("TravelAdvantureMenu") == null && UIModalInput.CanReceive(travel), "E32 travel Adventure dismisses by touch.");
            yield return Tap(input, camera, GraphicAt(travel, "Grave/LowerButtons/Shop"));
            Require(ActiveMenu("MainMenu_travel") == null && UIModalInput.CanReceive(main), "E32 travel title returns to the original title by touch.");

            yield return Tap(input, camera, GraphicAt(main, "Grave/GraveButtons/ChallengeLevels"));
            var challenge = ActiveMenu("ChallengeMenu");
            Require(challenge != null && UIModalInput.CanReceive(challenge), "E32 Challenge opens after repeated modal dismissal.");
            var miniGames = GraphicAt(challenge, "MiniGames");
            Require(miniGames != null, "E32 Challenge exposes native MiniGames entry.");
            yield return Tap(input, camera, miniGames);
            var pageMini = challenge.transform.Find("Levels/PageMiniGames") ?? challenge.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "PageMiniGames");
            Require(pageMini != null && pageMini.gameObject.activeInHierarchy
                && challenge.transform.Find("ModeHubGrid") == null,
                "E32 MiniGames opens its native PageMiniGames without any ModeHubGrid overlay.");
            capture("r29-challenge-minigames");
            UIMgr.EnterOtherMenu();
            yield return null;
            var other = Object.FindObjectOfType<OtherMenu>();
            Require(other != null && UIModalInput.CanReceive(other)
                && !other.GetComponentsInChildren<TMP_Text>().Any(label => label.text.Contains("演进入口"))
                && !other.GetComponentsInChildren<Transform>(true).Any(t => t.name == "ModeHubGrid"),
                "E32 OtherMenu opens its authentic placeholder notice without ModeHubGrid.");
            var closeOther = GraphicAt(other, "Image");
            capture("r29-othermenu");
            yield return Tap(input, camera, closeOther);
            Require(ActiveMenu("OtherMenu") == null, "E32 OtherMenu dismisses cleanly.");
            yield return Tap(input, camera, GraphicAt(challenge, "Goback"));
            Require(ActiveMenu("ChallengeMenu") == null && UIModalInput.CanReceive(main), "E32 Challenge dismisses to the responsive title.");
        }
        finally
        {
            GameAPP.advLevelCompleted[9] = prevAdv9;
            GameAPP.advLevelCompleted[45] = prevAdv45;
            if (main != null) main.OnBackEnter();
        }
        Debug.Log("[E32 TITLE NOTICE LIVE PASS] Original title variants, Notice confirm and destroy fallback, plus five touch-driven menu transitions.");
    }

    private static IEnumerator VerifyOptions(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        var main = Object.FindObjectOfType<MainMenu>();
        yield return WaitFor(() => TitleIsIdle(main), "E32 the fresh classic title settles before touching Options");
        bool hadPreference = PlayerPrefs.HasKey(FrameRateKey);
        int previousPreference = PlayerPrefs.GetInt(FrameRateKey, MobileFrameRate.Default);
        int previousTarget = Application.targetFrameRate;
        int previousVSync = QualitySettings.vSyncCount;
        MobileFrameRate.SetPreference(120);
        try
        {
            yield return Tap(input, camera, GraphicAt(main, "Grave/OptionButton"));
            var option = Object.FindObjectOfType<OptionMenu>();
            var cameraSizeGraphic = GraphicAt(option, "Buttons/CameraSize") as Image;
            var almanacGraphic = GraphicAt(option, "Buttons/Almanac");
            var gobackGraphic = GraphicAt(option, "Goback");
            Canvas.ForceUpdateCanvases();
            Require(option != null && UIModalInput.CanReceive(option)
                && Application.targetFrameRate == 120 && QualitySettings.vSyncCount == 0
                && option.GetComponentsInChildren<Transform>(true).All(node => node.name != "帧率")
                && cameraSizeGraphic != null && almanacGraphic != null && gobackGraphic != null
                && !ScreenBounds(camera, cameraSizeGraphic.rectTransform).Overlaps(ScreenBounds(camera, almanacGraphic.rectTransform))
                && !ScreenBounds(camera, almanacGraphic.rectTransform).Overlaps(ScreenBounds(camera, gobackGraphic.rectTransform)),
                "E32 authentic 4.1 OptionMenu omits surrogate frame-rate button while keeping 120 Hz active and native buttons separated.");
            capture("r29-option");
            var complete = GraphicAt(option, "Buttons/Saves_1");
            var beforeAdventure = (bool[])GameAPP.advLevelCompleted.Clone();
            var beforeChallenge = (bool[])GameAPP.clgLevelCompleted.Clone();
            var beforeTravel = GameAPP.config.travelLevelCompleted_runTime.ToArray();
            Require(beforeAdventure.Skip(1).Take(45).Any(done => !done) && beforeChallenge.Any(done => !done),
                "E32 the test starts with an isolated profile that has locked levels.");
            float first = Time.realtimeSinceStartup;
            yield return Tap(input, camera, complete);
            Require(complete.GetComponentsInChildren<TMP_Text>().Any(text => text.isActiveAndEnabled && text.text == "再按一次确定")
                && GameAPP.advLevelCompleted.SequenceEqual(beforeAdventure)
                && GameAPP.clgLevelCompleted.SequenceEqual(beforeChallenge)
                && GameAPP.config.travelLevelCompleted_runTime.SetEquals(beforeTravel),
                "E32 the first complete-all tap displays the actual prompt without altering any observed progress.");
            yield return Tap(input, camera, complete);
            Require(Time.realtimeSinceStartup - first < 2f
                && GameAPP.advLevelCompleted.Skip(1).Take(45).All(done => done)
                && GameAPP.clgLevelCompleted.All(done => done)
                && GameAPP.config.travelLevelCompleted_runTime.Contains((TravelAdvanture)45),
                "E32 a second tap within two seconds unlocks Adventure, Challenge and Travel progress.");
            var saved = EvolutionSaveProfiles.Current.LegacySaves().Load<LevelCompleted>("playerData.json");
            Require(saved.advLevelCompleted?.Skip(1).Take(45).All(done => done) == true
                && saved.clgLevelCompleted?.All(done => done) == true,
                "E32 the actual option action persists the unlocks to the isolated profile.");
            capture("r29-option-unlock-toast");
            RequireToast("已解锁全部关卡与图鉴", option);

            yield return Tap(input, camera, GraphicAt(option, "Buttons/Almanac"));
            var confirm = Object.FindObjectOfType<ConfirmMenu>();
            Require(confirm != null && confirm.transform.parent == GameAPP.canvas.transform
                && UIModalInput.CanReceive(confirm) && !UIModalInput.CanReceive(option)
                && confirm.GetComponentsInChildren<TMP_Text>().Any(text => text.text.Contains("全部解锁")),
                "E32 the Almanac confirmation opens above Options on the real scene Canvas.");
            capture("r29-option-confirm");
            yield return Tap(input, camera, GraphicAt(confirm, "Image2"));
            Require(ActiveMenu("ConfirmMenu") == null && UIModalInput.CanReceive(option),
                "E32 cancel returns input to the still-visible OptionMenu.");
            yield return Tap(input, camera, GraphicAt(option, "Goback"));
            Require(ActiveMenu("OptionMenu") == null && UIModalInput.CanReceive(main), "E32 Options returns to the original title.");
            RequireAdventureStageText(main, "1", "1",
                "E32 returning directly to MainMenu via OnBackEnter refreshes LEVEL 1-1 immediately after unlocking every stage.");

            yield return ReturnToTitle();
            var completedTitle = Object.FindObjectOfType<MainMenu>();
            RequireAdventureStageText(completedTitle, "1", "1",
                "E32 the authentic gravestone displays LEVEL 1-1 for the second run when every Adventure level is complete.");
            Debug.Log("[E32 OPTIONS LIVE PASS] Two-tap confirmation, isolated unlock persistence, Modal + 32500 toast, 120 Hz and second-run LEVEL 1-1.");
        }
        finally
        {
            if (hadPreference) PlayerPrefs.SetInt(FrameRateKey, previousPreference);
            else PlayerPrefs.DeleteKey(FrameRateKey);
            PlayerPrefs.Save();
            Application.targetFrameRate = previousTarget;
            QualitySettings.vSyncCount = previousVSync;
        }
    }

    private static IEnumerator VerifyMaLiang(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        bool prevAdv45 = GameAPP.advLevelCompleted[45];
        GameAPP.advLevelCompleted[45] = true;
        try
        {
            yield return ReturnToTitle();
            var main = Object.FindObjectOfType<MainMenu>();
            yield return WaitFor(() => TitleIsIdle(main), "E32 the fresh classic title settles before touching HotLevel");
            yield return Tap(input, camera, GraphicAt(main, "HotLevel"));
            var hot = ActiveMenu("HotLevelMenu");
            Require(hot != null, "E32 HotLevel opens HotLevelMenu.");
            var maLiangBtn = hot.GetComponentsInChildren<Advanture_Btn>(true)
                .Single(btn => btn.levelType == (int)LevelType.Challenge && btn.buttonNumber == 197);
            var challengeEntry = maLiangBtn.GetComponent<UIButton>()?.HitGraphic ?? maLiangBtn.GetComponent<Graphic>();
            yield return Tap(input, camera, challengeEntry);
        float start = Time.realtimeSinceStartup;
        yield return WaitFor(() => Object.FindObjectOfType<MultipleChoiceMenu>() is MultipleChoiceMenu menu && menu.OptionCount == 3,
            "E32 MaLiang displays its three choices after fast-track initialization", 1.2f);
        float intro = Time.realtimeSinceStartup - start;
        var board = Board.Instance;
        var choices = Object.FindObjectOfType<MultipleChoiceMenu>();
        Require(intro < 1.2f && board != null && GameAPP.theBoardLevel == 197 && board.theSun == 500,
            $"E32 Challenge 197 reaches its selector with 500 sun without camera-pan delay (observed {intro:F3}s, sun {board?.theSun}).");
        yield return WaitFor(() => Port41Round23StickTouchTests.OptionsSettled(choices),
            "E32 MaLiang choice card enter animation settles");
        var standard = choices.windowOptionPairs.Single(pair => pair.Value.title == "标准模式").Key;
        yield return Tap(input, camera, standard.HitGraphic);
        if (choices != null && choices.confirmMode)
            yield return Tap(input, camera, choices.confirmButton.HitGraphic);
        var brushes = InGameUIMgr.Instance.cardOnBank.Where(slot => slot != null)
            .Select(slot => slot.GetComponent<SpecialCard>()).Where(card => card != null).ToArray();
        var wood = brushes.Single(card => card.name == "木头神笔" && card.theSeedCost == 100);
        var gold = brushes.Single(card => card.name == "黄金神笔" && card.theSeedCost == 1000);
        Require(brushes.Length == 4 && board.theSun == 500 && Mathf.Approximately(wood.CD, wood.fullCD)
            && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
            "E32 choosing Standard grants four ready brushes without debiting sun.");
        yield return Tap(input, camera, wood.GetComponent<Graphic>());
        var drawing = Object.FindObjectOfType<MaLiangMenu>();
        Require(drawing != null && UIModalInput.CanReceive(drawing) && board.theSun == 500
            && GameAPP.theGameStatus == (int)GameAPP.GameStatus.Pause,
            "E32 the wood brush responds to a physical tap and displays the modal drawing screen.");
        yield return Tap(input, camera, GraphicAt(drawing, "关闭"));
        Require(Object.FindObjectOfType<MaLiangMenu>() == null && board.theSun == 500
            && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame
            && Mathf.Approximately(wood.CD, wood.fullCD),
            "E32 wood brush cancellation restores the live board without consuming sun or cooldown.");

        // A recently used brush is the prerequisite, the rejection itself comes through the real touch handler.
        wood.CD = 0f;
        yield return VerifyBrushRejection(camera, input, wood, "冷却中", 500);
        capture("r29-maliang-cooldown");
        yield return WaitFor(() => GameAPP.sound.All(sound => sound == null || sound.theSoundID != 26 || sound.existTime >= .1f),
            "E32 the authored buzzer's repeat limit clears");
        board.theSun = 50;
        yield return VerifyBrushRejection(camera, input, gold, "阳光不足", 50);
        capture("r29-maliang-feedback");
        Debug.Log($"[E32 MALIANG LIVE PASS] Intro measured {intro:F3}s, 500 starting sun, live brush open/cancel and both sound 26 topmost feedback paths.");
        yield return ReturnToTitle();
        }
        finally
        {
            GameAPP.advLevelCompleted[45] = prevAdv45;
        }
    }

    private static IEnumerator VerifyBrushRejection(Camera camera, Port41Round20TouchInput input, SpecialCard brush,
        string expected, int sun)
    {
        var before = new HashSet<SoundCtrl>(GameAPP.sound.Where(sound => sound != null && sound.theSoundID == 26));
        yield return Tap(input, camera, brush.GetComponent<Graphic>());
        Require(Board.Instance.theSun == sun && Object.FindObjectOfType<MaLiangMenu>() == null
            && GameAPP.sound.Any(sound => sound != null && sound.theSoundID == 26 && !before.Contains(sound)),
            $"E32 {expected} leaves gameplay unchanged and plays the real rejection sound 26.");
        RequireToast(expected, null);
    }

    private static void VerifyTitle(MainMenu menu, string name)
    {
        Require(menu != null && menu.name == name && menu.isActiveAndEnabled && UIModalInput.CanReceive(menu) && TitleIsIdle(menu),
            $"E32 {name} is the live title, in its finished pose and ready for touch.");
        var graphic = menu.transform.Find("Background")?.GetComponent<Image>();
        Require(graphic != null && graphic.isActiveAndEnabled && graphic.sprite != null
            && graphic.transform.localScale == Vector3.one * .59f
            && Mathf.Approximately(menu.transform.localScale.x, menu.transform.localScale.y)
            && menu.transform.Find("Leaves")?.gameObject.activeInHierarchy == true
            && !menu.GetComponentsInChildren<TMP_Text>().Any(text => text.text.Contains("演进入口")),
            $"E32 {name} renders authentic background proportions and credits without the engineering entry.");
        if (name == "MainMenu")
        {
            var progress = GameAPP.advLevelCompleted;
            int next = progress != null && progress.Length > 1 ? Array.FindIndex(progress, 1, done => !done) : 1;
            int stage = next >= 1 && next <= 45 ? next : 1;
            RequireAdventureStageText(menu, ((stage - 1) / 9 + 1).ToString(), ((stage - 1) % 9 + 1).ToString(),
                $"E32 {name} gravestone displays world-stage numbers without a blank LEVEL -X gap.");
        }
    }

    private static void RequireAdventureStageText(MainMenu menu, string expectedWorld, string expectedStage, string message)
    {
        var labels = menu.GetComponentsInChildren<AdvantureLevelText>(true);
        var world = labels.SingleOrDefault(label => label.big)?.GetComponent<TMP_Text>();
        var stage = labels.SingleOrDefault(label => !label.big)?.GetComponent<TMP_Text>();
        Require(world != null && stage != null && world.text == expectedWorld && stage.text == expectedStage,
            $"{message} (actual={world?.text}-{stage?.text}, expected={expectedWorld}-{expectedStage})");
    }

    internal static bool TitleIsIdle(MainMenu menu)
    {
        var animator = menu != null ? menu.GetComponent<Animator>() : null;
        return animator != null && animator.isActiveAndEnabled && animator.isInitialized
            && !animator.IsInTransition(0) && animator.GetCurrentAnimatorStateInfo(0).IsName(TitleIdle);
    }

    private static void RequireToast(string message, BaseMenu below)
    {
        var host = InGameText.Instance;
        var text = host != null ? host.GetComponent<TMP_Text>() : null;
        var overlay = host != null ? host.GetComponent<Canvas>() : null;
        var lower = below != null ? below.GetComponentInParent<Canvas>()?.rootCanvas : null;
        Require(text != null && text.isActiveAndEnabled && text.text == message && !text.raycastTarget
            && overlay != null && overlay.isActiveAndEnabled && overlay.overrideSorting
            && overlay.sortingLayerName == "UI" && overlay.sortingOrder == 32500
            && (lower == null || overlay.sortingOrder > lower.sortingOrder),
            $"E32 the real toast '{message}' renders on the non-blocking 32500 layer above the modal.");
        if (below != null)
        {
            var background = host.transform.GetChild(0).GetComponent<Graphic>();
            var backdrop = background != null ? background.GetComponent<Canvas>() : null;
            Require(background != null && background.isActiveAndEnabled && !background.raycastTarget && background.color.a >= .9f
                && background.rectTransform.rect.width < 1100f
                && text.color.r > .9f && text.color.g > .9f && text.color.b > .9f && text.color.a > .9f
                && backdrop != null && backdrop.isActiveAndEnabled && backdrop.overrideSorting
                && backdrop.sortingLayerID == overlay.sortingLayerID
                && backdrop.sortingOrder == overlay.sortingOrder - 1,
                "E32 the compact modal toast backdrop keeps underlying settings labels from obscuring its message. "
                + $"graphic={background?.name}, enabled={background?.isActiveAndEnabled}, hit={background?.raycastTarget}, "
                + $"background={background?.color}, width={background?.rectTransform.rect.width}, text={text.color}, "
                + $"canvas={backdrop?.isActiveAndEnabled}/{backdrop?.overrideSorting}, layers={backdrop?.sortingLayerID}/{overlay.sortingLayerID}, "
                + $"orders={backdrop?.sortingOrder}/{overlay.sortingOrder}.");
        }
    }

    private static Rect ScreenBounds(Camera camera, RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector2 low = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
        Vector2 high = low;
        foreach (var corner in corners)
        {
            Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corner);
            low = Vector2.Min(low, point);
            high = Vector2.Max(high, point);
        }
        return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
    }

    private static BaseMenu ActiveMenu(string name) =>
        Object.FindObjectsOfType<BaseMenu>().SingleOrDefault(menu => menu.name == name && menu.isActiveAndEnabled);

    private static Graphic GraphicAt(Component parent, string path)
    {
        Require(parent != null, $"E32 visible menu owns the real '{path}' touch target.");
        var control = parent.transform.Find(path) ?? parent.GetComponentsInChildren<Transform>()
            .FirstOrDefault(child => child.name == path);
        Require(control != null, $"E32 {parent.name} provides authored control '{path}'.");
        return control.GetComponent<Selectable>()?.targetGraphic ?? control.GetComponent<UIButton>()?.HitGraphic
            ?? control.GetComponent<TheButton>()?.HitGraphic ?? control.GetComponent<Graphic>();
    }
}

