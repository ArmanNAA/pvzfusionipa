using System;
using System.Collections;
using System.IO;
using System.Linq;
using AutoChess;
using GameLevel;
using RhythmGame;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;
using SceneCatalog = GameLevel.Scene.SceneManager;

public static class Port41Round17SecondaryTests
{
    public static void Run()
    {
        var table = Resources.Load<GameObject>("background/prefab/BilliardBallDay");
        var billiards = table != null ? table.GetComponentInChildren<BilliardManager>(true) : null;
        Require(billiards != null && billiards.whiteBall != null && billiards.billiardRod != null,
            "E20 real billiard prefab retains its white ball and cue bindings.");
        var rhythm = Resources.Load<GameObject>("board/game/rhyhm/RhyhmManager");
        var rhythmManager = rhythm != null ? rhythm.GetComponent<RhythmGameManager>() : null;
        var chart = RhythmGameLevelData.LoadChart();
        Require(rhythmManager != null && rhythmManager.tracks.Count == 4 && rhythmManager.notePrefab != null
            && chart.notes.Count > 0 && chart.bpm > 0f && chart.musicName == "music/loon"
            && Resources.Load<AudioClip>(chart.musicName) != null,
            "E20 four authored tracks, real Loon chart and typed AudioClip.");
        Require(Resources.Load<GameObject>(SceneCatalog.GetBackgroundPath(SceneType.AutoChess)) != null
            && Resources.Load<GameObject>(SceneCatalog.GetBackgroundPath(SceneType.LongMap_rhy)) != null,
            "E20 real AutoChess and rhythm world resources are registered.");
        Debug.Log("[E20 SECONDARY ASSETS PASS] Actual billiard table, cue, Loon chart/audio, note tracks and shop world.");
    }

    public static IEnumerator RunLive() => Port41Round4PlayRunner.RunSuites(17,
        ("E20 Billiard touch charge", VerifyBilliard()),
        ("E20 Rhythm lane timing", VerifyRhythm()),
        ("E20 Bejeweled tap and swipe", VerifyBejeweled()),
        ("E20 AutoChess shop UI", VerifyAutoChess()));

    private static IEnumerator VerifyBilliard()
    {
        var previous = EnterGame();
        Board board = null;
        GameObject modal = null;
        try
        {
            Require(SceneCatalog.TryCreateBoard(SceneType.BilliardBallDay, out board, out string error),
                $"E20 actual billiard world loads: {error}");
            yield return null;
            var manager = board.GetComponentInChildren<BilliardManager>();
            Require(manager != null && manager.billiardRod != null && manager.whiteBall.rb != null,
                "E20 authored billiard controller, rod and rigidbody are active.");
            var rod = manager.billiardRod;
            Vector2 point = Camera.main.WorldToScreenPoint(manager.whiteBall.transform.position + Vector3.right);
            Require(rod.BeginAim(200, point) && rod.UpdateAim(200, point) && rod.force >= 2f
                && !rod.EndAim(201, point) && rod.AimingPointer == 200 && rod.line.enabled,
                "E20 authored cue follows the captured finger and rejects another finger's release.");
            modal = OpenProtectionModal();
            Require(!rod.AimingPointer.HasValue && !rod.line.enabled && manager.whiteBall.rb.velocity.sqrMagnitude < 0.01f,
                "E20 real modal cancels aim without taking the shot.");
            Object.DestroyImmediate(modal);
            modal = null;
            yield return null;
            Require(rod.BeginAim(204, point), "E20 player can aim again after the modal is closed.");
            Require(rod.EndAim(204, point) && !rod.AimingPointer.HasValue && manager.whiteBall.rb.velocity.x < -1f,
                "E20 valid release actually launches the staged white ball.");
        }
        finally
        {
            if (modal != null) Object.DestroyImmediate(modal);
            if (board != null) Object.DestroyImmediate(board.gameObject);
            Restore(previous);
        }
        Require(BilliardManager.Instance == null, "E20 billiard controller releases its singleton on exit.");
        yield return null;
    }

