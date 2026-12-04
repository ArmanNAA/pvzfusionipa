using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

public static class Port41Round6CombatTests
{
    private sealed class Fixture : IDisposable
    {
        private readonly GameObject root = new GameObject("E10 combat");
        private readonly Board oldBoard = Board.Instance;
        private readonly GameObject oldBoardObject = GameAPP.board;
        private readonly GameObject oldCanvasUp = GameAPP.canvasUp;
        private readonly Mouse oldMouse = Mouse.Instance;
        private readonly CreateZombie oldZombieFactory = CreateZombie.Instance;
        private readonly CreateBullet oldBulletFactory = CreateBullet.Instance;
        private readonly CreatePlant oldPlantFactory = CreatePlant.Instance;
        private readonly CreateCoin oldCoinFactory = CreateCoin.Instance;
        private readonly List<SoundCtrl> oldSounds = GameAPP.sound;
        private readonly UnityEngine.Random.State oldRandom = UnityEngine.Random.state;
        private readonly int oldDifficulty = GameAPP.difficulty;
        private readonly int oldStatus = GameAPP.theGameStatus;
        private readonly int oldBoardType = GameAPP.theBoardType;
        private readonly int oldBoardLevel = GameAPP.theBoardLevel;
        private readonly SimulationMode2D oldSimulation = Physics2D.simulationMode;
        public readonly Board board;

        public Fixture()
        {
            var boardObject = new GameObject("Board state");
            boardObject.transform.SetParent(root.transform, false);
            GameAPP.board = boardObject;
            if (Application.isPlaying)
            {
                var tutorialParent = new GameObject("Dormant tutorial parent");
                tutorialParent.transform.SetParent(root.transform, false);
                tutorialParent.SetActive(false);
                GameAPP.canvasUp = tutorialParent;
                GameAPP.theBoardType = 0;
                GameAPP.theBoardLevel = 1;
                board = boardObject.AddComponent<Board>();
                // The factories need a live board for Awake and walk animation. Hold ambient waves idle.
                board.enabled = false;
                Mouse.Instance.enabled = false;
                Physics2D.simulationMode = SimulationMode2D.Script;
            }
            else
            {
                boardObject.SetActive(false);
                board = boardObject.AddComponent<Board>();
                Board.Instance = board;
                Mouse.Instance = boardObject.AddComponent<Mouse>();
                board.createZombie = CreateZombie.Instance = boardObject.AddComponent<CreateZombie>();
                CreateBullet.Instance = root.AddComponent<CreateBullet>();
            }
            board.droppedAwardOrOver = true;
            GameAPP.sound = new List<SoundCtrl>();
            GameAPP.difficulty = 2;
            GameAPP.theGameStatus = 0;
        }

        public T Place<T>(int id, int row, int column, int slot) where T : Plant
        {
            GameObject prefab = GameAPP.plantPrefab[id];
            Require(prefab != null, $"Missing real plant {id}.");
            var pos = new Vector3(Mouse.Instance.GetBoxXFromColumn(column), Mouse.Instance.GetBoxYFromRow(row), 0f);
            var plant = Object.Instantiate(prefab, pos, Quaternion.identity, root.transform).GetComponent<T>();
            Require(plant != null && plant.transform.Find("Shadow") != null, $"Invalid real plant {id}.");
            plant.shadow = plant.transform.Find("Shadow").gameObject;
            plant.board = board;
            plant.thePlantType = id;
            plant.thePlantRow = row;
            plant.thePlantColumn = column;
            board.plantArray[slot] = plant.gameObject;
            return plant;
        }

        public T Spawn<T>(int id, int row, float x) where T : Zombie
        {
            return Activate<T>(board.createZombie.SetZombie(0, row, id, x), id);
        }

        public T Activate<T>(GameObject unit, int id) where T : Zombie
        {
            Require(unit != null && unit.TryGetComponent<T>(out _) && board.zombieArray.Contains(unit),
                $"E10 factory did not register real zombie {id}.");
            unit.transform.SetParent(root.transform, true);
            return unit.GetComponent<T>();
        }

