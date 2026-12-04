using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using GameLevel;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ShootingManager = GameLevel.RogueShooting.ShootingManager;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;
using static Port41EngineeringTests;

public static class Port41Round98V42ParityTests
{
    private const string ManifestKey = "Port41Data/port41_v42_manifest";
    private const string BossKey = "Port41/Zombies_W7/JacksonDriverBoss/JacksonDriverBoss";
    private const string LegacyScene = "Assets/Scenes/level0.unity";
    private const string NewScene = "Assets/Scenes/level1.unity";
    private const BindingFlags InstanceMethods = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly (PlantType id, Type component)[] Plants =
    {
        (PlantType.FearlessCattail, typeof(FearlessCattail)),
        (PlantType.HypnoCaltrop, typeof(HypnoCaltrop)),
        (PlantType.SquashPot, typeof(SquashPot)),
        (PlantType.DoomCaltrop, typeof(DoomCaltrop)),
        (PlantType.CaltropUmbrella, typeof(CaltropUmbrella)),
        (PlantType.SilverCaltrop, typeof(GoldCaltrop)),
        (PlantType.GoldCaltrop, typeof(GoldCaltrop)),
        (PlantType.SunThreePeater, typeof(SunThreePeater)),
        (PlantType.ThreeMagnetshroom, typeof(ThreeMagnetshroom)),
        (PlantType.ThreePuff, typeof(ThreePuff)),
        (PlantType.SilverThreePeater, typeof(SilverThreePeater)),
        (PlantType.GoldThreePeater, typeof(GoldThreePeater)),
        (PlantType.ThreeHypnoShroom, typeof(ThreeHypnoShroom)),
        (PlantType.StarThreePeater, typeof(StarThreePeater)),
        (PlantType.AirThreePeater, typeof(AirThreePeater)),
        (PlantType.ThreeChomper, typeof(ThreeChomper)),
        (PlantType.ThreeSeaShroom, typeof(ThreeSeaShroom)),
        (PlantType.LanternSquash, typeof(LanternSquash)),
        (PlantType.BigDoomNut, typeof(BigDoomNut)),
        (PlantType.LongDoomCaltrop, typeof(LongDoomCaltrop)),
    };

    private static readonly (ZombieType id, Type component)[] Zombies =
    {
        (ZombieType.BucketPolevaulterZombie, typeof(BucketPolevaulterZombie)),
        (ZombieType.JacksonDriver_bossSummoned, typeof(JacksonDriver_bossSummoned)),
        (ZombieType.DolphinGargantuar, typeof(DolphinGargantuar)),
        (ZombieType.GargantuarDolphin, typeof(GargantuarDolphin)),
    };

    private static readonly string[] ExtraScripts =
    {
        "Port41_B2/Aux/CherryLittleFly.cs",
        "Port41_W7/Plants/SquashPumpkin.cs",
        "Port41_W7/Zombies/JacksonDriverBoss.cs",
        "Port41_M15/GameLevel/RogueShooting/ShootingManager.cs",
        "Port41_M13/MainMenu.cs",
        "Zombies/Zombie.cs",
        "Plants/BombCherry.cs",
    };

    public static void RunEditMode()
    {
        Require(EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS, "R98 expected the iOS build target.");
        Require(PlayerSettings.bundleVersion == "4.2.0", "R98 expected bundle version 4.2.0.");
        Require(EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path)
            .SequenceEqual(new[] { LegacyScene, NewScene }), "R98 requires level0 and level1 in build-index order.");
        typeof(GameAPP).GetMethod("LoadResources", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        MixData.InitMixData();
        Port41ContentBootstrap.ForceRegisterInEditorOrTests();

        var manifestAsset = Resources.Load<TextAsset>(ManifestKey);
        Require(manifestAsset != null, "R98 v4.2 manifest is missing.");
        var manifest = JsonUtility.FromJson<Port41Manifest>(manifestAsset.text);
        Require(manifest.plants.Count == Plants.Length && manifest.zombies.Count == Zombies.Length &&
            manifest.bullets.Count == 0 && manifest.recipes.Count == 41, "R98 v4.2 manifest counts changed.");
        Require(manifest.recipes.All(recipe => MixData.data[recipe.left, recipe.right] == recipe.result
            && (recipe.ordered || MixData.data[recipe.right, recipe.left] == recipe.result)),
            "R98 has an inactive v4.2 fusion recipe.");

        var failures = new List<string>();
        var prefabScene = EditorSceneManager.NewPreviewScene();
        int prefabCount = 0;
        int eventCount = 0;
        try
        {
            foreach (var (id, component) in Plants)
            {
                var entry = manifest.plants.Single(plant => plant.seedType == (int)id);
                Require(entry.enumName == id.ToString(), $"R98 plant {id} enum/manifest mismatch.");
                VerifyPrefab(entry.prefabResPath, GameAPP.plantPrefab[(int)id], component);
                VerifyPrefab(entry.previewResPath, GameAPP.prePlantPrefab[(int)id], typeof(SpriteRenderer));
            }

            foreach (var (id, component) in Zombies)
            {
                var entry = manifest.zombies.Single(zombie => zombie.zombieType == (int)id);
                Require(entry.enumName == id.ToString(), $"R98 zombie {id} enum/manifest mismatch.");
                VerifyPrefab(entry.prefabResPath, GameAPP.zombiePrefab[(int)id], component);
                var preview = GameAPP.preZombiePrefab[(int)id];
                if (preview == null) failures.Add($"R98 {id} zombie preview is missing.");
                else if (preview != GameAPP.zombiePrefab[(int)id])
                    VerifyPrefab(ResourceKey(AssetDatabase.GetAssetPath(preview)), preview, typeof(Transform));
            }
            VerifyPrefab(BossKey, GameAPP.zombiePrefab[(int)ZombieType.JacksonDriverBoss], typeof(JacksonDriverBoss));
        }
        finally { EditorSceneManager.ClosePreviewScene(prefabScene); }

        int resourceCount = VerifyResourcePaths(failures);
        Require(failures.Count == 0, $"R98 found {failures.Count} asset defects.\n" + string.Join("\n", failures));
        Require(!string.IsNullOrEmpty(AlmanacMgr.GetPlantName((int)PlantType.Peashooter))
            && AlmanacMgr.GetLatestPlantName((int)PlantType.BigDoomNut) == "泰坦毁灭坚果",
            "R98 AlmanacMgr preserves GetPlantName and resolves latest plant names.");
        var autoChessPlants = (Array)typeof(AutoChess.PlantData).Assembly
            .GetType("AutoChess.AutoChessCatalogPlants")
            .GetMethod("CreateAll60", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            .Invoke(null, null);
        Require(autoChessPlants.Length == 60
            && Enum.GetValues(typeof(AutoChess.SynergyType)).Length - 1 == 23,
            "R98 AutoChess catalog preserves all 60 plants and 23 non-None synergies.");
        Require(Lawnf.IsUltiPlant((PlantType)5009) && Lawnf.IsUltiPlant((PlantType)5010)
            && !Lawnf.IsUltiPlant(PlantType.Peashooter),
            "R98 Lawnf.IsUltiPlant classifies Titan Doom plants as ultimate.");
        Debug.Log($"[R98 EDIT PASS] {Plants.Length} plants, {Zombies.Length} zombies, JacksonDriverBoss, {prefabCount} prefab instances, " +
            $"{eventCount} animation events, {resourceCount} literal resource loads and 41 active recipes.");

        void VerifyPrefab(string key, GameObject registered, Type component)
        {
            var prefab = Resources.Load<GameObject>(key);
            if (prefab == null || ResourceKey(AssetDatabase.GetAssetPath(prefab)) != key || prefab != registered)
            {
                failures.Add($"R98 {key} has a missing, incorrectly cased or different registered prefab.");
                return;
            }

            var instance = PrefabUtility.InstantiatePrefab(prefab, prefabScene) as GameObject;
            if (instance == null)
            {
                failures.Add($"R98 {key} failed to instantiate.");
                return;
            }

            try
            {
                prefabCount++;
                if (instance.GetComponent(component) == null)
                    failures.Add($"R98 {key} is missing root {component.Name}.");
                foreach (var node in instance.GetComponentsInChildren<Transform>(true))
                {
                    int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject);
                    if (missing != 0) failures.Add($"R98 {key}/{node.name} has {missing} missing scripts.");
                }
                foreach (var animator in instance.GetComponentsInChildren<Animator>(true))
                {
                    var controller = animator.runtimeAnimatorController;
                    if (controller == null)
                    {
                        failures.Add($"R98 {key}/{animator.name} has no animator controller.");
                        continue;
                    }
                    var receivers = animator.GetComponents<MonoBehaviour>().Where(script => script != null).ToArray();
                    foreach (var clip in controller.animationClips.Where(clip => clip != null).Distinct())
                    foreach (var evt in AnimationUtility.GetAnimationEvents(clip))
                    {
                        if (string.IsNullOrEmpty(evt.functionName)) continue;
                        eventCount++;
                        if (!receivers.Any(script => Port41Round97AllPlantsAuditTests.CanReceive(
                            script.GetType(), evt.functionName, requireAccessible: true)))
                            failures.Add($"R98 {key}/{animator.name}/{clip.name} has no public or protected {evt.functionName} receiver.");
                    }
                }
            }
            finally { Object.DestroyImmediate(instance); }
        }
    }

