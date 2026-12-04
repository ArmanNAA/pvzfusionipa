using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AutoChess;
using GameLevel;
using RhythmGame;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Mode = M16ModeMenuEntry.Mode;
using Object = UnityEngine.Object;
using SceneCatalog = GameLevel.Scene.SceneManager;

public static class Port41Round22ArcadeTests
{
    public static IEnumerator RunLive(Camera camera, Action<string> capture)
    {
        var input = (EventSystem.current.currentInputModule as StandaloneInputModule)?.input
            as Port41Round20TouchInput;
        Require(input != null, "E25 arcade uses the real scene's StandaloneInputModule with touch samples.");
        Require(camera == Camera.main && Mathf.Abs(camera.rect.height - .75f) < .01f,
            "E25 arcade uses the active letterboxed scene camera.");
        var directory = Port41VerificationPaths.Scratch($"e25-chess-{Guid.NewGuid():N}");
        using var saveScope = AutoChessSaveSystem.UseTestSaveDirectory(directory);
        try
        {
            yield return Port41Round4PlayRunner.RunSuites(22,
                Live("AutoChess", VerifyMode(Mode.AutoChess, VerifyAutoChess, camera, input, capture), input),
                Live("Fruit Ninja", VerifyMode(Mode.Fruit, (view, touch) => VerifyFruit(view, touch, capture), camera, input, capture), input),
                Live("Zuma", VerifyMode(Mode.Zuma, VerifyZuma, camera, input, capture), input),
                Live("Jigsaw", VerifyMode(Mode.Jigsaw, VerifyJigsaw, camera, input, capture), input),
                Live("Minesweeper", VerifyMode(Mode.Minesweeper, VerifyMinesweeper, camera, input, capture), input),
                Live("Bejeweled", VerifyMode(Mode.Bejeweled, VerifyBejeweled, camera, input, capture), input),
                Live("2048", VerifyMode(Mode.Game2048, Verify2048, camera, input, capture), input),
                Live("Snake", VerifyMode(Mode.Snake, VerifySnake, camera, input, capture), input),
                Live("ScratchOff", VerifyMode(Mode.Scratch, VerifyScratch, camera, input, capture), input),
                Live("Billiards", VerifyBilliard(camera, input, capture), input),
                Live("Rhythm Game", VerifyRhythm(input, capture), input),
                Live("PVP Scary Pot", VerifyPot(camera, input, capture), input),
                Live("Gameplay effects", VerifyGameplayHooks(camera, input), input));
            Debug.Log("[E25 ARCADE PASS] AutoChess, eleven playable mini-games, and status/gameplay hooks exercised in the letterboxed level0 scene.");
        }
        finally
        {
            input.Release();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    internal static IEnumerator VerifyTrimmedLawnFrames(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        void CheckAndCapture(string name)
        {
            float bottom = camera.ViewportToWorldPoint(Vector3.zero).y;
            Require(Mathf.Abs(bottom + 5f) < .01f && Mathf.Abs(camera.orthographicSize - 5f) < .01f,
                $"E28 {name} uses the full native lawn frame (bottom {bottom}, size {camera.orthographicSize}).");
            capture("r25-" + name);
        }

        yield return ReturnToTitle();
        yield return VerifyBilliard(camera, input, CheckAndCapture);
        yield return VerifyMode(Mode.Jigsaw, VerifyJigsaw, camera, input, CheckAndCapture);
    }

    private static (string, IEnumerator) Live(string name, IEnumerator steps, Port41Round20TouchInput input) =>
        ($"E25 {name}", RunIsolated(steps, input));

    private static IEnumerator RunIsolated(IEnumerator steps, Port41Round20TouchInput input)
    {
        var chain = new Stack<IEnumerator>();
        chain.Push(steps);
        bool completed = false;
        try
        {
            yield return null;
            yield return null;
            while (chain.Count > 0)
            {
                var current = chain.Peek();
                if (!current.MoveNext()) (chain.Pop() as IDisposable)?.Dispose();
                else if (current.Current is IEnumerator nested) chain.Push(nested);
                else yield return current.Current;
            }
            completed = true;
        }
        finally
        {
            while (chain.Count > 0) (chain.Pop() as IDisposable)?.Dispose();
            if (!completed)
            {
                input.Release();
                UIMgr.EnterMainMenu();
            }
        }
    }

    private static IEnumerator VerifyMode(Mode mode, Func<Camera, Port41Round20TouchInput, IEnumerator> verify,
        Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        var title = Object.FindObjectOfType<MainMenu>();
        Require(title != null && UIModalInput.CanReceive(title), $"E25 actual title is ready for {mode}.");
        Require(M16ModeMenuEntry.TryLaunch(title, mode, out var close, out var error),
            $"E25 native title entry for {mode}: {error}");
        try
        {
            yield return null;
            yield return null;
            yield return verify(camera, input);
            if (mode == Mode.Scratch) capture("arcade-scratchoff.png");
            else if (mode != Mode.Fruit) capture($"arcade-{mode.ToString().ToLowerInvariant()}.png");
        }
        finally
        {
            input.Release();
            close();
        }
        yield return null;
        if (mode == Mode.Scratch) Require(ScratchCell.ActiveMaskCount == 0, "E25 ScratchOff releases its render mask on exit.");
        Require(title.isActiveAndEnabled && UIModalInput.CanReceive(title) && Board.Instance == null,
            $"E25 {mode} returns to the actual title without leaving a board or modal.");
    }

    private static IEnumerator VerifyAutoChess(Camera camera, Port41Round20TouchInput input)
    {
        var board = Board.Instance;
        Require(board != null && board.SceneLayout.Type == SceneType.Day, "E25 AutoChess starts on Day terrain.");
        var economy = board.GetComponent<EconomyManager>();
        var shop = board.GetComponent<ShopManager>();
        var ui = board.GetComponent<AutoChessUI>();
        var round = board.GetComponent<RoundManager>();
        var synergy = board.GetComponent<AutoChess.SynergyManager>();
        Require(economy != null && shop != null && ui != null && round != null && synergy != null,
            "E25 the active board owns the shop, economy, battle round and synergies.");
        economy.EarnGold(20);
        var reroll = ui.GetComponentsInChildren<Button>().Single(button => button.name == "刷新商店");
        yield return Tap(input, HitControl(reroll));
        Require(shop.RerollCountThisRound == 1, "E25 a real touch rerolls the shop.");
        int slot = Enumerable.Range(0, shop.CurrentShopPlants.Count).First(i =>
            shop.CurrentShopPlants[i] != null && shop.CurrentShopPlants[i].Cost <= economy.CurrentGold);
        var offer = ui.GetComponentsInChildren<Button>().Single(button => button.name == $"Shop offer {slot}");
        int cost = shop.CurrentShopPlants[slot].Cost;
        int balance = economy.CurrentGold;
        yield return Tap(input, HitControl(offer));
        Require(shop.CurrentShopPlants[slot] == null && economy.CurrentGold == balance - cost,
            "E25 shop touch produces an actual purchase and updates currency.");
        Require(synergy.CurrentSynergies != null && ui.synergyPanel != null
            && ui.synergyPanel.gameObject.activeInHierarchy, "E25 the live shop has a synergy view backed by the staged manager.");
        round.ChangeStatus(RoundPhase.Battle);
        var timer = typeof(RoundManager).GetField("phaseTimer", BindingFlags.Instance | BindingFlags.NonPublic);
        float before = (float)timer.GetValue(round);
        yield return null;
        yield return null;
        Require(round.currentPhase == RoundPhase.Battle && (float)timer.GetValue(round) < before,
            "E25 battle phase advances on the live board.");
    }

    private static IEnumerator VerifyFruit(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        var session = M16ArcadeGestureSession.Current;
        var blade = session?.Fruit;
        var manager = FruitNinjaManager.Instance;
        Require(blade != null && manager != null, "E25 title opens the authored Fruit Ninja playfield and blade.");
        var start = ViewportPoint(camera, .32f, .42f);
        var middle = ViewportPoint(camera, .51f, .48f);
        var end = ViewportPoint(camera, .65f, .52f);
        float depth = Mathf.Abs(camera.transform.position.z);
        Vector2 target = camera.ScreenToWorldPoint(new Vector3(end.x, end.y, depth));
        var melon = manager.SpawnFruit(FruitType.Melon, target, Vector2.zero);
        Require(melon != null && melon.rb != null && melon.GetComponentInChildren<SpriteRenderer>()?.sprite != null,
            "E25 the production spawner mounts the authored melon and its rigidbody.");
        melon.rb.gravityScale = 0;
        float score = session.Lawn.thePoints;
        yield return Tap(input, new Vector2(camera.pixelRect.center.x, camera.pixelRect.yMin - 20f));
        Require(blade.ActiveStrokeCount == 0, "E25 black bar cannot start a blade stroke.");
        input.Begin(start);
        int id = input.GetTouch(0).fingerId;
        yield return null;
        Require(blade.ActiveStrokeCount == 1, "E25 actual touch starts Fruit Ninja tracking.");
        input.Move(middle);
        yield return null;
        Require(blade.TryGetStroke(id, out var bladePosition, out bool slicing) && slicing
            && Vector2.Distance(start, camera.WorldToScreenPoint(bladePosition)) > 100f,
            "E25 the blade follows a fast swipe and enables slicing.");
        capture("arcade-fruit.png");
        double limit = Time.realtimeSinceStartupAsDouble + 1;
        int sample = 0;
        while (melon != null && melon.gameObject.activeInHierarchy && Time.realtimeSinceStartupAsDouble < limit)
        {
            input.Move(end + Vector2.right * (++sample % 2 == 0 ? 14f : -14f));
            yield return null;
        }
        Require((melon == null || !melon.gameObject.activeInHierarchy) && session.Lawn.thePoints > score,
            "E25 blade movement through the real melon triggers the cut and score.");
        input.End(end);
        yield return null;
        input.Release();
        Require(blade.ActiveStrokeCount == 0, "E25 finger release clears the blade trail.");
    }

    private static IEnumerator VerifyZuma(Camera camera, Port41Round20TouchInput input)
    {
        var shooter = M16ArcadeGestureSession.Current?.Shooter;
        Require(shooter != null && shooter.cannonPos != null, "E25 title opens the authored Zuma shooter.");
        var start = ViewportPoint(camera, .35f, .53f);
        var end = ViewportPoint(camera, .60f, .68f);
        input.Begin(start);
        yield return null;
        Require(shooter.AimPointer.HasValue && shooter.AimVisible, "E25 Zuma touch starts aiming.");
        var initial = shooter.AimDirection;
        input.Move(end);
        yield return null;
        Require(Vector2.Distance(initial, shooter.AimDirection) > .025f, "E25 drag rotates the Zuma aim line.");
        int shots = shooter.shootBallList.Count;
        input.End(end);
        yield return null;
        input.Release();
        Require(!shooter.AimPointer.HasValue && shooter.shootBallList.Count > shots,
            "E25 release fires a real Zuma ball and clears the aim owner.");
        var pause = Object.FindObjectsOfType<ZumaBtn>().Single(control => control.btnType == 0).GetComponent<Button>();
        yield return Tap(input, HitControl(pause));
        var quit = Object.FindObjectsOfType<ZumaBtn>().SingleOrDefault(control => control.btnType == 1)?.GetComponent<Button>();
        Require(GameAPP.theGameStatus == (int)GameAPP.GameStatus.Pause && quit != null,
            "E25 touching pause exposes the authored exit control.");
        Require(Vector2.Distance(HitControl(pause), HitControl(quit)) > 64f,
            "E25 Zuma resume and exit are separately reachable.");
        yield return Tap(input, HitControl(pause));
        Require(GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame && !quit.gameObject.activeInHierarchy,
            "E25 touching resume restores the playfield and hides the exit control.");
    }

    private static IEnumerator VerifyJigsaw(Camera camera, Port41Round20TouchInput input)
    {
        var session = M16ArcadeGestureSession.Current;
        var manager = session?.Jigsaw;
        Require(manager != null && manager.jigsawClips.Count > 0, "E25 title enters the authored Jigsaw tray.");
        var piece = manager.jigsawClips.First(clip => clip != null && clip.r != null);
        var touchWorld = piece.r.bounds.center;
        var center = session.Lawn.SceneLayout.CellToWorld(2, 2);
        Vector2 end = camera.WorldToScreenPoint((Vector3)center + touchWorld - piece.transform.position);
        input.Begin(camera.WorldToScreenPoint(touchWorld));
        yield return null;
        Require(manager.DragPointer.HasValue && manager.jigsawOnMouse == piece,
            "E25 real touch captures the intended tray piece.");
        input.Move(end);
        yield return null;
        input.End(end);
        yield return null;
        input.Release();
        Require(!manager.DragPointer.HasValue && piece.theColumn == 2 && piece.theRow == 2,
            "E25 release snaps the dragged Jigsaw piece to the live cell.");
    }

    private static IEnumerator VerifyMinesweeper(Camera camera, Port41Round20TouchInput input)
    {
        var session = GridSession(M16GridMode.Minesweeper);
        var cell = session.Minesweeper.GetCell(2, 3);
        AssertGridHit(session, GridPoint(camera, 3, 2));
        input.Begin(GridPoint(camera, 3, 2));
        yield return null;
        yield return new WaitForSecondsRealtime(M16GridGestureSurface.HoldTime + .06f);
        input.End(GridPoint(camera, 3, 2));
        yield return null;
        input.Release();
        Require(cell.IsFlagged && !cell.IsRevealed, "E25 actual long touch flags without uncovering.");
        var safe = Enumerable.Range(0, session.Lawn.columnNum).Select(column => (column, cell: session.Minesweeper.GetCell(2, column)))
            .First(item => item.cell != null && !item.cell.IsMine && !item.cell.IsFlagged);
        yield return Tap(input, GridPoint(camera, safe.column, 2));
        Require(safe.cell.IsRevealed, "E25 actual short touch reveals a safe Minesweeper cell.");
    }

    private static IEnumerator VerifyBejeweled(Camera camera, Port41Round20TouchInput input)
    {
        var session = GridSession(M16GridMode.Bejeweled);
        int row = session.Lawn.roadNum / 2;
        var start = GridPoint(camera, 2, row);
        AssertGridHit(session, start);
        yield return Tap(input, start);
        var selected = session.Bejeweled.plantSelected;
        Require(selected != null && selected.thePlantColumn == 2, "E25 Bejeweled touch selects the authored cell actor.");
        input.Begin(start);
        yield return null;
        Vector2 end = GridPoint(camera, 3, row);
        input.Move(end);
        yield return null;
        input.End(end);
        yield return null;
        input.Release();
        Require(selected.thePlantColumn == 3, "E25 Bejeweled swipe reaches the existing swap coroutine.");
    }

    private static IEnumerator Verify2048(Camera camera, Port41Round20TouchInput input)
    {
        var session = GridSession(M16GridMode.Game2048);
        var start = GridPoint(camera, 4, 2);
        AssertGridHit(session, start);
        yield return Swipe(input, start, Vector2.up);
        var heading = Object.FindObjectsOfType<TMP_Text>().FirstOrDefault(label => label.text.StartsWith("2048"));
        Require(heading != null && heading.text.Contains("↑"), "E25 2048 applies the real up swipe.");
    }

    private static IEnumerator VerifySnake(Camera camera, Port41Round20TouchInput input)
    {
        var session = GridSession(M16GridMode.Snake);
        var start = GridPoint(camera, 4, 2);
        AssertGridHit(session, start);
        yield return Swipe(input, start, Vector2.left);
        Require(session.Snake.Facing == SnakeManager.Direction.Left, "E25 a real swipe turns the Snake.");
    }

    private static IEnumerator VerifyScratch(Camera camera, Port41Round20TouchInput input)
    {
        var menu = Object.FindObjectOfType<ScratchOffMenu>();
        Require(menu != null && menu.cells.Count > 0, "E25 actual scratch menu contains real cells.");
        var cell = menu.cells.First(candidate => candidate != null && candidate.isActiveAndEnabled);
        var point = HitControl(cell);
        input.Begin(point);
        yield return null;
        input.Move(point + new Vector2(20f, 20f));
        yield return null;
        input.End(point + new Vector2(20f, 20f));
        yield return null;
        input.Release();
        Require(cell.scratchRT != null && ScratchCell.ActiveMaskCount > 0 && cell.scratchProgress > 0f,
            "E25 real ScratchOff touch erases a render mask.");
    }

    private static IEnumerator VerifyBilliard(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.BilliardBall);
        yield return Port41Round23FullParityTests.WaitFor(
            () => Board.Instance != null && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
            "E25 Billiard intro reaches active play");
        yield return null;
        var manager = Object.FindObjectOfType<BilliardManager>();
        Require(manager != null && manager.whiteBall != null && manager.billiardRod != null, "E25 real challenge billiard table is active.");
        Vector2 point = camera.WorldToScreenPoint(manager.whiteBall.transform.position + Vector3.right);
        input.Begin(point);
        yield return null;
        Require(manager.billiardRod.AimingPointer.HasValue, "E25 billiard cue captures a real touch.");
        capture("arcade-billiard.png");
        input.End(point);
        yield return null;
        input.Release();
        Require(manager.whiteBall.rb.velocity.x < -1f && !manager.billiardRod.AimingPointer.HasValue,
            "E25 release moves the actual billiard ball.");
        yield return ReturnToTitle();
    }

    private static IEnumerator VerifyRhythm(Port41Round20TouchInput input, Action<string> capture)
    {
        var board = OpenBoard(SceneType.LongMap_rhy, ChallengeLevel.RhythmGame);
        var level = new RhythmGameLevelData();
        level.OnBoardAwake(board);
        InitBoard.MountLevelHud(board, GameAPP.canvasUp.transform);
        level.OnBoardStart(board);
        var manager = board.GetComponentInChildren<RhythmGameManager>();
        // The title's dismissal deliberately consumes world touches until the next frame.
        yield return null;
        yield return null;
        Require(manager != null && manager.TouchReady && manager.currentLevel.notes.Count > 0,
            $"E25 real rhythm chart and touch controls are active. Manager={manager}, status={GameAPP.theGameStatus}, modal={UIModalInput.BlocksWorldInput}.");
        var first = manager.currentLevel.notes.OrderBy(note => note.time).First();
        Require(board.GetComponentsInChildren<Canvas>(true).All(c => c.name != "Rhythm touch lanes"),
            "E25 Rhythm runs cleanly in world space without surrogate Rhythm touch lanes UI.");
        float trackX = first.track < manager.tracks.Count && manager.tracks[first.track] != null
            ? manager.tracks[first.track].transform.position.x
            : (first.track - 1.5f) * 2.2f;
        float trackY = first.track < manager.tracks.Count && manager.tracks[first.track] != null
            ? manager.tracks[first.track].transform.position.y
            : -3.0f;
        float hit = first.time + manager.currentLevel.audioOffset;
        double limit = Time.realtimeSinceStartupAsDouble + 6;
        while (manager.currentBGMTime < hit - .03f && Time.realtimeSinceStartupAsDouble < limit)
            yield return null;
        Vector2 point = Camera.main.WorldToScreenPoint(new Vector3(trackX, trackY, 0f));
        input.Begin(point);
        yield return null;
        Require(manager.holdKeyPressed[first.track] && manager.comboManager.currentCombo > 0,
            "E25 world-space track touch judges a note on the authored audio chart.");
        input.End(point);
        yield return null;
        input.Release();
        Require(!manager.holdKeyPressed[first.track], "E25 rhythm lane releases its finger.");
        capture("arcade-rhythm.png");
        yield return ReturnToTitle();
    }

    private static IEnumerator VerifyPot(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        var board = OpenBoard(SceneType.PVPScaryPot, ChallengeLevel.PVPScaryPot);
        var level = new PVPScaryPot.PVP();
        level.OnBoardAwake(board);
        InitBoard.MountLevelHud(board, GameAPP.canvasUp.transform);
        level.OnBoardStart(board);
        yield return null;
        Require(GameAPP.canvasUp.GetComponentsInChildren<UIButton>().Count(button => button.name == "切换标题") == 1,
            "E25 PVP HUD builds one set of touch controls when mounted and restarted by the Board.");
        Physics2D.SyncTransforms();
        var (pot, point) = board.GetComponentsInChildren<ScaryPot>()
            .Select(pot => (pot, collider: pot.GetComponentInChildren<Collider2D>()))
            .Where(item => item.collider != null)
            .Select(item => (item.pot, point: (Vector2)camera.WorldToScreenPoint(item.collider.bounds.center)))
            .FirstOrDefault(item => camera.pixelRect.Contains(item.point)
                && !TouchSkillRouter.IsPointerOverUI(22, item.point, out _));
        Require(pot != null, "E25 real PVP board has a reachable pot.");
        bool opened = false;
        foreach (var target in board.GetComponentsInChildren<ScaryPot>().Where(candidate =>
            candidate.theItemColumn == pot.theItemColumn && candidate.theItemRow == pot.theItemRow))
            target.Opened += _ => opened = true;
        capture("arcade-pvp-pot.png");
        yield return Tap(input, point);
        float potDeadline = Time.realtimeSinceStartup + 2f;
        while (!opened && Time.realtimeSinceStartup < potDeadline) yield return null;
        Require(opened, "E25 real touch opens the PVP pot.");
        yield return ReturnToTitle();
    }

    private static Board OpenBoard(SceneType scene, ChallengeLevel level)
    {
        var title = Object.FindObjectOfType<MainMenu>();
        Require(title != null, $"E25 title is available before {scene}.");
        title.gameObject.SetActive(false);
        GameAPP.theBoardType = (int)LevelType.Challenge;
        GameAPP.theBoardLevel = (int)level;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
        Require(SceneCatalog.TryCreateBoard(scene, out var board, out var error), $"E25 authored {scene} board: {error}");
        return board;
    }

    private static IEnumerator ReturnToTitle()
    {
        UIMgr.EnterMainMenu();
        yield return null;
        yield return null;
        Require(Object.FindObjectOfType<MainMenu>() != null && Board.Instance == null,
            "E25 later mini-game entry returns to the real title.");
    }

    private static IEnumerator VerifyGameplayHooks(Camera camera, Port41Round20TouchInput input)
    {
        var board = OpenBoard(SceneType.Day, ChallengeLevel.BilliardBall);
        var target = board.createZombie.SetZombie(4, 2, 0)?.GetComponent<Zombie>();
        var plant = board.createPlant.SetPlant(2, 2, 0, isFreeSet: true)?.GetComponent<Plant>();
        Require(target != null && plant != null, "E25 status effects run against real vanilla actors.");
        yield return null;
        var freeze = new FreezeEffect(target, 2f);
        freeze.OnStart();
        Require(target.theFreezeCountDown > 0f, "E25 freeze initially affects the actor.");
        freeze.OnRemove();
        Require(target.theFreezeCountDown == 0f && target.freezeSpeed == 1f, "E25 FreezeEffect removes frozen state.");
        var rb = target.GetComponent<Rigidbody2D>();
        Require(rb != null, "E25 authored zombie has the body used for launch.");
        var launch = new LaunchEffect(target, 6f);
        launch.OnStart();
        Require(!rb.isKinematic && rb.gravityScale == 1f, "E25 LaunchEffect puts the live actor into flight.");
        launch.OnRemove();
        Require(rb.isKinematic && rb.gravityScale == 0 && rb.velocity == Vector2.zero,
            "E25 LaunchEffect returns the actor to the lawn.");
        var curse = new PlantCurseEffect(plant, 2f);
        curse.OnStart();
        curse.OnRemove();
        target.theMaxHealth = 2000;
        target.theHealth = 2000f;
        var portal = new PortalEffect(target, 2f);
        portal.OnStart();
        float before = target.CurrentFirstHealth;
        portal.OnRemove();
        Require(target.CurrentFirstHealth < before, "E25 PortalEffect applies its actual exit damage.");
        IEnPoweredPlant powered = new EmpowermentTarget();
        var data = new CustomizedPlant { strikeRate = .3f, strikeDamage = 75f, damageMultiplier = 1.5f };
        powered.InitData(data);
        Require(powered.GetLastDamage(40) == 60 && powered.StrikeRate == .3f && powered.StrikeDamage == 75f
            && powered.Empowerments != data.empowerments, "E25 empowerment initializes and scales the exposed damage hook.");

        var flyAsset = Resources.Load<GameObject>("plants/pumpkin/ultimatepumpkin/UltimateLittleFly");
        var holeAsset = Resources.Load<GameObject>("plants/peashooter/lanternpea/ultimatelanternsplit/BlackHole");
        Require(flyAsset != null && flyAsset.GetComponent<UltimateLittleFly>() != null
            && holeAsset != null && holeAsset.GetComponent<BlackHole_split>() != null,
            "E25 empowered fly and split portal are present on their real prefabs.");
        var targetBounds = target.GetComponent<Collider2D>().bounds;
        var fly = Object.Instantiate(flyAsset, new Vector3(targetBounds.center.x - targetBounds.extents.y, targetBounds.center.y + 0.5f, 0f), Quaternion.identity, board.transform);
        var hole = Object.Instantiate(holeAsset, target.transform.position, Quaternion.identity, board.transform)
            .GetComponent<BlackHole_split>();
        var hook = fly.GetComponent<UltimateLittleFly>();
        typeof(LittleFly).GetField("target", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(hook, target);
        before = target.CurrentFirstHealth;
        typeof(UltimateLittleFly).GetMethod("AnimShoot", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(hook, null);
        Require(target.CurrentFirstHealth < before, "E25 UltimateLittleFly's authored animation hook damages a legal target.");
        before = target.CurrentFirstHealth;
        hole.AnimDesotry();
        Require(target.CurrentFirstHealth < before, "E25 BlackHole_split damages an actor at the collapse point.");
        Object.Destroy(fly);
        Object.Destroy(hole.gameObject);

        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.IZ, 1);
        yield return Port41Round23FullParityTests.WaitFor(() => Board.Instance?.isIZ == true
            && IZBottomMenu.Instance != null && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame,
            "E25 starts a live IZ board for the Eve draft");
        IZBottomMenu.Instance.NewEveMode();
        var manager = EveManager.Instance;
        Require(manager != null && manager.newEve, "E25 the authored IZ menu starts New Eve.");
        manager.SelectTeam(0);
        manager.SelectConfirm();
        yield return null;
        var draft = Object.FindObjectOfType<EveBuffMenu>();
        Require(draft != null && Time.timeScale == 0f, "E25 the real Eve draft pauses the board clock.");
        draft.PopMenu();
        Require(UIModalInput.CanReceive(draft) && Time.timeScale == 0f,
            "E25 the live Eve draft stays open until a buff is selected.");
        var option = draft.windows.First(window => window != null && window.isActiveAndEnabled && window.Interactable);
        var buff = option.buffType;
        yield return Port41Round24RogueTreasureTests.Tap(camera, input, option.HitGraphic);
        Require(manager.newEveData.CheckBuff(buff, 0) && manager.gameUpdate != null
            && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame && Time.timeScale > 0f,
            "E25 selecting a live Eve buff resumes the board clock.");
        yield return ReturnToTitle();
    }

    private sealed class EmpowermentTarget : IEnPoweredPlant
    {
        public float DamageMultiplier { get; set; }
        public List<Empowerment> Empowerments { get; set; }
        public float StrikeDamage { get; set; }
        public float StrikeRate { get; set; }
    }

    private static M16GridGestureSession GridSession(M16GridMode mode)
    {
        var session = Board.Instance?.GetComponent<M16GridGestureSession>();
        Require(session != null && session.Mode == mode && session.Surface != null,
            $"E25 the real {mode} surface is active.");
        return session;
    }

    private static Vector2 GridPoint(Camera camera, int column, int row)
    {
        var viewport = camera.GetComponent<BoardViewportController>();
        Vector2 point = default;
        Require(viewport != null && viewport.TryCellToScreen(column, row, out point),
            $"E25 board cell ({column}, {row}) is visible inside the viewport.");
        return point;
    }

    private static void AssertGridHit(M16GridGestureSession session, Vector2 point)
    {
        var first = FirstHit(point);
        Require(first != null && ExecuteEvents.GetEventHandler<IPointerDownHandler>(first) == session.Surface.gameObject,
            $"E25 grid touches at {point} hit the {session.Mode} gesture surface, got {first?.name}.");
    }

    private static Vector2 ViewportPoint(Camera camera, float x, float y) =>
        camera.pixelRect.min + Vector2.Scale(camera.pixelRect.size, new Vector2(x, y));

    private static Vector2 HitControl(Component control)
    {
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)control.transform;
        var canvas = control.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
        var first = FirstHit(screen);
        Require(Camera.main.pixelRect.Contains(screen) && first != null
            && (first.transform == control.transform || first.transform.IsChildOf(control.transform)),
            $"E25 raycast at the visible center of {control.name} ({screen}) hits {first?.name}.");
        return screen;
    }

    private static GameObject FirstHit(Vector2 screen)
    {
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screen }, hits);
        return hits.Count > 0 ? hits[0].gameObject : null;
    }

    private static IEnumerator Tap(Port41Round20TouchInput input, Vector2 point)
    {
        input.Begin(point);
        yield return null;
        input.End(point);
        yield return null;
        input.Release();
    }

    private static IEnumerator Swipe(Port41Round20TouchInput input, Vector2 point, Vector2 direction)
    {
        var end = point + direction * (M16GridGestureSurface.SwipeThreshold + 16f);
        input.Begin(point);
        yield return null;
        input.Move(end);
        yield return null;
        input.End(end);
        yield return null;
        input.Release();
    }
}