        public void Dispose()
        {
            foreach (var sound in GameAPP.sound.ToArray())
                if (sound != null) Object.DestroyImmediate(sound.gameObject);
            Object.DestroyImmediate(root);
            Physics2D.simulationMode = oldSimulation;
            Board.Instance = oldBoard;
            GameAPP.board = oldBoardObject;
            GameAPP.canvasUp = oldCanvasUp;
            Mouse.Instance = oldMouse;
            CreateZombie.Instance = oldZombieFactory;
            CreateBullet.Instance = oldBulletFactory;
            CreatePlant.Instance = oldPlantFactory;
            CreateCoin.Instance = oldCoinFactory;
            GameAPP.sound = oldSounds;
            GameAPP.difficulty = oldDifficulty;
            GameAPP.theGameStatus = oldStatus;
            GameAPP.theBoardType = oldBoardType;
            GameAPP.theBoardLevel = oldBoardLevel;
            UnityEngine.Random.state = oldRandom;
        }
    }

    public static void Run()
    {
        Require(GameAPP.zombiePrefab[31].GetComponent<CatapultZombie>() != null
            && GameAPP.zombiePrefab[35].GetComponent<Gargantuar>() != null
            && GameAPP.zombiePrefab[37].GetComponent<ImpZombie>() != null
            && GameAPP.zombiePrefab[45].GetComponent<BungiZombie>() != null
            && GameAPP.bulletPrefab[58].GetComponent<Bullet_basketball>() != null,
            "E10 real combat prefabs must use their registered runtime components.");
        var oldWaves = InitZombieList.zombieList;
        try
        {
            using var f = new Fixture();
            var target = f.Place<Plant>(3, 0, 2, 0);
            f.board.roadNum = 1;
            f.board.theWave = 1;
            f.board.theMaxWave = 10;
            f.board.newZombieWaveCountDown = -1;
            InitZombieList.zombieList = new int[2, 3] { { -1, -1, -1 }, { -1, -1, 45 } };
            typeof(Board).GetMethod("NewZombieUpdate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(f.board, null);
            Require(f.board.theWave == 2 && f.board.zombieArray.Count == 1, "E10 scheduled wave did not spawn one zombie.");
            var bungi = f.board.zombieArray[0].GetComponent<BungiZombie>();
            Require(bungi != null && bungi.theZombieRow == 0
                && Vector2.Distance(bungi.transform.position, target.transform.position) < .01f,
                "E10 scheduled Bungi must descend on an occupied cell in the chosen lane.");
            Require(Mathf.Abs(bungi.shadow.transform.position.y - Mouse.Instance.GetBoxYFromRow(0) - .1f) < .01f,
                "E10 guided spawn must retain the ground shadow position.");
        }
        finally
        {
            InitZombieList.zombieList = oldWaves;
        }
        Debug.Log("[E10 COMBAT EDIT PASS] Real combat prefabs and occupied-cell Bungi landing through the scheduled wave.");
    }

    public static IEnumerator RunLive()
    {
        var failures = new List<Exception>();
        var scenarios = new (string label, IEnumerator test)[]
        {
            ("Uncovered basketball", Basketball(0)),
            ("Umbrellaleaf basketball", Basketball(30)),
            ("Corn umbrella basketball", Basketball(1115)),
            ("Catapult tires", Puncture()),
            ("Uncovered Bungi", BungiDrop(0)),
            ("Upper diagonal umbrella", BungiDrop(-1)),
            ("Lower diagonal umbrella", BungiDrop(1)),
            ("Gargantuar and Imp", GargantuarSmashAndThrow()),
        };
        foreach (var (label, test) in scenarios)
        {
            try
            {
                while (true)
                {
                    try
                    {
                        if (!test.MoveNext())
                        {
                            Debug.Log($"[E10 COMBAT SCENARIO PASS] {label}");
                            break;
                        }
                    }
                    catch (Exception error)
                    {
                        Debug.LogWarning($"E10 combat scenario '{label}' failed: {error.Message}");
                        failures.Add(new InvalidOperationException($"{label}: {error.Message}", error));
                        break;
                    }
                    yield return test.Current;
                }
            }
            finally
            {
                (test as IDisposable)?.Dispose();
            }
        }
        if (failures.Count != 0) throw new AggregateException("E10 combat scenarios failed.", failures);
        Debug.Log("[E10 COMBAT LIVE PASS] Real basketball fired at rear plant, both umbrellas intercepted, Catapult punctured, Bungi blocked on upper and lower diagonals, Gargantuar crushed, damaged spikes, and threw Imp.");
    }

    private static IEnumerator Basketball(int umbrellaType)
    {
        using var f = new Fixture();
        const int row = 2;
        var rear = f.Place<Plant>(3, row, 1, 0);
        var front = f.Place<Plant>(3, row, 4, 1);
        var umbrella = umbrellaType == 0 ? null : f.Place<Umbrellaleaf>(umbrellaType, row - 1, 4, 2);
        var catapult = f.Spawn<CatapultZombie>(31, row, 6.8f);
        SetTimer(catapult, "_shootCooldown", 0f);
        int health = rear.thePlantHealth;
        float deadline = Time.realtimeSinceStartup + 5f;
        Bullet_basketball shot = null;
        while (Time.realtimeSinceStartup < deadline && shot == null)
        {
            yield return null;
            shot = f.board.bulletArray.Find(b => b is Bullet_basketball && b != null) as Bullet_basketball;
        }
        Require(shot != null && shot.isZombieBullet && shot.theBulletType == 58 && shot.theBulletRow == row
            && shot.theBulletDamage == 60, "E10 Catapult must fire the registered hostile basketball into its lane.");
        Vector2 toRear = rear.transform.position - shot.transform.position;
        var mover = shot.GetComponent<Port41DirectionalBulletMover>();
        Require(mover != null && Vector2.Dot(mover.direction.normalized, toRear.normalized) > .999f,
            $"E10 catapult must aim past the front plant and toward the rear plant (shot {mover?.direction}, rear {toRear}).");
        front.gameObject.SetActive(false);
        f.board.plantArray[1] = null;
        float startX = shot.transform.position.x;
        bool advancedLeft = false;
        while (shot != null && Time.realtimeSinceStartup < deadline)
        {
            advancedLeft |= shot.transform.position.x < startX - .3f;
            StepPhysics();
            yield return null;
        }
        Require(shot == null && advancedLeft, "E10 basketball must travel and retire.");
        if (umbrellaType == 0)
            Require(rear.thePlantHealth == health - 60, "E10 uncovered target must take basketball damage.");
        else
            Require(ReferenceEquals(umbrella.bullet, shot) && rear.thePlantHealth == health,
                $"E10 umbrella {umbrellaType} must intercept the live basketball and protect the rear plant.");
    }

    private static IEnumerator Puncture()
    {
        using var f = new Fixture();
        var spike = f.Place<Caltrop>(17, 0, 4, 0);
        var rock = f.Place<SpikeRock>(1060, 3, 4, 1);
        var first = f.Spawn<CatapultZombie>(31, 0, spike.shadow.transform.position.x);
        var second = f.Spawn<CatapultZombie>(31, 3, rock.shadow.transform.position.x);
        int rockHealth = rock.thePlantHealth;
        spike.thePlantAttackCountDown = rock.thePlantAttackCountDown = 0;
        var spikeAnimator = spike.GetComponent<Animator>();
        var rockAnimator = rock.GetComponent<Animator>();
        spikeAnimator.Update(0);
        rockAnimator.Update(0);
        StepPhysics();
        for (int frame = 0; frame < 55 && (first.theStatus != 1 || second.theStatus != 1); frame++)
        {
            spikeAnimator.Update(.02f);
            rockAnimator.Update(.02f);
        }
        Require(first.theStatus == 1 && second.theStatus == 1 && f.board.theCurrentNumOfZombieUncontroled == 0,
            "E10 both spike types must dispatch tire puncture to real CatapultZombie and retire both vehicles.");
        Require(f.board.plantArray[0] == null && rock.thePlantHealth == rockHealth - 50 && f.board.plantArray[1] == rock.gameObject,
            "E10 ordinary spike is used up and SpikeRock pays exactly 50 health.");
        yield return null;
        Require(first == null && second == null && spike == null && rock != null,
            "E10 punctured Catapults and used spike must be removed at frame end.");
    }

    private static IEnumerator BungiDrop(int umbrellaRowOffset)
    {
        using var f = new Fixture();
        const int row = 2;
        var target = f.Place<Plant>(3, row, 3, 0);
        var umbrella = umbrellaRowOffset == 0 ? null : f.Place<Umbrellaleaf>(30, row + umbrellaRowOffset, 4, 1);
        var spawn = typeof(Board).GetMethod("SpawnWaveZombie", BindingFlags.Instance | BindingFlags.NonPublic);
        var bungi = f.Activate<BungiZombie>((GameObject)spawn.Invoke(f.board, new object[] { 45, row }), 45);
        Require(bungi.theStatus == 7 && f.board.plantArray[0] == target.gameObject, "E10 Bungi begins airborne over its target.");
        SetTimer(bungi, "_descendTimer", 0f);
        yield return null;
        yield return null;
        Require(bungi == null, "E10 Bungi descent must resolve and retire.");
        if (umbrellaRowOffset == 0)
            Require(target == null && f.board.plantArray[0] == null, "E10 uncovered target should be taken.");
        else
            Require(target != null && umbrella.blocking && f.board.plantArray[0] == target.gameObject,
                $"E10 diagonal umbrella at row offset {umbrellaRowOffset} must block Bungi and save the target.");
    }

    private static IEnumerator GargantuarSmashAndThrow()
    {
        using var f = new Fixture();
        var nut = f.Place<Plant>(3, 0, 6, 0);
        GameObject nutGo = nut.gameObject;
        GameObject nutShadow = nut.shadow.gameObject;
        var spikes = f.Place<SpikeRock>(1060, 2, 6, 1);
        var giant = f.Spawn<Gargantuar>(35, 0, nut.shadow.transform.position.x + 1f);
        var other = f.Spawn<Gargantuar>(35, 2, spikes.shadow.transform.position.x + 1f);
        int spikeHealth = spikes.thePlantHealth;
        Vector3 originalScale = nutGo.transform.localScale;
        float smashDeadline = Time.realtimeSinceStartup + 4f;
        while ((f.board.plantArray[0] != null || spikes.thePlantHealth == spikeHealth) && Time.realtimeSinceStartup < smashDeadline)
        {
            StepPhysics();
            yield return null;
        }
        Require(f.board.plantArray[0] == null && nutGo != null && !nutShadow.activeSelf
            && Mathf.Approximately(nutGo.transform.localScale.y, originalScale.y * .3f)
            && Mathf.Approximately(nutGo.transform.localScale.z, originalScale.z),
            "E10 real Gargantuar collision must crush the ordinary plant.");
        Require(spikes.thePlantHealth == spikeHealth - 50 && f.board.plantArray[1] == spikes.gameObject,
            "E10 real spike collision must apply 50 damage without crushing the spike.");
        giant.GetComponent<Rigidbody2D>().simulated = false;
        other.GetComponent<Rigidbody2D>().simulated = false;
        giant.theHealth = giant.theMaxHealth * .5f;
        yield return null;
        Require(f.board.zombieArray.Count == 2, "E10 Gargantuar must keep Imp at half health.");
        giant.TakeDamage(4, 1);
        float deadline = Time.realtimeSinceStartup + 8f;
        while (f.board.zombieArray.Count == 2 && Time.realtimeSinceStartup < deadline)
            yield return null;
        Require(f.board.zombieArray.Count == 3 && f.board.zombieArray[2].TryGetComponent<ImpZombie>(out _),
            $"E10 actual throw must spawn one Imp below half health. Status {giant.theStatus}, "
            + $"animator state {giant.anim.GetCurrentAnimatorStateInfo(0).shortNameHash}, x {giant.transform.position.x:F2}, "
            + $"health {giant.theHealth}/{giant.theMaxHealth}, tracked zombies {f.board.zombieArray.Count}.");
        var imp = f.board.zombieArray[2].GetComponent<ImpZombie>();
        Require(imp.theZombieType == 37 && imp.theZombieRow == giant.theZombieRow && imp.shadow.transform.position.x < giant.transform.position.x,
            "E10 Imp must land ahead of the giant in the same row.");
    }

    private static void StepPhysics()
    {
        Physics2D.SyncTransforms();
        Require(Physics2D.Simulate(.02f), "E10 physics did not advance.");
    }

    private static void SetTimer(Zombie zombie, string name, float value)
    {
        zombie.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(zombie, value);
    }
}