    private static int VerifyResourcePaths(List<string> failures)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var folders = new HashSet<string>(StringComparer.Ordinal);
        foreach (string asset in AssetDatabase.GetAllAssetPaths())
        {
            string key = ResourceKey(asset);
            if (key == null) continue;
            keys.Add(key);
            for (int slash = key.LastIndexOf('/'); slash > 0; slash = key.LastIndexOf('/', slash - 1))
                folders.Add(key.Substring(0, slash));
        }

        string scripts = Path.Combine(Application.dataPath, "Scripts");
        var sources = new[] { "Port42", "NewPVZ", "Port41_M11a/PlaceRule" }
            .SelectMany(dir => Directory.EnumerateFiles(Path.Combine(scripts, dir), "*.cs", SearchOption.AllDirectories))
            .Concat(Directory.EnumerateFiles(Path.Combine(scripts, "Port41_W6/Plants"), "Ultimate*.cs"))
            .Concat(ExtraScripts.Select(file => Path.Combine(scripts, file)));
        var loads = new Regex(@"\bResources\.Load(All)?(?:<([\w.]+)>)?\(\s*""([^""]+)""\s*\)");
        var visited = new HashSet<(bool all, string type, string key)>();
        foreach (string file in sources)
        foreach (Match match in loads.Matches(File.ReadAllText(file)))
        {
            bool all = match.Groups[1].Success;
            string typeName = match.Groups[2].Value;
            string key = match.Groups[3].Value;
            if (!visited.Add((all, typeName, key))) continue;

            Type type = typeName switch
            {
                "" => typeof(Object),
                "GameObject" => typeof(GameObject),
                "Sprite" => typeof(Sprite),
                "TextAsset" => typeof(TextAsset),
                "Material" => typeof(Material),
                "Shader" => typeof(Shader),
                "AudioClip" => typeof(AudioClip),
                "TMP_FontAsset" => typeof(TMP_FontAsset),
                _ => typeof(NewPVZ.GameAPP).Assembly.GetType("NewPVZ." + typeName)
                    ?? typeof(GameAPP).Assembly.GetType(typeName)
            };
            if ((!keys.Contains(key) && !(all && folders.Contains(key))) || type == null ||
                (all ? Resources.LoadAll(key, type).Length == 0 : Resources.Load(key, type) == null))
                failures.Add($"R98 {Path.GetFileName(file)} cannot load {typeName} at exact resource key {key}.");
        }
        return visited.Count;
    }

    private static string ResourceKey(string path)
    {
        const string folder = "/Resources/";
        int index = path.LastIndexOf(folder, StringComparison.Ordinal);
        if (!path.StartsWith("Assets/", StringComparison.Ordinal) || index < 0) return null;
        return Path.ChangeExtension(path.Substring(index + folder.Length), null);
    }

    public static IEnumerator RunLive() => Port41Round22ModeTests.Flatten(VerifyLive());

    private static IEnumerator VerifyLive()
    {
        Require(SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Metal,
            "R98 live verification requires Metal.");
        yield return Wait(() => Object.FindObjectOfType<MainMenu>() != null, "legacy title");
        int previousDifficulty = GameAPP.difficulty;
        float previousTimeScale = Time.timeScale;
        var previousRandom = UnityEngine.Random.state;
        try
        {
            GameAPP.difficulty = 2;
            UnityEngine.Random.InitState(98);
            yield return Port41Round4PlayRunner.RunSuites(98,
                ("Pool battle", FromTitle(VerifyPoolBattle())),
                ("Tower road placement", FromTitle(VerifyTowerRoad())),
                ("Fruit Ninja", FromTitle(VerifyFruitNinja())),
                ("Walnut Tetris", FromTitle(VerifyWalnutTouchHud())),
                ("Duo archive", FromTitle(VerifyDuoArchive())),
                ("NewPVZ scene transition", FromTitle(VerifySceneRoundTrip())));

            Debug.Log("[R98 LIVE PASS] 20 plants, 4 zombies, JacksonDriverBoss, 12 balance reworks, 3 combat fixes, " +
                "tower roads, Fruit Ninja, Walnut Tetris touch controls, duo record replay and both scenes.");

        }
        finally
        {
            GameAPP.difficulty = previousDifficulty;
            Time.timeScale = previousTimeScale;
            UnityEngine.Random.state = previousRandom;
        }
    }

    private static IEnumerator FromTitle(IEnumerator checks) => Port41Round22ModeTests.Flatten(WithTitle(checks));

    private static IEnumerator WithTitle(IEnumerator checks)
    {
        if (Board.Instance != null || Object.FindObjectOfType<MainMenu>() == null)
            yield return ReturnToTitle();
        yield return checks;
    }

    private static IEnumerator VerifyPoolBattle()
    {
        yield return EnterBoard(LevelType.Advanture, (int)AdvantureLevel.Pool1);
        yield return Wait(() => GameAPP.theGameStatus == 0, "pool battle");
        var board = Board.Instance;
        yield return Port41Round4PlayRunner.RunSuites(98,
            ("Catalog and Jackson Driver", PoolCheck(VerifyLiveCatalog)),
            ("Production and cooldowns", PoolCheck(VerifyProduction)),
            ("Projectiles", PoolCheck(VerifyProjectiles)),
            ("Ultimate plant reworks", PoolCheck(VerifyUltimateReworks)),
            ("Combat fixes", PoolCheck(VerifyCombatFixes)));
        yield return ReturnToTitle();

        IEnumerator PoolCheck(Func<Board, IEnumerator> checks) => Port41Round22ModeTests.Flatten(Isolated(checks));

        IEnumerator Isolated(Func<Board, IEnumerator> checks)
        {
            try { yield return checks(board); }
            finally { ClearCombatants(board); }
        }
    }

    private static IEnumerator VerifyLiveCatalog(Board board)
    {
        int poolRow = Enumerable.Range(0, board.roadNum).First(row => board.GetBoxType(3, row) == BoxType.Water);
        foreach (var (id, component) in Plants)
        {
            int row = id == PlantType.ThreeSeaShroom ? poolRow : 0;
            if (id == PlantType.BigDoomNut)
            {
                var roller = Place<Plant>(board, id, 3, row);
                yield return null;
                Require(roller != null && roller.GetType() == typeof(BigDoomNutBall) && roller.thePlantType == (int)id
                    && roller.thePlantHealth > 0 && roller.board == board,
                    "R98 BigDoomNut rolling form initialized without Ember Spirit.");
                Object.DestroyImmediate(roller.gameObject);

                var travel = TravelMgr.EnsureInstance(board);
                bool hadBuff = travel.HasNormalBuff(AdvBuff.越滚越大);
                if (!hadBuff) travel.GetNormalBuff(AdvBuff.越滚越大);
                try
                {
                    var stationary = Place<Plant>(board, id, 3, row);
                    yield return null;
                    Require(stationary != null && stationary.GetType() == component && stationary.thePlantType == (int)id
                        && stationary.thePlantHealth > 0 && stationary.board == board && stationary.shadow != null,
                        $"R98 {id} stationary form initialized with Ember Spirit.");
                    Object.DestroyImmediate(stationary.gameObject);
                }
                finally
                {
                    if (!hadBuff) travel.data?.advBuffs?.Remove(AdvBuff.越滚越大);
                }
                continue;
            }
            var plant = Place<Plant>(board, id, 3, row);
            yield return null;
            Require(plant != null && plant.GetType() == component && plant.thePlantType == (int)id
                && plant.thePlantHealth > 0 && plant.board == board && plant.shadow != null,
                $"R98 {id} initialized on the live board.");
            Object.DestroyImmediate(plant.gameObject);
        }

        foreach (var (id, component) in Zombies)
        {
            var zombie = Spawn(board, id, 0, 7);
            yield return null;
            Require(zombie != null && zombie.GetType() == component && zombie.theZombieType == (int)id
                && zombie.theHealth > 0 && zombie.board == board, $"R98 {id} initialized on the live board.");
            if (zombie is BucketPolevaulterZombie)
                Require(zombie.theFirstArmorHealth > 0, "R98 bucket pole-vaulter has bucket armour.");
            Object.DestroyImmediate(zombie.gameObject);
        }

        var dolphinGiant = (DolphinGargantuar)Spawn(board, ZombieType.DolphinGargantuar, 0, 7);
        yield return null;
        dolphinGiant.TakeDamage((int)DamageType.Normal, Mathf.CeilToInt(dolphinGiant.theHealth * .6f));
        yield return Wait(() => board.GetComponentsInChildren<GargantuarDolphin>().Any(dolphin => dolphin.Airborne),
            "injured Dolphin Gargantuar throws its passenger");
        yield return Wait(() => board.GetComponentsInChildren<GargantuarDolphin>().Any(dolphin => !dolphin.Airborne),
            "thrown dolphin lands in its lane");
        ClearCombatants(board);

        var spotlight = Place<Plant>(board, PlantType.Peashooter, 1, 0);
        var boss = (JacksonDriverBoss)Spawn(board, ZombieType.JacksonDriverBoss, 4, 7);
        yield return Wait(() => spotlight.GetComponent<StagePlant>() != null, "Jackson Driver marks a stage plant");
        float health = boss.theHealth;
        Invoke(boss, "TakeSourcedDamage", DamageType.Normal, 1000, PlantType.Peashooter, false);
        float spotlightDamage = health - boss.theHealth;
        health = boss.theHealth;
        Invoke(boss, "TakeSourcedDamage", DamageType.Normal, 1000, PlantType.SunFlower, false);
        float otherDamage = health - boss.theHealth;
        Require(spotlightDamage == 1000 && otherDamage == 200,
            $"R98 the stage plant bypasses the boss's damage reduction. Stage hit: {spotlightDamage}, other hit: {otherDamage}, difficulty: {GameAPP.difficulty}.");
        boss.attributeCountDown = .05f;
        yield return Wait(() => board.GetComponentsInChildren<JacksonDriver_bossSummoned>().Length == 1,
            "Jackson Driver summons a battle vehicle");
        boss.Die();
        yield return Wait(() => spotlight.GetComponent<StagePlant>() == null, "boss death clears its spotlight");
        ClearCombatants(board);
        Debug.Log("[R98 CATALOG LIVE PASS] 24 registrations activated, dolphin throw and landing, boss spotlight and reinforcement.");
    }

    private static IEnumerator VerifyProduction(Board board)
    {
        var shell = Place<SquashPumpkin>(board, PlantType.SquashPumpkin, 4, 0);
        yield return null;
        shell.AttributeEvent();
        Require(board.GetComponentsInChildren<LittleSquash>().Length == 0, "R98 an empty Squash Pumpkin does not produce.");
        var squash = Place<Plant>(board, PlantType.Squash, 4, 0);
        yield return null;
        shell.AttributeEvent();
        var minis = board.GetComponentsInChildren<LittleSquash>();
        Require(minis.Length == 1 && minis.All(mini => mini.theRow == 0 && mini.maxCrashCount == 6
            && mini.theDamage == squash.attackDamage / 8), "R98 Squash Pumpkin produces one mini squash per summon.");
        foreach (var mini in minis) Object.DestroyImmediate(mini.gameObject);
        ClearCombatants(board);

        foreach (var id in new[] { PlantType.SmallPuff, PlantType.ThreePuff })
        {
            var puff = Place<Shooter>(board, id, 4, 0);
            yield return null;
            Require(Mathf.Approximately(puff.thePlantAttackInterval, 1.5f), $"R98 {id} uses a 1.5-second attack interval.");
            puff.thePlantAttackCountDown = .01f;
            yield return Wait(() => puff.thePlantAttackCountDown > 1.2f, $"{id} rearms its attack timer");
            ClearCombatants(board);
        }
        var pot = Place<JalaPot>(board, PlantType.JalaPot, 4, 0);
        var shooter = Place<Shooter>(board, PlantType.JalaPeashooter, 4, 0);
        yield return null;
        int baseDamage = shooter.attackDamage;
        shooter.thePlantHealth = shooter.thePlantMaxHealth - 30;
        shooter.ModifyTempDamage(PlantDamageAdder.UltimateHypnoPumpkin, .25f, .2f, false);
        pot.InfluenceByJalapeno();
        Require(shooter.attackDamage == Mathf.RoundToInt(baseDamage * 1.75f)
            && shooter.thePlantHealth == shooter.thePlantMaxHealth - 10, "R98 Jala Pot grants 50% damage and restores 20 health.");
        yield return Wait(() => shooter.attackDamage == Mathf.RoundToInt(baseDamage * 1.5f),
            "the overlapping short damage buff expires while Jala Pot remains active");
        ClearCombatants(board);

        foreach (var (id, coin) in new[] { (PlantType.SilverPot, ItemType.SilverCoin), (PlantType.GoldPot, ItemType.GoldCoin) })
        {
            var moneyPot = Place<MoneyPot>(board, id, 4, 0);
            int initial = Object.FindObjectsOfType<CoinMoney>().Count(drop => drop.theCoinType == (int)coin);
            moneyPot.thePlantProduceCountDown = .02f;
            yield return Wait(() => Object.FindObjectsOfType<CoinMoney>().Count(drop => drop.theCoinType == (int)coin) == initial + 1,
                $"{id} produces its matching coin");
            ClearCombatants(board);
        }

        Debug.Log("[R98 PRODUCTION LIVE PASS] Mini squashes, puff cooldowns, Jalapeno Pot damage and matching coins.");
    }

    private static IEnumerator VerifyProjectiles(Board board)
    {

        var star = Place<CactusStar>(board, PlantType.CacstusStar, 4, 0);
        yield return null;
        star.Shoot1();
        Require(board.bulletArray.Count(shot => shot != null && shot.fromType == PlantType.CacstusStar
            && shot.theBulletType == 42 && shot.Damage == 30) == 5, "R98 Cactus Starfruit launches five 30-damage shots.");
        ClearCombatants(board);

        const int landLane = 1;
        Require(board.GetBoxType(4, landLane + 1) == BoxType.Water, "R98 Three Spike test requires an adjacent water lane.");
        var spike = Place<ThreeSpike>(board, PlantType.ThreeSpike, 4, landLane);
        yield return null;
        Invoke(spike, "AnimShoot");
        yield return Wait(() => board.bulletArray.Count(shot => shot != null && shot.theBulletType == 12) == 3,
            "Three Spike compensates the missing water-lane shot");
        Require(board.bulletArray.Where(shot => shot != null && shot.theBulletType == 12)
            .Select(shot => shot.theBulletRow).OrderBy(row => row).SequenceEqual(new[] { 0, landLane, landLane }),
            "R98 the compensation shot stays on the firing lane.");
        ClearCombatants(board);

        var gatling = Place<UltimateGatling>(board, PlantType.UltimateGatling, 2, 0);
        Spawn(board, ZombieType.NormalZombie, 0, 7).theHealth = 10000;
        gatling.thePlantAttackCountDown = .05f;
        yield return Wait(() => board.bulletArray.Count(shot => shot != null && shot.fromType == PlantType.UltimateGatling
            && shot.theBulletType == 3 && shot.Damage == gatling.attackDamage) >= 4, "Ultimate Gatling's animation fires four explosive peas");
        gatling.SetAttributeCount(2);
        int previous = board.bulletArray.Count(shot => shot != null && shot.fromType == PlantType.UltimateGatling);
        gatling.AnimShoot();
        Require(board.bulletArray.Count(shot => shot != null && shot.fromType == PlantType.UltimateGatling) == previous + 3,
            "R98 the starred Gatling adds one shot per charge.");
        ClearCombatants(board);

        var cactus = Place<UltimateCactus>(board, PlantType.UltimateCactus, 2, 0);
        yield return Wait(() => cactus.GetPlantStatus() == PlantStatus.UltimateCactus_superskill
            && board.bulletArray.Any(shot => shot != null && shot.fromType == PlantType.UltimateCactus),
            "Ultimate Cactus launches its on-placement warcry");
        var airTarget = Spawn(board, ZombieType.NormalZombie, 0, 7);
        airTarget.theHealth = airTarget.theMaxHealth = 20000;
        airTarget.theStatus = (int)ZombieStatus.Flying;
        var needle = board.bulletArray.First(shot => shot != null && shot.fromType == PlantType.UltimateCactus);
        Invoke(needle, "HitZombie", airTarget.gameObject);
        Require(airTarget.theHealth == 20000 - needle.Damage * 4,
            $"R98 Ultimate Cactus hits flying targets for 4x damage. Base: {needle.Damage}, damage: {20000 - airTarget.theHealth}, difficulty: {GameAPP.difficulty}.");
        ClearCombatants(board);
        Debug.Log("[R98 PROJECTILES LIVE PASS] Cactus Starfruit, Three Spike, Ultimate Gatling and Ultimate Cactus.");
    }

    private static IEnumerator VerifyUltimateReworks(Board board)
    {
        var travel = TravelMgr.EnsureInstance(board);
        travel.GetUltiBuff(UltiBuff.以暴制暴);
        var gloom = Place<UltimateGloom>(board, PlantType.UltimateGloom, 4, 0);
        yield return null;
        float originalSpeed = gloom.thePlantSpeed;
        gloom.OnDoomExplosion();
        gloom.OnDoomExplosion();
        Require(Mathf.Abs(gloom.thePlantSpeed - originalSpeed - .2f) < .01f, "R98 Ultimate Gloom stacks blast speed bonuses.");
        gloom.UpdateViolentPower(10.01f);
        Require(Mathf.Abs(gloom.thePlantSpeed - originalSpeed) < .01f, "R98 Ultimate Gloom expires the stacks after ten seconds.");
        ClearCombatants(board);

        travel.GetUltiBuff(UltiBuff.三位一体);
        travel.GetUltiBuff(UltiBuff.镭射激光);
        var laserShell = Place<UltimatePumpkin>(board, PlantType.UltimatePumpkin, 3, 0);
        var cherryShell = Place<CherryUltimatePumpkin>(board, PlantType.CherryUltimatePumpkin, 3, 4);
        yield return Wait(() => board.GetComponentsInChildren<UltimateLittleFly>().Count(fly => fly.parentPlant == laserShell) == 3
            && board.GetComponentsInChildren<CherryLittleFly>().Count(fly => fly.parentPlant == cherryShell) == 3,
            "each Ultimate Pumpkin forms three correctly typed wingmen");
        Require(Mathf.Approximately(laserShell.GetGenerationInterval(), 15f), "R98 Trinity halves the Ultimate Pumpkin's generation interval.");
        foreach (var fly in board.GetComponentsInChildren<UltimateLittleFly>().Where(fly => fly.parentPlant == laserShell))
            Object.DestroyImmediate(fly.gameObject);
        var cherryVictim = Spawn(board, ZombieType.NormalZombie, 4, 5);
        cherryVictim.theHealth = cherryVictim.theMaxHealth = 30000;
        cherryVictim.theStatus = (int)ZombieStatus.Flying;
        yield return Wait(() => cherryVictim.GetComponentInChildren<TimeBomb>() != null, "cherry wingman attaches a half-ripe cherry to a flying target");
        var bomb = cherryVictim.GetComponentInChildren<TimeBomb>();
        Require(bomb.fromType == (int)PlantType.CherryUltimatePumpkin && bomb.damage >= 1800,
            "R98 the half-ripe cherry retains its damage and source.");
        yield return Wait(() => board.GetComponentsInChildren<CherryLittleFly>().All(fly => fly.parentPlant != cherryShell),
            "cherry wingmen finish their attack");
        Require(cherryVictim.GetComponentsInChildren<TimeBomb>().Length == 1, "R98 multiple wingmen attach only one bomb to a target.");
        float beforeDetonation = cherryVictim.theHealth;
        yield return Wait(() => bomb == null && cherryVictim.theHealth < beforeDetonation, "the half-ripe cherry detonates and deals damage");
        ClearCombatants(board);

        travel.GetUltiBuff(UltiBuff.永动机);
        var hypno = Place<UltimateHypnoPumpkin>(board, PlantType.UltimateHypnoPumpkin, 4, 0);
        yield return null;
        Require(hypno.GetAttributeCount() >= 50 && hypno.c1 != null && hypno.c1.activeSelf,
            "R98 Perpetual Motion guarantees at least charge level two.");
        hypno.AttributeEvent();
        Require(hypno.GetAttributeCount() >= 50, "R98 charge consumption preserves the level-two minimum.");
        ClearCombatants(board);

        Debug.Log("[R98 ULTIMATE LIVE PASS] Gloom stacks, three wingmen, half-ripe cherry detonation and Hypno Pumpkin charge.");
    }

    private static IEnumerator VerifyCombatFixes(Board board)
    {
        foreach (var (id, expectedMines) in new[] { (PlantType.CherryMine, 6), (PlantType.JalaMine, 7) })
        {
            const int row = 0;
            var mine = Place<Plant>(board, id, 4, row);
            yield return null;
            var victim = Spawn(board, ZombieType.NormalZombie, row, 4);
            victim.theHealth = victim.theMaxHealth = 10000;
            Physics2D.SyncTransforms();
            mine.Die();
            mine.Die();
            Require(victim.theHealth < 10000, $"R98 {id} deals deathrattle damage.");
            Require(board.GetComponentsInChildren<PotatoMine>().Count(plant => plant.thePlantType == (int)PlantType.PotatoMine) == expectedMines,
                $"R98 {id} emits {expectedMines} replacement mines once.");
            yield return null;
            ClearCombatants(board);
        }

        var driver = Spawn(board, ZombieType.DriverZombie, 0, 7);
        yield return null;
        Require(driver is DriverZombie && driver.TryGetComponent<Rigidbody2D>(out _), "R98 vehicle has a physics body.");
        driver.GetComponent<Animator>().enabled = false;
        var body = driver.GetComponent<Rigidbody2D>();
        body.position += Vector2.up * .6f;
        float startX = body.position.x;
        yield return Wait(() => body.position.x < startX - .12f, "vehicle advances with its animator disabled");
        Vector2 foot = driver.shadow.transform.position;
        float landY = Mouse.Instance.GetLandY(foot.x, driver.theZombieRow);
        float iceTimer = board.iceRoadFadeTime[driver.theZombieRow];
        Require(Mathf.Abs(foot.y - landY) < .12f && iceTimer > 0,
            $"R98 vehicle physics corrects lane height and lays ice. Foot: {foot.y:0.00}, lane: {landY:0.00}, ice timer: {iceTimer:0.00}.");
        ClearCombatants(board);

        var nut = Place<Plant>(board, PlantType.WallNut, 4, 0);
        var neighbor = Place<Plant>(board, PlantType.Peashooter, 5, 0);
        yield return null;
        int previous = neighbor.thePlantHealth;
        int nutHealth = nut.thePlantHealth;
        DetonateZombieCherry(board, nut);
        Require(nut.thePlantHealth < nutHealth && neighbor.thePlantHealth == previous,
            "R98 a targeted nut absorbs the cherry and covers the adjacent plant.");
        ClearCombatants(board);

        var exposed = Place<Plant>(board, PlantType.Peashooter, 4, 0);
        neighbor = Place<Plant>(board, PlantType.Peashooter, 5, 0);
        yield return null;
        previous = neighbor.thePlantHealth;
        DetonateZombieCherry(board, exposed);
        Require(neighbor.thePlantHealth < previous, "R98 a direct hit on an uncovered plant reaches the adjacent cell.");
        Debug.Log("[R98 COMBAT LIVE PASS] Mine deathrattles, physics-driven vehicle, and targeted cherry cover.");
    }

    private static IEnumerator VerifyTowerRoad()
    {
        const int towerId = 196;
        yield return EnterBoard(LevelType.Challenge, towerId);
        yield return Wait(() => GameAPP.theGameStatus == 0, "tower battle and road initialization");
        var board = Board.Instance;
        Require(LevelManager.TryGetLevelData(out var level) && level is GameLevel.Tower.TowerLevelData
            && level.Name == "经典塔防：进化", "R98 tower evolution resolves its authored challenge.");
        var road = board.EnsureGridSystem().First(grid => grid.boxType is BoxType.Dirt or BoxType.Dirt_water);
        var grass = board.EnsureGridSystem().First(grid => grid.boxType == BoxType.Grass);
        bool CanPlace(BoardGrid grid, PlantType plant) =>
            PlaceRule.PlaceManager.CanPlace(grid.theColumn, grid.theRow, plant);
        Require((board.isTowerDefense || board.boardTag.isTowerDefence)
            && board.GetBoxType(road.theColumn, road.theRow) == road.boxType
            && CanPlace(road, PlantType.WallNut) && CanPlace(road, PlantType.Caltrop)
            && !CanPlace(road, PlantType.Peashooter) && !CanPlace(road, PlantType.Pot)
            && CanPlace(grass, PlantType.Peashooter), "R98 tower road allows defensive plants and keeps shooters on grass.");
        yield return ReturnToTitle();
        Debug.Log("[R98 ROAD LIVE PASS] Classic Tower Defense Evolution uses road-specific placement rules.");
    }

    private static IEnumerator VerifyFruitNinja()
    {
        yield return EnterBoard(LevelType.Challenge, GodFruitNinja.GodFruitNinjaLevel.Id);
        yield return Wait(() => FindChoice("1轮") != null, "Fruit Ninja progress selection");
        var menu = FindChoice("1轮");
        Select(menu, "1轮");
        var board = Board.Instance;
        var controller = board.GetComponent<GodFruitNinja.GodFruitNinjaController>();
        yield return Wait(() => controller != null && controller.Running, "Fruit Ninja round begins after progress selection");
        Require(controller.ApplyUpgrade(GodFruitNinja.FruitUpgrade.NutGuard, UI.Quality.Default), "R98 Fruit Ninja accepts the guard upgrade.");
        yield return Wait(() => controller.LivingGuards == board.roadNum, "Fruit Ninja places one guard per lane");
        Require(controller.TotalRounds == 1 && controller.Evolution != null && controller.BladeMaterial != null
            && board.GetComponent<GodFruitNinja.FruitNinjaHud>() != null, "R98 Fruit Ninja has its HUD, progression and blade material.");

        var target = Spawn(board, ZombieType.NormalZombie, 1, 5);
        target.theHealth = target.theMaxHealth = 30000;
        Vector2 center = target.GetComponent<Collider2D>().bounds.center;
        var fruit = controller.Launch(GodFruitNinja.MelonKind.Normal, center);
        Require(fruit.Sprite != null, "R98 the Fruit Ninja melon has an imported sprite.");
        bool confirmed = false;
        controller.SliceResolved += (_, hit) => confirmed |= hit.Hits > 0 && hit.Damage > 0;
        controller.CutAlong(fruit.Position - Vector2.right, fruit.Position + Vector2.right, .15f);
        Require(confirmed && controller.Rules.ComboCount > 0 && target.theHealth < 30000,
            "R98 slicing a melon advances the combo and damages a zombie.");
        yield return ReturnToTitle();
        Debug.Log("[R98 FRUIT LIVE PASS] Progress selection, HUD, melon slicing, combo and combat damage.");
    }

    private static IEnumerator VerifyWalnutTouchHud()
    {
        yield return EnterBoard(LevelType.Challenge, WalnutTetris.WalnutTetrisLevel.id);
        var controller = Board.Instance.GetComponent<WalnutTetris.WalnutTetrisController>();
        yield return Wait(() => controller != null && controller.AcceptsInput, "Walnut Tetris active piece");
        var panel = GameObject.Find("WalnutTetrisHud");
        Require(panel != null && panel.GetComponentsInChildren<Button>().Length >= 5, "R98 touch HUD has move, rotate and drop buttons.");
        var module = EventSystem.current.GetComponent<StandaloneInputModule>();
        Require(module != null, "R98 expects the legacy touch input module.");
        var events = EventSystem.current;
        bool previousFocus = events.isFocused;
        var feed = module.gameObject.AddComponent<Port41Round20TouchInput>();
        var previous = module.inputOverride;
        module.inputOverride = feed;
        events.SendMessage("OnApplicationFocus", true);
        try
        {
            var rules = controller.Rules;
            int x = rules.Position.x;
            yield return Tap(WalnutTetris.WalnutTetrisText.left);
            Require(rules.Position.x == x - 1, $"R98 a touch on the left HUD button moves the piece from {x} to {x - 1}. Observed {rules.Position.x}.");
            yield return Tap(WalnutTetris.WalnutTetrisText.right);
            Require(rules.Position.x == x, "R98 the right touch button restores the original column.");

            int y = rules.Position.y;
            yield return Tap(WalnutTetris.WalnutTetrisText.down);
            Require(rules.Position.y < y, "R98 the soft drop HUD button advances the piece down.");

            int version = rules.PieceVersion;
            yield return Tap(WalnutTetris.WalnutTetrisText.drop);
            yield return Wait(() => rules.PieceVersion > version && controller.AcceptsInput, "Walnut Tetris touch hard drop locks and replaces the piece");

            if (Enumerable.Range(0, rules.BlockCount).All(index =>
                rules.GetOffset(rules.PieceType, 0, index) == rules.GetOffset(rules.PieceType, 1, index)))
            {
                version = rules.PieceVersion;
                yield return Tap(WalnutTetris.WalnutTetrisText.drop);
                yield return Wait(() => rules.PieceVersion > version && controller.AcceptsInput, "Walnut Tetris gets a rotatable piece");
            }
            int rotation = rules.Rotation;
            yield return Tap(WalnutTetris.WalnutTetrisText.rotate);
            Require(rules.Rotation != rotation, "R98 the rotate HUD button turns a rotatable piece.");
        }
        finally
        {
            events.SendMessage("OnApplicationFocus", previousFocus);
            module.inputOverride = previous;
            Object.DestroyImmediate(feed);
        }

        yield return ReturnToTitle();
        Debug.Log("[R98 WALNUT LIVE PASS] Raycast touch input moves, rotates, soft-drops and locks the live piece.");

        IEnumerator Tap(string text)
        {
            var button = panel.GetComponentsInChildren<Button>().Single(item =>
                item.GetComponentInChildren<TMP_Text>().text == text);
            Canvas.ForceUpdateCanvases();
            var graphic = button.targetGraphic;
            var canvas = graphic.canvas.rootCanvas;
            var eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(eventCamera,
                graphic.rectTransform.TransformPoint(graphic.rectTransform.rect.center));
            var hits = new List<RaycastResult>();
            events.RaycastAll(new PointerEventData(events) { position = point }, hits);
            var first = hits.FirstOrDefault().gameObject;
            Require(first != null && first.transform.IsChildOf(button.transform),
                $"R98 touch {text} raycast hits {first?.name ?? "nothing"}.");

            // Process each synthetic phase with the scene's input module, without relying on batch-window focus timing.
            try
            {
                feed.Begin(point);
                module.Process();
                feed.End(point);
                module.Process();
            }
            finally { feed.Release(); }
            yield return null;
        }
    }

    private static IEnumerator VerifyDuoArchive()
    {
        const int duoId = 203;
        yield return EnterBoard(LevelType.Challenge, duoId);
        yield return Wait(() => FindChoice("铭记此刻") != null, "duo record selection");
        var board = Board.Instance;
        var manager = board.GetComponent<ShootingManager>();
        Require(manager != null && manager.IsDuoMode && manager.maxStage == 3,
            "R98 Rogue Shooting Duo opens with its three stages.");
        Select(FindChoice("铭记此刻"), "铭记此刻");
        yield return Wait(() => GameAPP.theGameStatus == 0, "duo recording battle");
        manager.GetNewPlant(PlantType.Peashooter);
        Require(manager.TryGetPlant(PlantType.Peashooter, out var plant) && manager.CurrentRecord != null,
            "R98 the first live duo plant starts recording.");
        yield return null;
        board.createPlant.SetPlant(2, 0, plant.thePlantType, plant.gameObject, isFreeSet: true);
        manager.RecordPlantMove(plant);
        Invoke(manager, "FinishRecord");
        string savePath = EvolutionSaveProfiles.Current.LegacySaves().FilePath("shootingRecords.json");
        Require(File.Exists(savePath), "R98 the duo archive writes into the active save profile.");
        Require(manager.DuoRecords.Count == 1 && manager.DuoRecords[0].movings.Count == 2
            && manager.DuoRecords[0].movings[1].theColumn == 2, "R98 the archive preserves the starter and its recorded move.");
        yield return ReturnToTitle();

        yield return EnterBoard(LevelType.Challenge, duoId);
        yield return Wait(() => FindChoice("双人成行") != null, "duo replay selection");
        manager = Board.Instance.GetComponent<ShootingManager>();
        Require(manager.DuoRecords.Count == 1 && manager.DuoRecords[0].basicPlant == PlantType.Peashooter,
            "R98 another board reloads the recorded run from disk.");
        Select(FindChoice("双人成行"), "双人成行");
        yield return Wait(() => FindChoice("记录 1") != null, "saved run displayed in the duo chooser");
        Select(FindChoice("记录 1"), "记录 1");
        yield return Wait(() => GameAPP.theGameStatus == 0 && manager.DuoPartnerRecord != null, "selected partner enters the battle");
        manager.GetNewPlant(PlantType.SunFlower);
        yield return Wait(() => Board.Instance.GetComponentsInChildren<Plant>().Any(partner =>
            manager.IsDuoPartner(partner) && partner.thePlantType == (int)PlantType.Peashooter && partner.thePlantColumn == 2),
            "duo partner replays its saved movement");
        Require(manager.CurrentRecord == null && Mathf.Approximately(manager.BaseHealthMulitpier, 8f),
            "R98 duo replay applies its two-player balance and leaves the source record intact.");
        Require(manager.DeleteDuoRecord(manager.DuoPartnerRecord) && manager.DuoRecords.Count == 0,
            "R98 the loaded archive supports deletion.");
        yield return ReturnToTitle();

        Debug.Log("[R98 DUO LIVE PASS] Active-profile save, independent reload, partner movement replay and deletion.");
    }

    private static IEnumerator VerifySceneRoundTrip()
    {
        var main = Object.FindObjectOfType<MainMenu>();
        Require(SceneManager.GetActiveScene().path == LegacyScene && main != null && main.toNewPvz != null
            && main.toNewPvz.isActiveAndEnabled, "R98 the legacy title has the NewPVZ button.");
        main.toNewPvz.clickEvent.Invoke();
        yield return Wait(() => SceneManager.GetActiveScene().path == NewScene
            && NewPVZ.GameAPP.UIManager?.Current is NewPVZ.MainMenu, "NewPVZ scene and title");
        Require(SceneManager.GetActiveScene().buildIndex == 1 && GameAPP.gameAPP == null
            && NewPVZ.GridManager.Instance != null && NewPVZ.GameAPP.levelManager != null
            && NewPVZ.GameAPP.audioManager != null, "R98 Scene 1 owns its managers, grid and audio.");

        var newCatalog = NewPVZ.EntityManager.Instance;
        Require(newCatalog.plantPrefabs.Count == 29 && newCatalog.plantDatas.Count == 29
            && newCatalog.zombiePrefabs.Count == 11 && newCatalog.bulletPrefabs.Count == 7,
            "R98 NewPVZ loads its exact-case entity data and prefabs.");
        Require(newCatalog.plantDatas[NewPVZ.PlantType.Chomper].entityComponents.Any(component => component is NewPVZ.ChomperComponent),
            "R98 NewPVZ deserializes Chomper behavior data.");
        Require(newCatalog.plantDatas[NewPVZ.PlantType.LoonNut].entityComponents.Any(component => component is NewPVZ.LoonNutComponent),
            "R98 NewPVZ deserializes Loon Nut behavior data.");
        var newTitle = (NewPVZ.MainMenu)NewPVZ.GameAPP.UIManager.Current;
        newTitle.adventure.OnPointerClick(null);
        yield return Wait(() => NewPVZ.GameAPP.UIManager.Current is NewPVZ.AdventureMenu, "NewPVZ adventure menu resources");
        NewPVZ.GameAPP.UIManager.Pop();
        Require(newTitle.toNormalPvz != null && newTitle.toNormalPvz.isActiveAndEnabled, "R98 Scene 1 has a return button.");
        newTitle.toNormalPvz.OnPointerClick(null);
        yield return Wait(() => SceneManager.GetActiveScene().path == LegacyScene
            && SceneManager.GetActiveScene().buildIndex == 0
            && GameAPP.gameAPP != null && Object.FindObjectOfType<MainMenu>() != null, "return to the legacy scene and title");
        Require(Object.FindObjectOfType<NewPVZ.GameAPP>() == null && Board.Instance == null,
            "R98 the returned title owns the active scene.");
        Debug.Log("[R98 SCENES LIVE PASS] level0 → NewPVZ level1 → level0 through the authored menu buttons.");
    }

    private static IEnumerator EnterBoard(LevelType type, int level)
    {
        UIMgr.EnterGame((int)type, level);
        yield return Wait(() => Board.Instance != null && InGameUI.Instance != null, $"board {type}/{level}");
        Board.Instance.boardTag.disableSummonZombie = true;
        yield return Wait(() => GameAPP.theGameStatus is (int)GameAPP.GameStatus.Selecting
            or (int)GameAPP.GameStatus.InGame or (int)GameAPP.GameStatus.Pause
            || FindChoice("1轮") != null, $"board {type}/{level} reached selection or play");
        if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting)
            InGameUI.Instance.OnStartBattleButtonClick();
    }

    private static IEnumerator ReturnToTitle()
    {
        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "legacy title restored");
    }

    private static IEnumerator Wait(Func<bool> condition, string description) =>
        Port41Round23FullParityTests.WaitFor(condition, "R98 " + description, 18f);

    private static MultipleChoiceMenu FindChoice(string title) =>
        Object.FindObjectsOfType<MultipleChoiceMenu>().FirstOrDefault(menu => menu.optionDatas.Any(option => option.title == title));

    private static void Select(MultipleChoiceMenu menu, string title)
    {
        menu.optionDatas.Single(option => option.title == title).call();
        if (menu != null && menu.isActiveAndEnabled) menu.PopMenu();
    }

    private static T Place<T>(Board board, PlantType id, int column, int row) where T : Plant
    {
        var obj = board.createPlant.SetPlant(column, row, (int)id, isFreeSet: true);
        Require(obj != null && obj.GetComponent<T>() != null, $"R98 cannot place {id} at {column}/{row}.");
        return obj.GetComponent<T>();
    }

    private static Zombie Spawn(Board board, ZombieType id, int row, int column)
    {
        float x = board.SceneLayout?.WorldX(column) ?? Lawnf.GetBoxXFromColumn(column);
        var obj = board.createZombie.SetZombie(0, row, (int)id, x);
        Require(obj != null && obj.TryGetComponent<Zombie>(out _), $"R98 cannot spawn {id} in row {row}.");
        return obj.GetComponent<Zombie>();
    }

    private static void ClearCombatants(Board board)
    {
        foreach (var plant in board.GetComponentsInChildren<Plant>(true))
            if (plant != null) Object.DestroyImmediate(plant.gameObject);
        foreach (var zombie in board.GetComponentsInChildren<Zombie>(true))
            if (zombie != null) Object.DestroyImmediate(zombie.gameObject);
        foreach (var bullet in board.bulletArray.ToArray())
            if (bullet != null) Object.DestroyImmediate(bullet.gameObject);
    }

    private static void DetonateZombieCherry(Board board, Plant target)
    {
        var obj = new GameObject("R98 zombie cherry blast");
        obj.transform.SetParent(board.transform);
        obj.transform.position = target.shadow.transform.position;
        var blast = obj.AddComponent<BombCherry>();
        blast.isFromZombie = true;
        blast.targetPlant = target.gameObject;
        blast.bombRow = target.thePlantRow;
        Physics2D.SyncTransforms();
        Invoke(blast, "Detonate");
        Object.DestroyImmediate(obj);
    }

    private static void Invoke(MonoBehaviour receiver, string name, params object[] arguments)
    {
        var method = receiver.GetType().GetMethods(InstanceMethods)
            .SingleOrDefault(candidate => candidate.Name == name && candidate.GetParameters().Length == arguments.Length);
        Require(method != null, $"R98 missing {receiver.GetType().Name}.{name}.");
        method.Invoke(receiver, arguments);
    }
}
