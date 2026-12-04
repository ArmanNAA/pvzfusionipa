using System;
using System.Collections;
using System.IO;
using System.Linq;
using GameLevel;
using UnityEngine;
using UnityEngine.Tilemaps;
using static Port41EngineeringTests;
using static Port41Round23FullParityTests;
using Object = UnityEngine.Object;

public static class Port41Round24SurrogatePlayTests
{
    private static string ScreenshotDirectory => Environment.GetEnvironmentVariable("PORT41_E27_CAPTURE_ROOT")
        ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../Codex_Runs/R24_Screenshots"));

    public static void Run()
    {
        var bigGarden = Resources.Load<GameObject>("garden/biggarden/GardenPrefab");
        var garden = bigGarden != null ? bigGarden.GetComponentInChildren<Garden>(true) : null;
        Require(garden != null && garden.tilemap != null && garden.freeBox != null && garden.player != null,
            "E27 uses the authored Big Garden ground, plot mask and player.");
        var usedTiles = new TileBase[garden.tilemap.GetUsedTilesCount()];
        garden.tilemap.GetUsedTilesNonAlloc(usedTiles);
        foreach (TileBase tile in usedTiles)
        {
            if (!(tile is RuleTile rule)) continue;
            Require(rule.m_DefaultSprite != null || rule.m_TilingRules.Any(entry =>
                entry.m_Sprites != null && entry.m_Sprites.Any(sprite => sprite != null)),
                $"E27 {tile.name} references a real tile sprite.");
        }
        Require(Resources.Load<GameObject>("fruitninja/NinjaManager")?.GetComponent<FruitNinjaManager>() != null
            && Resources.Load<GameObject>("fruitninja/Melon")?.GetComponent<FruitObject>() != null,
            "E27 the first Fruit Ninja wave uses the actual launcher and a sliceable melon.");
        var evolution = PlantEvolution.PlantEvolutionConfigLoader.LoadConfig();
        var routes = evolution.plants.SelectMany(entry => entry.value.routes).ToArray();
        var talentAsset = Resources.Load<TextAsset>("talent/TalentData");
        var talents = talentAsset != null ? JsonUtility.FromJson<TalentDatas>(talentAsset.text)?.talentDatas : null;
        Require(evolution.plants.Count == 14 && routes.Length == 27 && routes.Sum(route => route.stages.Count) == 100
            && talents?.Count == 47, "E27 progression uses all 14 plants, 27 routes, 100 stages, and 47 talents.");
        Port41Round24PersistenceTests.Run();
        Port41Round24RogueTreasureTests.Run();
        Debug.Log("[E27 PASS] Authored scene, garden, arcade and mode persistence entry contracts verified.");
    }

    public static IEnumerator RunLive() =>
        Port41Round22ModeTests.Flatten(RunGallery(24, ScreenshotDirectory, RunCampaign));

    private static IEnumerator RunCampaign(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        IEnumerator Steps(IEnumerator run) => Port41Round22ModeTests.Flatten(run);
        yield return Port41Round4PlayRunner.RunSuites(24,
            ("Adventure touch, sun, pause and settlement", Steps(Adventure(camera, input, capture))),
            ("Bejeweled playable opening and match score", Steps(Bejeweled(camera, input, capture))),
            ("Fruit Ninja opening wave and score", Steps(FruitNinja(camera, input, capture))),
            ("Garden framing and recipe inventory", Steps(Gardens(camera, input, capture))),
            ("Arcade, AutoChess and gameplay hook regression", Steps(ArcadeRegression(camera, capture))),
            ("Scary Pot and Night conveyor", Steps(Port41Round24ExtraArcadeTests.RunLive(camera, input, capture))),
            ("Survival, IZ and Custom EventNodes", Steps(Port41Round24PersistenceTests.RunLive(camera, input, capture))),
            ("Travel and Treasure progression", Steps(Port41Round24RogueTreasureTests.RunLive(camera, input, capture))));
    }