    private static IEnumerator VerifyRhythm()
    {
        var previous = EnterGame();
        Board board = null;
        GameObject modal = null;
        GameObject temporaryEvents = EventSystem.current == null ? new GameObject("E20 rhythm events", typeof(EventSystem)) : null;
        try
        {
            Require(SceneCatalog.TryCreateBoard(SceneType.LongMap_rhy, out board, out string error),
                $"E20 actual rhythm world loads: {error}");
            var level = new RhythmGameLevelData();
            level.OnBoardAwake(board);
            level.OnBoardStart(board);
            var manager = board.GetComponentInChildren<RhythmGameManager>();
            Require(manager != null && manager.board == board && manager.bgmSource != null
                && manager.bgmSource.clip != null && manager.TouchReady,
                "E20 mounted authored rhythm track controller is ready with real music.");
            var first = manager.currentLevel.notes.OrderBy(n => n.time).First();
            float hit = first.time + manager.currentLevel.audioOffset;
            var deadline = Time.realtimeSinceStartupAsDouble + 6d;
            while (manager.currentBGMTime < hit - 0.04f && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Require(Mathf.Abs(manager.currentBGMTime - hit) <= 0.15f,
                "E20 tracked timeline reaches first cue within its touch judgement window.");
            Require(manager.BeginLane(first.track, 211) && manager.holdKeyPressed[first.track] && manager.comboManager.currentCombo == 1,
                "E20 actual lane pointer judges the first authored tap cue.");
            for (int track = 0; track < 4; track++)
            {
                if (track == first.track) continue;
                Require(!manager.BeginLane(track, 211) && !manager.holdKeyPressed[track],
                    "E22 a finger cannot take a second lane.");
                manager.BeginLane(track, 220 + track);
                manager.EndLane(track, 211);
                Require(manager.holdKeyPressed[track], "E22 another finger cannot release the lane.");
            }
            Require(manager.holdKeyPressed.All(pressed => pressed), "E22 all four rhythm lanes hold independent contacts.");
            modal = OpenProtectionModal();
            Require(manager.holdKeyPressed.All(pressed => !pressed) && !manager.TouchReady,
                "E20 modal synchronously relinquishes the beat contact.");
            Debug.Log("[E22 RHYTHM PASS] Authored timed tap, all four lane contacts, pointer isolation and modal cancellation.");
            float before = manager.currentBGMTime;
            yield return null;
            yield return null;
            Require(Mathf.Approximately(manager.currentBGMTime, before), "E20 paused chart clock does not drift behind the modal.");
        }
        finally
        {
            if (modal != null) Object.DestroyImmediate(modal);
            if (board != null) Object.DestroyImmediate(board.gameObject);
            if (temporaryEvents != null) Object.DestroyImmediate(temporaryEvents);
            Restore(previous);
        }
        Require(RhythmGameManager.Instance == null, "E20 rhythm controller releases its singleton and track input.");
        yield return null;
    }

    private static IEnumerator VerifyBejeweled()
    {
        var previous = EnterGame();
        Board board = null;
        try
        {
            Require(SceneCatalog.TryCreateBoard(SceneType.Day, out board, out string error),
                $"E20 live match board loads: {error}");
            var manager = board.gameObject.AddComponent<BejeweledManager>();
            manager.board = board;
            int row = board.roadNum / 2;
            var left = board.createPlant.SetPlant(2, row, 0, isFreeSet: true)?.GetComponent<Plant>();
            var right = board.createPlant.SetPlant(3, row, 1, isFreeSet: true)?.GetComponent<Plant>();
            yield return null;
            Require(left != null && right != null && Camera.main.TryGetComponent<BoardViewportController>(out var _),
                "E20 two actual plant actors and the live viewport exist.");
            var viewport = Camera.main.GetComponent<BoardViewportController>();
            Vector2 a = default, b = default;
            Require(viewport.TryCellToScreen(2, row, out a) && viewport.TryCellToScreen(3, row, out b),
                "E20 match playfield accepts the two projected cells.");
            Require(manager.RouteLawnContact(223, a, TouchPhase.Began)
                && !manager.RouteLawnContact(224, a, TouchPhase.Ended)
                && manager.RouteLawnContact(223, a, TouchPhase.Ended) && manager.plantSelected == left,
                "E20 direct press selects the authored plant and a foreign ID cannot end it.");
            Require(manager.RouteLawnContact(225, b, TouchPhase.Began)
                && manager.RouteLawnContact(225, b, TouchPhase.Ended)
                && left.thePlantColumn == 3 && right.thePlantColumn == 2,
                "E20 the neighbouring tap reaches the existing match-swap coroutine.");
            var deadline = Time.unscaledTime + 0.35f;
            while (Time.unscaledTime < deadline) yield return null;
            Require(left.thePlantColumn == 2 && right.thePlantColumn == 3,
                "E20 the staged no-match rollback remains intact.");
            Vector2 swiped = a + Vector2.right * (M16GridGestureSurface.SwipeThreshold + 5f);
            Require(manager.RouteLawnContact(226, a, TouchPhase.Began)
                && manager.RouteLawnContact(226, swiped, TouchPhase.Moved)
                && manager.RouteLawnContact(226, swiped, TouchPhase.Ended) && left.thePlantColumn == 3,
                "E20 an actual four-way swipe triggers the existing plant exchange.");
        }
        finally
        {
            if (board != null) Object.DestroyImmediate(board.gameObject);
            Restore(previous);
        }
        yield return null;
    }

    private static IEnumerator VerifyAutoChess()
    {
        string sandbox = Port41VerificationPaths.Scratch("e20-autochess-" + Guid.NewGuid().ToString("N"));
        using var saveScope = AutoChessSaveSystem.UseTestSaveDirectory(sandbox);
        var previous = EnterGame();
        Board board = null;
        try
        {
            Require(SceneCatalog.TryCreateBoard(SceneType.AutoChess, out board, out string error),
                $"E20 actual shop arena loads: {error}");
            new AutoChessLevel().StartAutoChess(board);
            yield return null;
            var economy = board.GetComponent<EconomyManager>();
            var shop = board.GetComponent<ShopManager>();
            var ui = board.GetComponent<AutoChessUI>();
            Require(economy != null && shop != null && ui != null && shop.CurrentShopPlants.Count > 0,
                "E20 normal stage startup produces visible stocked shop controls.");
            economy.EarnGold(20);
            FindButton(ui, "刷新商店").onClick.Invoke();
            Require(shop.RerollCountThisRound == 1, "E20 reroll button calls the existing paid shop operation.");
            int slot = System.Linq.Enumerable.Range(0, shop.CurrentShopPlants.Count)
                .First(i => shop.CurrentShopPlants[i] != null && shop.CurrentShopPlants[i].Cost <= economy.CurrentGold);
            int before = economy.CurrentGold;
            int cost = shop.CurrentShopPlants[slot].Cost;
            FindButton(ui, $"Shop offer {slot}").onClick.Invoke();
            Require(shop.CurrentShopPlants[slot] == null && economy.CurrentGold == before - cost,
                "E20 purchase button resolves the actual offer and cost.");
            FindButton(ui, "出售选中").onClick.Invoke();
            Require(economy.CurrentGold == before, "E20 sell button removes the purchased actor and calls the staged refund.");
            int currentLevel = economy.CurrentLevel;
            var upgrade = FindButton(ui, "购买经验");
            upgrade.onClick.Invoke();
            upgrade.onClick.Invoke();
            Require(economy.CurrentLevel > currentLevel, "E20 experience button updates the actual staged level.");
        }
        finally
        {
            if (board != null) Object.DestroyImmediate(board.gameObject);
            Restore(previous);
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }
        Require(AutoChessUI.Instance == null && EconomyManager.Instance == null && ShopManager.Instance == null
            && RoundManager.Instance == null && SynergyManager.Instance == null,
            "E20 real shop/HUD and manager singletons are released.");
        Debug.Log("[E20 SECONDARY LIVE PASS] Real billiards charge/aim, touch rhythm judgement, match gestures and shop operations.");
        yield return null;
    }

    private static GameObject OpenProtectionModal()
    {
        var go = Object.Instantiate(Resources.Load<GameObject>("ui/prefabs/GardenProtectionMenu"));
        go.SetActive(true);
        UIModalInput.Attach(go);
        return go;
    }

    private static Button FindButton(AutoChessUI hud, string name)
    {
        var button = hud.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name == name);
        Require(button != null && button.interactable, $"E20 actual shop button can be pressed: {name}");
        return button;
    }

    private static (int, int, int, float) EnterGame()
    {
        var previous = (GameAPP.theGameStatus, GameAPP.theBoardType, GameAPP.theBoardLevel, Time.timeScale);
        (GameAPP.theGameStatus, GameAPP.theBoardType, GameAPP.theBoardLevel, Time.timeScale) =
            ((int)GameAPP.GameStatus.InGame, (int)LevelType.Challenge, -1, 1f);
        return previous;
    }

    private static void Restore((int, int, int, float) previous)
    {
        (GameAPP.theGameStatus, GameAPP.theBoardType, GameAPP.theBoardLevel, Time.timeScale) = previous;
    }
}
