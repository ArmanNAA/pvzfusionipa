using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameLevel.RogueShooting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Port41EngineeringTests;
using static Port41Round23FullParityTests;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static class Port41Round26ShootingTests
{
    private const int EvolutionLevel = 140;
    private static readonly System.Reflection.FieldInfo PrizeLandedField =
        typeof(PrizeMgr).GetField("isLand", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

    public static IEnumerator RunLive(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        var previousRandom = UnityEngine.Random.state;
        float previousScale = Time.timeScale;
        int previousDifficulty = GameAPP.difficulty;
        UnityEngine.Random.InitState(EvolutionLevel);
        GameAPP.difficulty = 1;
        try
        {
            yield return EnterShooting(camera, input);
            var board = Board.Instance;
            var shooting = board.GetComponent<ShootingManager>();
            var evolution = board.GetComponent<GodManager>();
            Require(shooting != null && evolution != null && board.boardTag.rogueShooting
                && GameAPP.theBoardLevel == EvolutionLevel && board.theWave == 0 && board.theMaxWave == 100,
                "E29 starts the actual authored 100-wave level at wave zero.");

            var openingCard = InGameUIMgr.Instance.cardOnBank
                .Where(slot => slot != null).Select(slot => slot.GetComponent<CardUI>()).Single(evolution.HandlesCard);
            int openingType = openingCard.theSeedType;
            int openingBalance = board.theSun;
            int openingPrice = openingCard.theSeedCost;
            yield return Tap(input, camera, openingCard.GetComponent<Graphic>());
            Require(Lawnf.GetAllPlants(board).Any(plant => plant.thePlantType == openingType)
                && board.theSun == openingBalance - openingPrice,
                "E29 the real stage packet spends sun and deploys its plant through touch.");

            PrepareDefence(board);
            // Keep the real roster, scheduler and combat. The isolated fixture adds
            // lane coverage and buffs its defenders so 100 consecutive waves fit a batch run.
            Time.timeScale = 8f;
            int walletBefore = ShootingManager.ReadSavedGodCoins();
            yield return PlayAllWaves(board, capture);

            var trophy = board.GetComponentInChildren<PrizeMgr>();
            Require(trophy != null && trophy.isTrophy && board.theCurrentNumOfZombieUncontroled == 0,
                "E29 actual enemy deaths leave one physical victory trophy and no hostile zombies.");
            Time.timeScale = 2f;
            yield return WaitFor(() =>
            {
                if (trophy == null || PrizeLandedField == null || !(bool)PrizeLandedField.GetValue(trophy)) return false;
                if (!trophy.TryGetComponent<Collider2D>(out var shape) || !shape.enabled) return false;
                Vector2 point = camera.WorldToScreenPoint(shape.bounds.center);
                if (!IOSDisplayAdapter.ContainsGameplayPoint(camera, point)) return false;
                Physics2D.SyncTransforms();
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                return hits.All(hit => !(hit.module is GraphicRaycaster))
                    && Physics2D.OverlapPointAll(shape.bounds.center)
                        .Any(hit => hit != null && hit.GetComponentInParent<PrizeMgr>() == trophy);
            }, "E29 the real trophy settles on a reachable, unobstructed lawn coordinate");
            Time.timeScale = 1f;
            capture("r26-god-shooting-trophy");
            yield return null;
            int victoryCoins = ShootingGodCoinRewards.GetVictoryReward(shooting.maxStage, shooting.hellMode);
            for (int attempt = 0; attempt < 2 && ShootingManager.ReadSavedGodCoins() == walletBefore && trophy != null; attempt++)
            {
                Physics2D.SyncTransforms();
                try
                {
                    input.Begin(camera.WorldToScreenPoint(trophy.GetComponent<Collider2D>().bounds.center));
                    yield return null;
                    input.End(input.GetTouch(0).position);
                    yield return null;
                }
                finally { input.Release(); }
            }
            Time.timeScale = 2f;

            Require(victoryCoins > 0, "E29 the authored single-stage victory grants God Coins.");
            yield return WaitFor(() => ShootingManager.ReadSavedGodCoins() == walletBefore + victoryCoins,
                "E29 touching the authored victory award commits exactly its saved wallet delta");
            yield return WaitFor(() => Board.Instance == null && ShootingManager.Instance == null
                && UIModalInput.CanReceive(Object.FindObjectOfType<MainMenu>()),
                "E29 the normal trophy animation releases the shooting mode and returns to the title");
            Require(GameAPP.clgLevelCompleted[EvolutionLevel]
                && ShootingManager.ReadSavedGodCoins() == walletBefore + victoryCoins,
                "E29 authored completion and saved God Coins still hold after the board is destroyed.");
            Debug.Log($"[E29 GOD SHOOTING PASS] All 100 authored waves observed in order, real defender kills, trophy touch, {victoryCoins} persisted God Coins and normal title return.");
        }
        finally
        {
            input.Release();
            Time.timeScale = previousScale;
            GameAPP.difficulty = previousDifficulty;
            UnityEngine.Random.state = previousRandom;
        }
    }

    private static Graphic HitGraphicNamed(GameObject root, string name)
    {
        var node = root != null ? root.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(t => t.name == name && t.gameObject.activeInHierarchy) : null;
        if (node == null) return null;
        if (node.TryGetComponent<Selectable>(out var sel)) return sel.targetGraphic;
        if (node.TryGetComponent<UIButton>(out var ui)) return ui.HitGraphic;
        if (node.TryGetComponent<TheButton>(out var legacy)) return legacy.HitGraphic;
        return node.GetComponent<Graphic>();
    }

    private static IEnumerator EnterShooting(Camera camera, Port41Round20TouchInput input)
    {
        bool prevAdv45 = GameAPP.advLevelCompleted[45];
        GameAPP.advLevelCompleted[45] = true;
        try
        {
            var title = Object.FindObjectOfType<MainMenu>();
            title.EnterNormalMenu("GodShootingMenu");
            yield return WaitFor(() => GameObject.Find("GodShootingMenu") != null, "E29 the authored GodShootingMenu");
            yield return null;
            var godMenu = GameObject.Find("GodShootingMenu");
            var almanacBtn = HitGraphicNamed(godMenu, "GodAlmanac");
            Require(almanacBtn != null, "E29 GodShootingMenu exposes GodAlmanac button.");
            yield return Tap(input, camera, almanacBtn);
            yield return WaitFor(() => Object.FindObjectOfType<GodShootingMenu>() != null
                && Object.FindObjectOfType<GodShootingMenu>().basePlantsContainer != null
                && Object.FindObjectOfType<GodShootingMenu>().basePlantsContainer.childCount > 0,
                "E29 the real route workshop opens cleanly");
            yield return ReturnToTitle();

            title = Object.FindObjectOfType<MainMenu>();
            yield return WaitFor(() => Port41Round29MenuTests.TitleIsIdle(title), "E29 title reaches idle before HotLevel");
            var hotGraphic = HitGraphicNamed(title.gameObject, "HotLevel");
            Require(hotGraphic != null, "E29 MainMenu exposes HotLevel button.");
            yield return Tap(input, camera, hotGraphic);
            yield return WaitFor(() => GameObject.Find("HotLevelMenu") != null, "E29 HotLevelMenu opens");
            yield return null;
            var hotMenu = GameObject.Find("HotLevelMenu");
            var rogueBtn = hotMenu.GetComponentsInChildren<Advanture_Btn>(true)
                .FirstOrDefault(b => b != null && b.gameObject.activeInHierarchy && b.levelType == 1 && b.buttonNumber == 140);
            Graphic rogueGraphic = rogueBtn != null
                ? (rogueBtn.TryGetComponent<UIButton>(out var ui) ? ui.HitGraphic
                    : rogueBtn.TryGetComponent<TheButton>(out var legacy) ? legacy.HitGraphic
                    : rogueBtn.GetComponent<Graphic>())
                : null;
            Require(rogueGraphic != null, "E29 HotLevelMenu exposes RogueShooting (1, 140).");
            yield return Tap(input, camera, rogueGraphic);
        }
        finally
        {
            GameAPP.advLevelCompleted[45] = prevAdv45;
        }
        yield return WaitFor(() => Board.Instance != null && (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting
            || GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame), "E29 the authored intro reaches the bank");
        if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting)
        {
            var hud = InGameUIMgr.Instance;
            Require(hud != null && hud.CreateAndAddCard((int)PlantType.Peashooter, quick: true) != null,
                "E29 starts with a real selected seed packet.");
            yield return null;
            var start = HitGraphicNamed(hud.gameObject, "StartGameButton");
            yield return Tap(input, camera, start);
        }
        yield return WaitFor(() => InGameUIMgr.Instance != null && GodManager.Instance != null
            && InGameUIMgr.Instance.cardOnBank.Any(slot => slot != null
                && GodManager.Instance.HandlesCard(slot.GetComponent<CardUI>())),
            "E29 publishes its evolution packet on AnimUIOver");
        for (int step = 0; step < 2; step++)
        {
            MultipleChoiceMenu choice = null;
            yield return WaitFor(() =>
            {
                choice = Object.FindObjectsOfType<MultipleChoiceMenu>()
                    .LastOrDefault(m => m != null && m.isActiveAndEnabled && m.windowOptionPairs.Count > 0);
                return choice != null && Port41Round23StickTouchTests.OptionsSettled(choice);
            }, $"MultipleChoiceMenu step {step} options settle");
            yield return null;
            var firstWindow = choice.windowOptionPairs.First().Key;
            yield return Tap(input, camera, firstWindow.HitGraphic);
            if (choice != null && choice.confirmMode && choice.confirmButton != null)
                yield return Tap(input, camera, choice.confirmButton.HitGraphic);
        }
        yield return WaitFor(() => GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame
            && Object.FindObjectOfType<MultipleChoiceMenu>() == null,
            "E29 starts real battle after difficulty and stage selection");
    }

    private static readonly int[] ExpectedVehicles = { 16, 40, 83, 31, 56, 26, 321, 210, 86, 112, 238, 327 };
    private static readonly int[] ExpectedGiants = { 35, 38, 88, 36, 39, 43, 336, 245, 233, 337, 236, 241, 338 };

    private static void PrepareDefence(Board board)
    {
        const int defenceHealth = 500000000;
        var player = board.GetComponentInChildren<Player>(true);
        if (player != null)
        {
            player.maxHealth = 50000000;
            player.currentHealth = 50000000;
        }
        var defenders = new List<Plant>();
        for (int row = 0; row < board.roadNum; row++)
        {
            for (int col = 1; col <= 8; col++)
            {
                if (!Lawnf.Get1x1Plants(col, row).Any(p => p != null))
                {
                    var instance = board.createPlant.SetPlant(col, row, (int)PlantType.ElectricOnion);
                    Require(instance != null && instance.TryGetComponent<Prismflower>(out _),
                        $"E29 actual electric onion occupies defence tile ({col},{row}).");
                    defenders.Add(instance.GetComponent<Prismflower>());
                }

                var shellObj = board.createPlant.SetPlant(col, row, (int)PlantType.CaltropPumpkin, isFreeSet: true);
                Require(shellObj != null && shellObj.TryGetComponent<Plant>(out _)
                    && TypeMgr.IsPumpkin((int)PlantType.CaltropPumpkin) && TypeMgr.IsCaltrop((int)PlantType.CaltropPumpkin),
                    $"E29 actual caltrop pumpkin protects defence tile ({col},{row}).");
                defenders.Add(shellObj.GetComponent<Plant>());
            }
        }

        // Apply the live roster defaults before overriding the fixture's stats.
        Port41ContentBootstrap.PatchLiveBoardPlants();
        foreach (var plant in defenders)
        {
            plant.thePlantMaxHealth = defenceHealth;
            plant.thePlantHealth = defenceHealth;
            if (plant is Prismflower defender)
            {
                defender.thePlantAttackInterval = 0.05f;
                defender.AddSpeed(7f);
                defender.ModifyDamage(PlantDamageAdder.Shooting, 800f, add: true);
            }
        }
    }

    private static IEnumerator PlayAllWaves(Board board, Action<string> capture)
    {
        var scheduled = new List<int>();
        var completedSpawns = new List<int>();
        var spawnTypes = new HashSet<int>();
        int deaths = 0;
        int spawned = 0;
        Action onWave = () => scheduled.Add(board.theWave);
        Action onSpawnOver = () => completedSpawns.Add(board.theWave);
        Action<object> onSpawn = obj =>
        {
            if (obj is Zombie zombie && zombie.board == board && !zombie.isMindControlled)
            {
                spawned++;
                spawnTypes.Add(zombie.theZombieType);
            }
        };
        Action<object> onDeath = obj =>
        {
            if (obj is Zombie zombie && zombie.board == board && !zombie.isMindControlled) deaths++;
        };
        EventManager.AddListener(GameEvent.BoardWaveAdd, onWave, board);
        EventManager.AddListener(GameEvent.SpawnOver, onSpawnOver, board);
        EventManager.AddListener_obj(GameEvent.OnZombieSpawn, onSpawn, board);
        EventManager.AddListener_obj(GameEvent.ZombieDeath, onDeath, board);
        try
        {
            int lastWaveRequested = -1;
            var frames = new HashSet<int>();
            float expires = Time.realtimeSinceStartup + 180f;
            while (board.GetComponentInChildren<PrizeMgr>() == null)
            {
                if (!(Board.Instance == board && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame
                    && Time.realtimeSinceStartup < expires))
                {
                    var aliveSummary = board != null
                        ? string.Join(",", Lawnf.GetAllZombies(board).Where(z => z != null && z.theStatus != 1).Take(8)
                            .Select(z => $"{z.theZombieType}@{z.transform.position.x:F1}"))
                        : "no-board";
                    var player = board != null ? board.GetComponentInChildren<Player>(true) : null;
                    Require(false,
                        $"E29 the active level failed to finish through normal combat (wave {board.theWave}, {spawned} spawns, {deaths} deaths, sameBoard={Board.Instance == board}, status={GameAPP.theGameStatus}, timeLeft={expires - Time.realtimeSinceStartup:F1}, scale={Time.timeScale:F2}, playerHp={(player != null ? player.currentHealth : -1)}, alive=[{aliveSummary}]).");
                }

                int wave = board.theWave;
                if ((wave == 1 || wave == 50 || wave == 100) && frames.Add(wave))
                    capture(wave == 1 ? "r26-god-shooting-early" : wave == 50 ? "r26-god-shooting-mid" : "r26-god-shooting-final");

                if (wave < board.theMaxWave && board.theCurrentNumOfZombieUncontroled == 0 && lastWaveRequested != wave)
                {
                    lastWaveRequested = wave;
                    board.newZombieWaveCountDown = -.01f;
                }
                yield return null;
            }

            Require(scheduled.SequenceEqual(Enumerable.Range(1, 100)) && completedSpawns.SequenceEqual(scheduled),
                $"E29 all 100 consecutive waves pass both scheduler events ({scheduled.Count}/{completedSpawns.Count}).");
            Require(frames.Count == 3 && spawned >= 100 && deaths >= 100
                && spawnTypes.Overlaps(ExpectedVehicles) && spawnTypes.Overlaps(ExpectedGiants),
                $"E29 real spawns and deaths cover the early, middle and final roster with vehicles and giants ({spawned}/{deaths}).");
        }
        finally
        {
            EventManager.RemoveListener(GameEvent.BoardWaveAdd, onWave);
            EventManager.RemoveListener(GameEvent.SpawnOver, onSpawnOver);
            EventManager.RemoveListener(GameEvent.OnZombieSpawn, onSpawn);
            EventManager.RemoveListener(GameEvent.ZombieDeath, onDeath);
        }
    }
}