    private static IEnumerator Adventure(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        yield return EnterBattle(LevelType.Advanture, 1, camera, input);
        var board = Board.Instance;
        Require(board != null && GameAPP.theBoardLevel == 1 && board.roadNum == 5 && !board.isNight, "E27 opens the real Day adventure.");
        var hint = InGameText.Instance;
        Require(hint != null, "E27 uses the authored tutorial hint.");
        hint.EnableText("试试把豌豆种到向日葵上面", 7f);
        UIMgr.EnterPauseMenu(0);
        var pause = PauseMenu.Instance;
        Require(pause != null && !hint.GetComponent<TMPro.TMP_Text>().enabled && Time.timeScale == 0f,
            "E27 tutorial is suppressed synchronously when the real pause opens.");
        yield return null;
        capture("r24-pause-with-tutorial");
        pause.PopMenu();
        yield return null;
        Require(Time.timeScale > 0f && GameAPP.theGameStatus == 0, "E27 resume returns to active battle.");

        bool previousAutoCollect = GameAPP.autoCollect;
        GameAPP.autoCollect = false;
        try
        {
            var sun = CreateCoin.Instance.SetCoin(3, 2, 0, 0).GetComponent<Coin>();
            yield return null;
            int before = board.theSun;
            yield return Touch(input, camera.WorldToScreenPoint(sun.transform.position));
            Require(sun == null || sun.theMoveType == 1, "E27 tapping the actual dropped sun starts collection.");
            yield return WaitFor(() => board.theSun >= before + 25, "the collected sun reaches the HUD");
        }
        finally { GameAPP.autoCollect = previousAutoCollect; }

        var hud = InGameUIMgr.Instance;
        var seed = hud.cardOnBank.Where(entry => entry != null)
            .Select(entry => entry.GetComponent<CardUI>()).FirstOrDefault(card => card != null && card.theSeedType == 0);
        Require(seed != null && board.theSun >= seed.theSeedCost, "E27 the live SeedBank holds an affordable Peashooter.");
        yield return Tap(input, camera, seed.GetComponent<UnityEngine.UI.Graphic>());
        yield return Touch(input, CellPoint(camera, 3, 3));
        var plant = Lawnf.GetAllPlants(board).SingleOrDefault(actor => actor.thePlantColumn == 3 && actor.thePlantRow == 3);
        Require(plant != null && plant.thePlantType == 0, "E27 a live seed tap and lawn tap create the Peashooter.");
        var enemy = board.createZombie.SetZombie(0, 3, 0)?.GetComponent<Zombie>();
        Require(enemy != null, "E27 the planted row receives an authored zombie.");
        yield return WaitFor(() => board.bulletArray.Any(bullet => bullet != null && bullet.theBulletDamage > 0),
            "the touch-planted Peashooter fires");
        capture("r24-adventure-touch-battle");

        var sunflower = hud.CreateAndAddCard(1, quick: true);
        Require(sunflower != null && MixData.data[0, 1] == 1000, "E27 the authored Sunflower packet can fuse with the shooter.");
        yield return null;
        yield return Tap(input, camera, sunflower.GetComponent<UnityEngine.UI.Graphic>());
        yield return Touch(input, CellPoint(camera, 3, 3));
        Require(Lawnf.GetAllPlants(board).Any(actor => actor.thePlantColumn == 3 && actor.thePlantRow == 3
            && actor.thePlantType == 1000), "E27 the live second packet performs the normal fusion on the occupied square.");

        var mower = board.GetComponentsInChildren<Mower>().FirstOrDefault(actor => actor.theMowerRow == 3);
        Require(mower != null, "E27 the actual adventure row owns its mower.");
        enemy.transform.position = mower.transform.position + Vector3.right * .15f;
        Physics2D.SyncTransforms();
        yield return WaitFor(() => mower != null && mower.IsMoving, "the approaching zombie trips the player mower");

        // Advance the wave clock, letting the real spawner and zombie-death paths award the trophy.
        yield return WaitFor(() => board.theMaxWave > 0, "advancing the campaign has a configured wave count");
        board.theWave = board.theMaxWave - 1;
        board.newZombieWaveCountDown = -1f;
        yield return WaitFor(() => board.theWave == board.theMaxWave, "the final authored wave spawns");
        yield return null;
        foreach (var zombie in Lawnf.GetAllZombies(board))
            if (zombie != null && zombie.theStatus != 1) zombie.Die(1);
        yield return WaitFor(() => board.GetComponentInChildren<PrizeMgr>() != null, "the final wave produces its trophy");
        var award = board.GetComponentInChildren<PrizeMgr>();
        yield return Touch(input, camera.WorldToScreenPoint(award.transform.position));
        Require(GameAPP.advLevelCompleted[1], "E27 trophy touch commits Adventure 1 to the isolated player profile.");
        Debug.Log("[E27 ADVENTURE ACTIONS PASS] Touch sun collection, planting, firing, fusion, mower impact, and trophy save.");
        yield return ReturnToTitle();
    }

