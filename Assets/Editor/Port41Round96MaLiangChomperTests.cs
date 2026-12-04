using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GameLevel;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;
using Random = UnityEngine.Random;
using static Port41EngineeringTests;

// Execute RunEditMode with -quit, or RunPlayMode without -quit to span the domain reload.
public static class Port41Round96MaLiangChomperTests
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly PlantType[] Plants =
    {
        PlantType.Chomper, PlantType.PeaChomper, PlantType.CherryChomper, PlantType.SunChomper,
        PlantType.NutChomper, PlantType.PotatoChomper, PlantType.SuperChomper, PlantType.UltimateChomper,
        PlantType.GarlicUltimateChomper, PlantType.BigChomper, PlantType.UltimateBigChomper,
        PlantType.DoomChomper, PlantType.HypnoChomper, PlantType.IceChomper, PlantType.DeathChomper,
        PlantType.LanternChomper, PlantType.ChomperPumpkin, PlantType.ChomperSquash, PlantType.ChomperScaredy,
        PlantType.ChomperBlover, PlantType.FumeChomper, PlantType.PuffChomper, PlantType.SniperChomper,
        PlantType.SeaChomper, PlantType.Tower_cherryChomper
    };
    private static readonly int[] Boxes = { 105, 110, 215 };
    private const string LegacyCherry = "plants/_mixer/superchomper/SuperCherryChomperPrefab";

    public static void RunEditMode() => Run();

    public static void RunPlayMode() => Port41Round4PlayRunner.RunRound96();

    public static void Run()
    {
        var rng = Random.state;
        var cache = ZombieDataManager.zombieDataDic;
        var oldBoard = Board.Instance;
        var config = GameAPP.config;
        int oldType = GameAPP.theBoardType, oldLevel = GameAPP.theBoardLevel;
        var root = new GameObject("R96 edit fixture");
        root.SetActive(false);
        try
        {
            typeof(GameAPP).GetMethod("LoadResources", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            Port41ContentBootstrap.ForceRegisterInEditorOrTests();
            var board = root.AddComponent<Board>();
            Board.Instance = board;
            board.roadNum = 6;
            board.boardTag.isSuperRandom = true;
            for (int c = 0; c < board.boxType.GetLength(0); c++) board.boxType[c, 2] = (int)BoxType.Water;
            GameAPP.theBoardType = (int)LevelType.Challenge;
            GameAPP.theBoardLevel = (int)ChallengeLevel.MaLiang;
            GameAPP.config = new GameConfig();
            Require(!GameAPP.config.leaderInRandom && !GameAPP.config.levelZombieInRandom
                && !GameAPP.config.strongUltiZombieInRandom, "PC blind-box flags default to false.");
            CheckStatsAndOverrides();
            Random.InitState(19796);
            InitZombieList.InitZombie(GameAPP.theBoardType, GameAPP.theBoardLevel);
            CheckRoster();
            foreach (int id in Boxes)
            {
                var box = Object.Instantiate(GameAPP.zombiePrefab[id], root.transform).GetComponent<RandomZombie>();
                box.board = board;
                box.theZombieType = id;
                Sample(box, 0);
                Sample(box, 2);
                if (box is DiamondRandomZombie diamond) CheckDiamondOptions(diamond);
            }
            foreach (var type in Plants) CheckController(GameAPP.plantPrefab[(int)type]);
            CheckController(Resources.Load<GameObject>(LegacyCherry));
            Debug.Log("[R96 EDIT PASS] MaLiang roster, cache and level overrides, land/water blind-box pools and Chomper animation receivers.");
        }
        finally
        {
            Object.DestroyImmediate(root);
            Board.Instance = oldBoard;
            GameAPP.config = config;
            GameAPP.theBoardType = oldType;
            GameAPP.theBoardLevel = oldLevel;
            ZombieDataManager.zombieDataDic = cache;
            Random.state = rng;
        }
    }

    private static void CheckStatsAndOverrides()
    {
        ZombieDataManager.zombieDataDic = null;
        CheckStats();
        ZombieDataManager.zombieDataDic.Clear();
        CheckStats();

        var type = (ZombieType)215;
        var baseline = new ZombieDataManager.ZombieData(ZombieDataManager.GetZombieData(type));
        Require(baseline.theMaxHealth == 20000 && baseline.theFirstArmorMaxHealth == 1100, "Diamond carrier stats.");
        Require(LevelManager.TryGetLevelData(out var level), "Challenge 197 is available.");
        var previous = level.ZombieDatas;
        try
        {
            level.ZombieDatas = new List<ZombieData> { new ZombieData { theZombieType = type, theAttackDamage = 99, theMaxHealth = 4321 } };
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1) ZombieDataManager.LoadData();
                var merged = ZombieDataManager.GetZombieData(type);
                Require(merged.theMaxHealth == 4321 && merged.theAttackDamage == 99
                    && merged.theFirstArmorMaxHealth == baseline.theFirstArmorMaxHealth
                    && merged.theSecondArmorMaxHealth == baseline.theSecondArmorMaxHealth && merged.cost == baseline.cost
                    && merged.cd == baseline.cd && merged.armor == baseline.armor, "Level overrides retain base armor, cost and cooldown.");
                CheckStats();
            }
        }
        finally { level.ZombieDatas = previous; }
        var restored = ZombieDataManager.GetZombieData(type);
        Require(restored.theMaxHealth == baseline.theMaxHealth && restored.theAttackDamage == baseline.theAttackDamage,
            "A level override must not leak through the base cache.");
    }

    private static void CheckStats()
    {
        for (int i = 0; i < Boxes.Length; i++)
        {
            var type = (ZombieType)Boxes[i];
            var data = ZombieDataManager.GetZombieData(type);
            Require(data != null && data.summonLevel == (i == 2 ? 5 : 4)
                && InitZombieList.GetPoint(type) == data.summonLevel && data.summonWeight == 4000 - i * 1000,
                $"Incorrect summon data for {type}.");
        }
    }

    private static void CheckRoster()
    {
        CheckStats();
        Require(InitZombieList.theMaxWave == 40, "MaLiang lasts 40 waves.");
        var seen = new HashSet<int>();
        for (int wave = 1; wave <= 40; wave++)
        {
            int count = 0;
            for (int slot = 0; slot < InitZombieList.zombieList.GetLength(0); slot++)
            {
                int id = InitZombieList.zombieList[slot, wave];
                if (id < 0) continue;
                Require(Boxes.Contains(id) || (id == 1 && wave % 10 == 0), $"Unexpected MaLiang roster ID {id} at wave {wave}.");
                Require(id != 215 || wave >= 12, $"Diamond box leaked into wave {wave}.");
                seen.Add(id);
                count++;
            }
            Require(count > 0, $"Empty MaLiang wave {wave}.");
        }
        Require(Boxes.All(seen.Contains), "All three blind boxes appear by the final wave.");
    }

    private static void Sample(RandomZombie box, int row)
    {
        box.theZombieRow = row;
        bool water = box.board.GetBoxType(box.Column, row) == BoxType.Water;
        var roll = typeof(RandomZombie).GetMethod("RollReplacementType", Hidden);
        Require(roll != null, "Blind boxes expose their production roll method.");
        foreach (bool friendly in new[] { false, true })
        {
            box.isMindControlled = friendly;
            var seen = new HashSet<int>();
            for (int i = 0; i < 100; i++)
            {
                int id = (int)roll.Invoke(box, null);
                var type = (ZombieType)id;
                Require(id >= 0 && GameAPP.zombiePrefab[id] != null && !TypeMgr.BannedInRandomZombies(type)
                    && TypeMgr.WaterZombie(type) == water && (!friendly || !TypeMgr.UselessHypnoZombie(type)),
                    $"Box {box.theZombieType} rolled invalid {type} (water={water}, hypno={friendly}).");
                if (box is DiamondRandomZombie)
                    Require(TypeMgr.UltimateZombie(type) && !TypeMgr.IsLeaderZombie(id) && !TypeMgr.UltiZombie_level(type)
                        && Array.IndexOf(new[] { 241, 242, 245, 246, 252, 254, 257 }, id) < 0, $"Default diamond gates admitted {id}.");
                else Require(!TypeMgr.UltimateZombie(type), $"Regular box rolled Ultimate {type}.");
                seen.Add(id);
            }
            Require(seen.Count >= (water ? 2 : 8), $"Narrow {box.theZombieType} pool ({seen.Count} on {(water ? "water" : "land")}).");
            if (!water && box is not DiamondRandomZombie && !friendly)
                Require(seen.Any(id => TypeMgr.EliteZombie((ZombieType)id)) && seen.Any(id => id < 100),
                    "Gold and regular boxes admit both standard and elite zombies.");
        }
        box.isMindControlled = false;
    }

    private static void CheckDiamondOptions(DiamondRandomZombie box)
    {
        // Test each eligibility gate independently. Some rare categories share more than one gate.
        var eligible = typeof(DiamondRandomZombie).GetMethod("CanRoll", Hidden);
        var flags = GameAPP.config;
        var gated = new HashSet<int> { 241, 242, 245, 246, 252, 254, 257 };
        var ids = GameAPP.zombiePrefab.GetRegisteredIds();
        foreach (bool enableLevel in new[] { false, true })
        foreach (bool enableStrong in new[] { false, true })
        {
            flags.levelZombieInRandom = enableLevel;
            flags.strongUltiZombieInRandom = enableStrong;
            foreach (int id in ids)
            {
                var type = (ZombieType)id;
                if (TypeMgr.IsLeaderZombie(id)) continue;
                bool expected = TypeMgr.UltimateZombie(type) && !TypeMgr.BannedInRandomZombies(type) && (enableStrong || !gated.Contains(id))
                    && (enableLevel || !TypeMgr.UltiZombie_level(type));
                Require((bool)eligible.Invoke(box, new object[] { id }) == expected, $"Diamond option gates for {id}.");
            }
        }
        int leader = ids.First(id => TypeMgr.UltimateZombie((ZombieType)id) && TypeMgr.IsLeaderZombie(id));
        bool LeaderEligible() => (bool)eligible.Invoke(box, new object[] { leader });
        Require(!LeaderEligible(), "Default boxes exclude leaders.");
        flags.leaderInRandom = true;
        int accepted = Enumerable.Range(0, 300).Count(_ => LeaderEligible());
        Require(accepted >= 65 && accepted <= 135, $"Leader admissions {accepted}/300.");
        flags.leaderInRandom = false;
        box.leader = true;
        Require(LeaderEligible(), "Explicit leader box can roll a leader.");
        box.isMindControlled = true;
        Require(!LeaderEligible(), "Hypnotized boxes exclude leaders even with the override.");
        box.isMindControlled = box.leader = flags.levelZombieInRandom = flags.strongUltiZombieInRandom = false;
    }

    private static void CheckController(GameObject prefab)
    {
        Require(prefab != null && prefab.GetComponent<Plant>() != null, "Missing Chomper combat prefab.");
        var animator = prefab.GetComponent<Animator>();
        Require(animator != null && animator.enabled && animator.runtimeAnimatorController != null
            && prefab.transform.Find("Shadow") != null && prefab.GetComponent<Collider2D>() != null, $"Incomplete combat rig on {prefab.name}.");
        var clips = animator.runtimeAnimatorController.animationClips.Distinct().ToArray();
        Require(clips.Length > 0, $"No animations on {prefab.name}.");
        foreach (var evt in clips.SelectMany(AnimationUtility.GetAnimationEvents))
        {
            if (string.IsNullOrEmpty(evt.functionName) || evt.messageOptions == SendMessageOptions.DontRequireReceiver) continue;
            bool receiver = prefab.GetComponents<MonoBehaviour>().Where(c => c != null).Any(component =>
            {
                for (var type = component.GetType(); type != null; type = type.BaseType)
                    if (type.GetMethods(Hidden | BindingFlags.Public | BindingFlags.DeclaredOnly)
                        .Any(m => m.Name == evt.functionName && m.GetParameters().Length <= 1)) return true;
                return false;
            });
            Require(receiver, $"{prefab.name} has no receiver for {evt.functionName}.");
        }
    }

    public static IEnumerator RunLive() => Port41Round22ModeTests.Flatten(Combat());

    private static IEnumerator Combat()
    {
        int difficulty = GameAPP.difficulty;
        float speed = Time.timeScale;
        var rng = Random.state;
        var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f);
        try
        {
            yield return Wait(() => Object.FindObjectOfType<MainMenu>() != null, "title startup");
            GameAPP.difficulty = 2;
            foreach (string mode in new[] { "抽象模式", "Adventure", "定制模式" })
            {
                bool normal = mode == "Adventure";
                UIMgr.EnterGame((int)(normal ? LevelType.Advanture : LevelType.Challenge), normal ? 1 : (int)ChallengeLevel.MaLiang);
                yield return Wait(() => Board.Instance != null && InGameUIMgr.Instance != null, "battle HUD");
                var board = Board.Instance;
                board.boardTag.disableSummonZombie = true;
                if (normal)
                {
                    yield return Wait(() => GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting, "seed selection");
                    InGameUI.Instance.OnStartBattleButtonClick();
                }
                else
                {
                    yield return Wait(() => Object.FindObjectOfType<MultipleChoiceMenu>()?.OptionCount == 3, "MaLiang mode selection");
                    Object.FindObjectOfType<MultipleChoiceMenu>().optionDatas.Single(option => option.title == mode).call();
                    Require(board.boardTag.isSuperRandom && board.GetBoxType(3, 2) == BoxType.Water, "MaLiang uses the super-random pool board.");
                    CheckRoster();
                    // Supply the result of a neutral drawing to the level's normal placement/reinforcement path.
                    Require(LevelManager.TryGetLevelData(out var level) && level is MaLiangLevelData, "Live MaLiang data.");
                    var drawings = (Dictionary<PlantType, MaLiangLevelData.SpriteData>)typeof(MaLiangLevelData)
                        .GetField("spriteDictionary", Hidden).GetValue(level);
                    foreach (var id in Plants) drawings[id] = new MaLiangLevelData.SpriteData(sprite, .8f, 3.5f);
                }
                yield return Wait(() => GameAPP.theGameStatus == 0, "active combat");
                board.boardTag.disableSummonZombie = true;
                Random.InitState(9657);
                Time.timeScale = 4f;
                if (mode == "抽象模式") yield return OpenBoxes(board);
                yield return InterruptedBite(board);
                foreach (var type in Plants)
                {
                    yield return Fight(board, type, mode, false);
                    if (type == PlantType.UltimateChomper) yield return Fight(board, type, mode, true);
                }
                Time.timeScale = 1f;
                UIMgr.EnterMainMenu();
                yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "return to title");
                Debug.Log($"[R96 COMBAT PASS] {mode}, 26 Chomper family prefabs.");
            }
            Debug.Log("[R96 LIVE PASS] MaLiang boxes and three complete combat boards.");
        }
        finally { GameAPP.difficulty = difficulty; Time.timeScale = speed; Random.state = rng; Object.DestroyImmediate(sprite); }
    }

    private static IEnumerator OpenBoxes(Board board)
    {
        foreach (int row in new[] { 1, 2 })
        foreach (int id in Boxes)
        foreach (bool friendly in new[] { false, true })
        {
            var box = (friendly ? board.createZombie.SetZombieWithMindControl(0, row, id, 3f)
                : board.createZombie.SetZombie(0, row, id, 3f, false, true))?.GetComponent<RandomZombie>();
            Require(box != null, $"Spawn box {id}.");
            yield return null;
            if (!friendly) Sample(box, row);
            int spawned = 0, originalHP = 0, expectedHP = 0;
            Zombie replacement = null;
            void Spawned(object value)
            {
                replacement = (Zombie)value;
                spawned++;
                originalHP = replacement.theMaxHealth;
                // At this point the factory has initialized the unit, just before RandomEvent.
                // Select two non-neutral factors so a second application is observable.
                int min = id == 215 ? 4 : 1;
                for (int seed = 1; ; seed++)
                {
                    Random.InitState(seed);
                    var state = Random.state;
                    int first = Random.Range(min, 7), second = Random.Range(min, 7);
                    if (first == 5 || second == 5) continue;
                    expectedHP = id == 110 ? originalHP : (int)(originalHP * (first / 5f));
                    Random.state = state;
                    break;
                }
            }
            board.lastRandomBuffTime = 30f;
            EventManager.AddListener_obj(GameEvent.OnZombieSpawn, Spawned);
            try
            {
                int hp = box.theFirstArmorHealth;
                Require(hp == (id == 105 ? 370 : id == 110 ? 720 : 1100) && (id != 215 || box.theMaxHealth == 20000), $"Box {id} has authored live armor.");
                box.TakeDamage((int)DamageType.Normal, hp);
                box.TakeDamage((int)DamageType.Normal, hp);
                Require(spawned == 1 && replacement != null && box.theStatus == (int)ZombieStatus.Dying,
                    $"Breaking {id} produced {spawned} units; carrier status {box.theStatus}.");
                bool registered = board.boardEntity.waveZombies.TryGetValue(board.theWave, out var wave) && wave.Count(z => z == replacement) == 1;
                Require(replacement.isMindControlled == friendly && registered != friendly, "Replacement allegiance and wave bookkeeping.");
                Require(TypeMgr.WaterZombie((ZombieType)replacement.theZombieType) == (row == 2), "Actual replacement matches terrain.");
                Require(replacement.theMaxHealth == expectedHP, $"Box {id} modified {replacement.theZombieType} HP {originalHP}->{replacement.theMaxHealth}; expected {expectedHP} after one event.");
                yield return null;
                Require(box == null && replacement != null && replacement.theMaxHealth == expectedHP, "Carrier retired and replacement retains the rolled HP after Start.");
            }
            finally { EventManager.RemoveListener(GameEvent.OnZombieSpawn, Spawned); }
            ClearActors(board);
            yield return null;
        }
    }

    private static IEnumerator InterruptedBite(Board board)
    {
        var plant = CreatePlant.Instance.SetPlant(3, 1, (int)PlantType.Chomper, isFreeSet: true).GetComponent<Chomper>();
        yield return null;
        var enemy = SpawnTarget(board, plant, 1.7f);
        yield return Wait(() => plant.GetPlantStatus() == PlantStatus.Chomper_bite, "acquiring target before bite event", plant);
        enemy.Die(2);
        yield return Wait(() => plant.GetPlantStatus() == PlantStatus.Default
            && plant.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("idle"), "recovering a lost target", plant);
        var giant = board.createZombie.SetZombie(0, 1, (int)ZombieType.Gargantuar, plant.shadow.transform.position.x + 1.5f).GetComponent<Zombie>();
        yield return null;
        float hp = giant.theHealth;
        yield return Wait(() => giant.theHealth < hp, "gargantuar bite", plant);
        Require(giant.theHealth == hp - 40 && plant.attributeCountdown <= 0,
            "Gargantuar takes one shieldless bite and the Chomper backs out.");
        ClearActors(board);
        yield return null;
    }

    private static IEnumerator Fight(Board board, PlantType type, string mode, bool legacy)
    {
        int row = type == PlantType.SeaChomper && board.roadNum == 6 ? 2 : 1;
        var saved = GameAPP.plantPrefab[(int)type];
        Plant plant;
        try
        {
            if (legacy) GameAPP.plantPrefab[(int)type] = Resources.Load<GameObject>(LegacyCherry);
            plant = CreatePlant.Instance.SetPlant(3, row, (int)type, isFreeSet: true)?.GetComponent<Plant>();
        }
        finally { if (legacy) GameAPP.plantPrefab[(int)type] = saved; }
        string label = $"{mode}/{(legacy ? "SuperCherryChomper" : type.ToString())}";
        Require(plant != null && (legacy ? plant is SuperCherryChomper : type != PlantType.UltimateChomper || plant is UltimateChomper),
            $"{label} factory selected wrong combat script.");
        yield return null;
        if (mode != "Adventure")
            Require(plant.transform.Find("MaLiang sprite") != null && plant.GetComponent<Animator>().cullingMode == AnimatorCullingMode.AlwaysAnimate
                && plant.shadow.activeInHierarchy && plant.GetComponent<Collider2D>().enabled, $"{label} drawing disrupted its combat rig.");

        if (plant is ChomperPumpkin pumpkin)
        {
            pumpkin.supplyTimer = .2f;
            var occupant = CreatePlant.Instance.SetPlant(3, row, (int)PlantType.Chomper, isFreeSet: true).GetComponent<Chomper>();
            yield return null;
            var target = SpawnTarget(board, occupant, .9f);
            yield return Wait(() => occupant.attributeCountdown > 0 && Retired(target), label + " occupant bites");
            float initial = occupant.attributeCountdown, start = Time.time;
            yield return Wait(() => occupant.attributeCountdown < initial - (Time.time - start) - 4f, label + " stomach accelerates digestion");
        }
        else
        {
            for (int pass = 0; pass < (plant is Chomper || plant is Tower_cherryChomper ? 2 : 1); pass++)
            {
                if (pass != 0)
                {
                    // Shorten only the outstanding cooldown. Let Update, swallow events and the animator complete normally.
                    if (plant.attributeCountdown > .4f) plant.attributeCountdown = .4f;
                    if (plant is Chomper && plant is not SuperChomper)
                        yield return Wait(() => plant != null && plant.attributeCountdown <= 0f
                            && plant.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("idle"),
                            label + " returns to idle", plant);
                    yield return null;
                }
                float distance = plant is SniperChomper ? 4f : plant is Tower_cherryChomper || plant is HypnoChomper || plant is ChomperSquash ? 1.7f : .95f;
                Zombie enemy = SpawnTarget(board, plant, distance);
                float hp = enemy.theHealth;
                if (plant is DeathChomper death)
                {
                    yield return Wait(() => death.GetPlantStatus() == PlantStatus.Default, label + " becomes ready");
                    death.Bite();
                }
                yield return Wait(() => Retired(enemy) || enemy.theHealth < hp, label + $" attack {pass + 1}", plant);
                if (plant is PeaChomper && type == PlantType.PeaChomper && pass == 0)
                {
                    Zombie distant = SpawnTarget(board, plant, 4f);
                    yield return Wait(() => plant.attributeCountdown > 0 && Object.FindObjectsOfType<Bullet>()
                        .Any(b => b.fromType == PlantType.PeaChomper), label + " shoots while chewing", plant);
                    if (distant != null) Object.DestroyImmediate(distant.gameObject);
                }
                if (enemy != null) Object.DestroyImmediate(enemy.gameObject);
                yield return null;
            }
        }
        Debug.Log($"[R96 PLANT PASS] {label}");
        ClearActors(board);
        yield return null;
    }

    private static bool Retired(Zombie enemy) => enemy == null || enemy.theStatus == (int)ZombieStatus.Dying || enemy.isMindControlled;

    private static Zombie SpawnTarget(Board board, Plant plant, float distance)
    {
        var zombie = board.createZombie.SetZombie(0, plant.thePlantRow, (int)ZombieType.NormalZombie,
            plant.shadow.transform.position.x + distance)?.GetComponent<Zombie>();
        Require(zombie != null, $"Place real target for {plant.name}.");
        // Keep a stalled target alive long enough to diagnose the attacker in isolation.
        zombie.theAttackDamage = 1;
        zombie.theOriginSpeed = .5f;
        return zombie;
    }

    private static void ClearActors(Board board)
    {
        foreach (var bullet in Object.FindObjectsOfType<Bullet>()) Object.DestroyImmediate(bullet.gameObject);
        foreach (var unit in board.zombieArray.ToArray()) if (unit != null) Object.DestroyImmediate(unit);
        foreach (var plant in board.GetComponentsInChildren<Plant>()) if (plant != null) Object.DestroyImmediate(plant.gameObject);
    }

    private static IEnumerator Wait(Func<bool> done, string label, Plant plant = null)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + 15;
        while (!done() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        if (done()) yield break;
        var anim = plant != null ? plant.GetComponent<Animator>() : null;
        string clip = anim != null ? string.Join(",", anim.GetCurrentAnimatorClipInfo(0).Select(info => info.clip.name)) : "";
        throw new InvalidOperationException($"R96 timed out at {label}, plantAlive={plant != null}, HP={plant?.thePlantHealth}, clip={clip}, state={anim?.GetCurrentAnimatorStateInfo(0).fullPathHash}, countdown={plant?.attributeCountdown}, status={GameAPP.theGameStatus}.");
    }
}