    private static IEnumerator Bejeweled(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        var title = Object.FindObjectOfType<MainMenu>();
        Require(M16ModeMenuEntry.TryLaunch(title, M16ModeMenuEntry.Mode.Bejeweled, out var close, out var error),
            $"E27 the actual title opens Bejeweled: {error}");
        try
        {
            yield return null;
            yield return null;
            var board = Board.Instance;
            var manager = BejeweledManager.Instance;
            Require(board != null && manager != null, "E27 the full-board arcade launcher is active.");
            int columns = board.SceneLayout.Columns, rows = board.SceneLayout.Rows;
            int DistinctCells() => Lawnf.GetAllPlants(board).Select(actor => (actor.thePlantColumn, actor.thePlantRow)).Distinct().Count();
            Require(DistinctCells() == columns * rows, "E27 Bejeweled opens with every playable cell occupied.");

            var opening = new[]
            {
                (column: 0, row: 0, type: MixData.PlantType.WallNut),
                (column: 1, row: 0, type: MixData.PlantType.WallNut),
                (column: 2, row: 0, type: MixData.PlantType.FumeShroom),
                (column: 2, row: 1, type: MixData.PlantType.WallNut)
            };
            foreach (var tile in opening)
            {
                board.gridSystem.GetGrid(tile.column, tile.row).plants.Single().Die((int)DieReason.Hid);
                Require(board.createPlant.SetPlant(tile.column, tile.row, (int)tile.type, isFreeSet: true) != null,
                    $"E27 places the {tile.type} fixture at ({tile.column},{tile.row}).");
            }
            yield return null;
            capture("r24-bejeweled-opening");

            int balance = board.theSun;
            Vector2 from = CellPoint(camera, 2, 1), to = CellPoint(camera, 2, 0);
            input.Begin(from);
            yield return null;
            input.Move(to);
            yield return null;
            input.End(to);
            yield return null;
            input.Release();
            yield return WaitFor(() => manager.combo > 0
                && (board.theSun >= balance + 25
                    || Object.FindObjectsOfType<Coin>().Any(c => c != null && c.theCoinType == (int)ItemType.NormalSun)),
                "a real upward cell swipe completes the Wall-nut triple and spawns a sun reward");
            if (board.theSun < balance + 25)
            {
                var sunCoin = Object.FindObjectsOfType<Coin>().FirstOrDefault(c => c != null && c.theCoinType == (int)ItemType.NormalSun);
                if (sunCoin != null && !GameAPP.autoCollect && sunCoin.theMoveType != 1)
                    yield return Touch(input, camera.WorldToScreenPoint(sunCoin.transform.position));
                yield return WaitFor(() => board.theSun >= balance + 25, "the matched sun reward reaches the HUD");
            }
            yield return WaitFor(() => DistinctCells() == columns * rows, "matched cells refill");
            capture("r24-bejeweled-scored");
        }
        finally
        {
            input.Release();
            close();
        }
        yield return ReturnToTitle();
    }

    private static IEnumerator FruitNinja(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        var title = Object.FindObjectOfType<MainMenu>();
        Require(M16ModeMenuEntry.TryLaunch(title, M16ModeMenuEntry.Mode.Fruit, out var close, out var error),
            $"E27 the actual title opens Fruit Ninja: {error}");
        string slicedEffect = null;
        try
        {
            yield return null;
            yield return null;
            var session = M16ArcadeGestureSession.Current;
            var manager = FruitNinjaManager.Instance;
            Require(session != null && manager != null, "E27 Fruit Ninja owns a live mower board and launcher.");
            FruitObject melon = null;
            yield return WaitFor(() =>
            {
                melon = manager.GetComponentsInChildren<FruitObject>().FirstOrDefault(fruit =>
                    fruit != null && fruit.rb != null && fruit.rb.velocity.y > 0f
                    && fruit.GetComponentInChildren<SpriteRenderer>()?.sprite != null
                    && camera.WorldToViewportPoint(fruit.transform.position).x > .1f
                    && camera.WorldToViewportPoint(fruit.transform.position).x < .9f
                    && camera.WorldToViewportPoint(fruit.transform.position).y > .3f
                    && camera.WorldToViewportPoint(fruit.transform.position).y < .7f);
                return melon != null;
            }, "the ordinary spawn cadence launches a visible fruit into the playable view", 6f);
            // Measure one real swipe on this fruit without an unrelated miss or bomb changing the score.
            manager.enabled = false;
            foreach (var other in manager.GetComponentsInChildren<FruitObject>())
                if (other != melon) other.gameObject.SetActive(false);
            foreach (var bomb in manager.GetComponentsInChildren<FruitBomb>())
                bomb.gameObject.SetActive(false);
            int expectedScore = melon.scoreValue;
            slicedEffect = melon.slicedPrefab != null ? melon.slicedPrefab.name + "(Clone)" : null;
            capture("r24-fruit-ninja-opening");
            float balance = session.Lawn.thePoints;
            Vector2 point = (Vector2)camera.WorldToScreenPoint(melon.transform.position) - Vector2.right * 110f;
            input.Begin(point);
            int finger = input.GetTouch(0).fingerId;
            yield return null;
            Require(session.Fruit.TryGetStroke(finger, out _, out _), $"E27 fruit playfield receives touch at {point}.");
            double deadline = Time.realtimeSinceStartupAsDouble + .85;
            int sample = 0;
            while (melon != null && melon.gameObject.activeInHierarchy && Time.realtimeSinceStartupAsDouble < deadline)
            {
                Vector2 fruitCenter = camera.WorldToScreenPoint(melon.transform.position);
                point = fruitCenter + Vector2.right * (++sample % 3 == 0 ? -85f : sample % 3 == 1 ? 0f : 85f);
                input.Move(point);
                yield return null;
            }
            bool sliced = melon == null || !melon.gameObject.activeInHierarchy;
            Require(sliced && expectedScore > 0 && session.Lawn.thePoints == balance + expectedScore
                && (slicedEffect == null || manager.transform.Find(slicedEffect) != null),
                $"E27 a real swipe slices the moving opening fruit and scores; sliced={sliced}, score={session.Lawn.thePoints - balance}.");
            capture("r24-fruit-ninja-sliced");
            input.End(point);
            yield return null;
            input.Release();
            Require(session.Fruit.ActiveStrokeCount == 0, "E27 releasing the pointer clears the blade.");
        }
        finally
        {
            input.Release();
            close();
        }
        yield return ReturnToTitle();
        Require(slicedEffect == null || GameObject.Find(slicedEffect) == null,
            "E27 the opening fruit's slice effect does not escape the arcade tree.");
    }

    private static IEnumerator Gardens(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        Object.FindObjectOfType<MainMenu>().EnterNormalMenu("BigGardenUI");
        yield return WaitFor(() => GardenTouchSession.Current?.BigGarden != null, "Big Garden world loads");
        var garden = GardenTouchSession.Current.BigGarden;
        bool visibleLand = false;
        var inner = new Rect(.1f, .15f, .8f, .7f);
        foreach (var cell in garden.tilemap.cellBounds.allPositionsWithin)
        {
            if (garden.tilemap.GetSprite(cell) == null
                || !inner.Contains(camera.WorldToViewportPoint(garden.tilemap.GetCellCenterWorld(cell)))) continue;
            visibleLand = true;
            break;
        }
        Require(visibleLand && garden.tilemap.HasTile(garden.tilemap.WorldToCell(garden.player.transform.position)),
            "E27 Big Garden shows an authored grass tile and spawns its actor on the map.");
        capture("r24-big-garden-ground");
        yield return ReturnToTitle();

        Object.FindObjectOfType<MainMenu>().EnterNormalMenu("HoverGardenInterface");
        yield return WaitFor(() => Object.FindObjectOfType<HoverGardenInterface>()?.Owner?.Run != null,
            "Hover Garden owns its actual HUD and progress");
        var gardenUI = Object.FindObjectOfType<HoverGardenInterface>();
        var manager = gardenUI.Owner;
        var view = GardenTouchSession.Current;
        var ground = view.WorldRoot.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(renderer => renderer.name == "Hover garden ground");
        Require(ground != null && ground.sprite != null && ground.bounds.size.sqrMagnitude >= view.ViewCamera.WorldBounds.size.sqrMagnitude,
            "E27 the actual Hover Garden play window has a full-sized tiled backing.");
        int roll = manager.Run.productionRolls;
        var product = manager.ProducePlant(1, 0);
        Require(product != null && product.quality > 0 && manager.Run.productionRolls == roll + 1
            && manager.TryStorePlant(product), "E27 a real garden production roll yields an inventory card.");
        capture("r24-hover-garden-production");
        yield return ReturnToTitle();

        yield return EnterBattle(LevelType.Survival, 41, camera, input);
        var board = Board.Instance;
        manager = board != null ? board.GetComponent<HoverGardenManager>() : null;
        Require(manager != null && HoverGardenConfig.Instance != null, "E27 enters the registered Hover Garden defense board.");
        yield return WaitFor(() => manager.Run != null, "the defense mode restores its live run");
        int startWave = manager.Run.wave;
        manager.Run.elapsed = HoverGardenConfig.Instance.WaveTime(startWave);
        yield return WaitFor(() => manager.Run.wave > startWave && Lawnf.GetAllZombies(board).Count > 0,
            "the production timer advances the Hover Garden wave and spawns its actual enemies");
        capture("r24-hover-garden-wave");
        yield return ReturnToTitle();
    }

    private static IEnumerator ArcadeRegression(Camera camera, Action<string> capture)
    {
        yield return ReturnToTitle();
        yield return Port41Round22ArcadeTests.RunLive(camera, name => capture("r24-action-" + name));
    }

    private static IEnumerator Touch(Port41Round20TouchInput input, Vector2 point)
    {
        try
        {
            input.Begin(point);
            yield return null;
            input.End(point);
            yield return null;
        }
        finally { input.Release(); }
    }

    private static Vector2 CellPoint(Camera camera, int col, int row)
    {
        var board = Board.Instance;
        Require(board != null, "E27 requires the production board coordinate map.");
        Vector2 point = board.SceneLayout != null ? board.SceneLayout.VisualCellCenter(col, row)
            : new Vector2(board.GetComponent<Mouse>().GetBoxXFromColumn(col),
                3.7f - (row + .5f) * (board.roadNum == 6 ? 1.45f : 1.67f));
        return camera.WorldToScreenPoint(point);
    }
}
