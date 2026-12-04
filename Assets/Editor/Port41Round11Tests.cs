using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Damage;
using PlaceRule;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

public static class Port41Round11Tests
{
    private static readonly Regex EmptyMethod = new Regex(
        @"\b(?:public|private|protected|internal)\s+(?:(?:override|virtual|static|sealed|new|unsafe|async|extern)\s+)*[\w.<>,?\[\] ]+?\s+(\w+)\s*\([^;{}]*\)\s*\{\s*\}");

    public static void TestE14()
    {
        TestDataAndTypeConfiguration();
        TestDamageCalculator();
        TestPlacement();
        TestTmpReferences();
        TestBulletMovement();
        TestTouchGesture();
        Debug.Log("[E14 FOUNDATION PASS] Data, damage, placement, fixed TMP references, bullet movement and gesture classification.");
        VerifyW8Completeness();
        Debug.Log("[E14 PASS] E14 engineering checks passed.");
    }

    public static IEnumerator RunLive() => Port41Round4PlayRunner.RunSuites(11,
        ("Damage and lifecycle", DamageAndLifecycle()),
        ("Projectile interactions", TestProjectilesLive()),
        ("Touch and HUD", TestTouchLive()),
        ("W8 implementation gate", LiveImplementationGate()));

    private static void TestDataAndTypeConfiguration()
    {
        var plants = Resources.LoadAll<PlantDataAsset>("data/plants");
        var zombies = Resources.LoadAll<ZombieDataAsset>("data/zombies");
        Require(plants.Length == 784 && zombies.Length == 244, "E14 expected 784 plant and 244 zombie data assets.");
        foreach (var plant in plants)
            Require(TypeConfiguration.TryGetPlantAsset(plant.PlantTypeId, out var loaded) && loaded == plant,
                $"E14 plant configuration ID {plant.PlantTypeId} must resolve to its asset.");
        foreach (var zombie in zombies)
            Require(TypeConfiguration.TryGetZombieAsset(zombie.ZombieTypeId, out var loaded) && loaded == zombie,
                $"E14 zombie configuration ID {zombie.ZombieTypeId} must resolve to its asset.");

        var doubleBox = TypeConfiguration.GetPlants(PlantCategory.DoubleBoxPlants);
        var purple = TypeConfiguration.GetPlants(PlantCategory.PurplePlants);
        var bosses = TypeConfiguration.GetZombies(ZombieCategory.BossZombies);
        Require(doubleBox.Contains(1120) && doubleBox.Contains(1169) && !doubleBox.Contains(0)
            && purple.Contains(1120) && bosses.Contains(44) && bosses.Contains(46) && bosses.Contains(339),
            "E14 representative double-box, purple and boss classifications.");
        foreach (var pair in new[] { (land: 0, water: 11), (land: 2, water: 12), (land: 4, water: 13), (land: 209, water: 239) })
            Require(TypeConfiguration.ToWater.TryGetValue(pair.land, out int water) && water == pair.water
                && TypeConfiguration.ToLand.TryGetValue(pair.water, out int land) && land == pair.land,
                $"E14 amphibious conversion {pair.land} <-> {pair.water}.");
    }

    private static double Damage(DamageCalculator calculator, DamageType type = DamageType.Normal)
    {
        var context = new DamageContext { damage = 100, damageType = type };
        calculator.CalculateDamage(ref context);
        return context.damage;
    }

    private static DamageCalculator Travel(int id, bool boss = false, Func<float> clock = null)
    {
        var calculator = new DamageCalculator();
        calculator.InitCalculator(boss, value => value == id, null, null, clock);
        return calculator;
    }

    private static bool Near(double current, double expected) => Math.Abs(current - expected) < 0.01;

    private static void TestDamageCalculator()
    {
        Require(Near(Damage(Travel(1009)), 120), "E14 precision travel bonus.");
        Require(Near(Damage(Travel(5000, true)), 200) && Near(Damage(Travel(5000)), 100), "E14 giant-killer must apply only to bosses.");
        var corruption = Travel(2007);
        Require(Near(Damage(corruption), 100) && Near(Damage(corruption), 105)
            && Near(Damage(corruption), 110), "E14 independent corruption stacks.");
        float clock = 0.5f;
        var overload = Travel(2006, clock: () => clock);
        Require(Near(Damage(overload), 550), "E14 linear overload segment.");
        clock = 2.5f;
        Require(Near(Damage(overload), 100 * (1 + 9 * (1 + Mathf.Log(2f)))), "E14 logarithmic overload segment.");
        var single = new DamageCalculator();
        single.InitCalculator(false, null, key => key == 0, null);
        Require(Near(Damage(single), 200), "E14 single-plant bonus registration.");
        var squash = new DamageCalculator();
        squash.InitCalculator(false, null, null, (level, result) => level == 26 && result == 2);
        Require(Near(Damage(squash, DamageType.Squash), 120) && Near(Damage(squash), 100),
            "E14 squash bonus must filter by damage type.");
    }

    private static void TestPlacement()
    {
        var root = new GameObject("E14 inactive rule board");
        root.SetActive(false);
        var previousBoard = Board.Instance;
        var random = UnityEngine.Random.state;
        try
        {
            var board = root.AddComponent<Board>();
            Board.Instance = board;
            Require(PlaceManager.CanPlace(3, 0, 0) && !PlaceManager.CanPlace(-1, 0, 0),
                "E14 placement manager uses the actual board and rejects invalid coordinates.");
            var unit = new GameObject("E14 placement probe");
            unit.transform.SetParent(root.transform, false);
            var plant = unit.AddComponent<Plant>();
            board.plantArray[0] = unit;
            var overlap = new DoubleBoxOverlapRule();
            var candidate = GridSystem.GetOrCreate(board).GetGrid(1, 0);
            Require(overlap.Check(board, candidate, 0), "E14 ordinary plant in previous column cannot block its neighbor.");
            plant.thePlantType = 1120;
            Require(!overlap.Check(board, candidate, 0), "E14 double-box plant occupies its right-hand neighbor.");
            var grid = new BoardGrid(2, 0) { boxType = BoxType.Roof };
            var roof = new RoofRule();
            Require(!roof.Check(board, grid, 0), "E14 roof requires a pot for a regular plant.");
            plant.thePlantType = 27;
            grid.AddPlant(plant);
            Require(roof.Check(board, grid, 0), "E14 roof pot supports a regular plant.");
            grid.ClearPlants();
            grid.boxType = BoxType.Stone;
            Require(!new StoneRule().Check(board, grid, 0), "E14 stone blocks an ordinary plant.");
            grid.boxType = BoxType.Grass;
            plant.thePlantType = 1169;
            grid.AddPlant(plant);
            Require(!new BigPumpkinRule().Check(board, grid, 0), "E14 large pumpkin owns its layer.");
            grid.ClearPlants();
            plant.thePlantType = 14;
            grid.AddPlant(plant);
            Require(new MixBombRule().Check(board, grid, 0), "E14 fusion bomb resolves a registered trigger in the cell.");

            grid.ClearPlants();
            plant.thePlantType = 0;
            grid.AddPlant(plant);
            int previousRecipe = MixData.data[0, 256];
            try
            {
                MixData.data[0, 256] = 1;
                Require(new PresentRule().Check(board, grid, 256), "E14 present uses a valid directed recipe.");
            }
            finally { MixData.data[0, 256] = previousRecipe; }

            var obstacleObject = new GameObject("E14 grid obstacle");
            obstacleObject.transform.SetParent(root.transform, false);
            var obstacle = obstacleObject.AddComponent<GridItem>();
            board.griditemArray[0] = obstacleObject;
            obstacle.theItemColumn = grid.theColumn;
            obstacle.theItemRow = grid.theRow;
            obstacle.itemType = 7;
            var blocker = new GridItemRule();
            Require(!blocker.Check(board, grid, 0) && blocker.Check(board, grid, 239),
                "E14 grave blocks ordinary plants and permits the grave-removal unit.");
            obstacle.itemType = 1;
            Require(!blocker.Check(board, grid, 0), "E14 crater blocks ordinary planting.");
            obstacle.itemType = 3;
            Require(blocker.Check(board, grid, 0), "E14 ladder does not block planting.");
        }
        finally
        {
            Board.Instance = previousBoard;
            UnityEngine.Random.state = random;
            Object.DestroyImmediate(root);
        }
    }

    private static void TestTmpReferences()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/fzcq_DynamicFallback.asset");
        Require(font != null && font.material != null, "E14 shared dynamic fallback font and atlas material.");
        var paths = new[]
        {
            "griditem/Brain.prefab", "board/SeedBank.prefab",
            "Port41/Zombies_W5/HypnoJalapenoPickaxeZombie/HypnoJalapenoPickaxeZombie.prefab",
            "Port41/Zombies_W5/PickaxeZombie/PickaxeZombie.prefab",
            "Port41/Zombies_W7/Pickaxe_a/Pickaxe_a.prefab",
            "Port41/Zombies_W7/Pickaxe_b/Pickaxe_b.prefab",
            "Port41/Zombies_W7/Pickaxe_c/Pickaxe_c.prefab"
        };
        foreach (var path in paths)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/" + path);
            Require(prefab != null && prefab.GetComponentsInChildren<TMP_Text>(true).Any(
                text => text.font == font && text.fontSharedMaterial == font.material),
                $"E14 expected explicit TMP font and matching atlas material on {path}.");
        }
    }

    private static IEnumerator DamageAndLifecycle()
    {
        using var lawn = new Port41Round8BattleFixture();
        var zombie = lawn.Spawn(0, 1, 5f);
        zombie.theHealth = zombie.theMaxHealth = 1000;
        zombie.EnsureDamageCalculator().Add(CalculatorType.TravelBuff_精准打击, new SimpleCalculator(0.2f));
        zombie.TakeDamage(0, 100);
        Require(Mathf.Abs(zombie.theHealth - 880) <= 1, "E14 live damage enters the real calculator.");
        var pot = lawn.Place(5005, 2, 0) as DragonPot;
        Require(pot != null && pot.isPot && pot.isShort, "E14 established pot flags at placement.");
        pot.thePlantHealth = pot.thePlantMaxHealth / 2;
        pot.Recover(pot.thePlantMaxHealth);
        Require(pot.thePlantHealth == pot.thePlantMaxHealth, "E14 full recovery uses the normal heal path.");
        var cherryCompanion = lawn.Place(1001, 2, 0);
        cherryCompanion.thePlantHealth = 1;
        float companionSpeed = cherryCompanion.thePlantSpeed;
        pot.RecoverAll();
        Require(cherryCompanion.thePlantHealth == Mathf.Min(cherryCompanion.thePlantMaxHealth, 1 + pot.thePlantMaxHealth / 3)
            && cherryCompanion.thePlantSpeed > companionSpeed,
            "E14 DragonPot RecoverAll heals CherryBomb descendants on its tile and buffs Peashooter lineage speed.");
        yield return null;
        Debug.Log("[E14 LIVE FOUNDATION PASS] Actual Board damage integration and normal recovery.");
    }

    private static void TestBulletMovement()
    {
        int direction = 1;
        int bounces = 2;
        Require(BulletMovement.TryAdvanceInLane(9f, 3f, -10f, 10f, ref direction, ref bounces, out float x)
            && Near(x, 8f) && direction == -1 && bounces == 1, "E14 projectile consumes one reflection and continues.");
        bounces = 0;
        Require(!BulletMovement.TryAdvanceInLane(x, 30f, -10f, 10f, ref direction, ref bounces, out x)
            && Near(x, -10f), "E14 exhausted projectile ends at the lane boundary.");
    }

    private sealed class TouchProbe : ITouchSkillTarget
    {
        public int Taps;
        public int Holds;
        public int Drags;
        public int Releases;
        public int Cancellations;
        public Vector2 FinalPosition;
        public void OnTouchTap(Vector2 point) => Taps++;
        public bool OnTouchLongPress(Vector2 point) { Holds++; return true; }
        public void OnTouchAimDrag(Vector2 point) => Drags++;
        public void OnTouchAimRelease(Vector2 point) { Releases++; FinalPosition = point; }
        public void OnTouchAimCancel() => Cancellations++;
    }

    private static void TestTouchGesture()
    {
        var gesture = new TouchSkillGesture();
        var target = new TouchProbe();
        var start = Vector2.zero;
        var goal = new Vector2(46f, 18f);
        Require(!gesture.Begin(1, 0f, start, start, target, true), "E14 HUD rejects world capture.");
        Require(gesture.Begin(1, 0f, start, start, target, false), "E14 clear lawn begins a gesture.");
        gesture.End(1, 0.1f, start, start, false);
        Require(target.Taps == 1 && target.Holds == 0, "E14 short tap is exclusive.");

        gesture.Begin(1, 0f, start, start, target, false);
        gesture.Move(1, 0.34f, start, start, false);
        Require(!gesture.IsAiming, "E14 hold requires 0.35 seconds.");
        gesture.Move(1, TouchSkillGesture.HoldSeconds, start, start, false);
        Require(gesture.IsAiming && target.Holds == 1, "E14 hold at threshold acquires aim.");
        gesture.Move(1, 0.5f, goal, goal, false);
        gesture.End(1, 0.6f, goal, goal, false);
        Require(target.Drags > 0 && target.Releases == 1 && target.FinalPosition == goal && target.Taps == 1,
            "E14 aim commits at the release position.");

        gesture.Begin(1, 0f, start, start, target, false);
        gesture.Move(1, 0.4f, start, start, false);
        gesture.Cancel();
        gesture.End(1, 0.5f, goal, goal, false);
        Require(!gesture.IsAiming && target.Cancellations == 1 && target.Releases == 1,
            "E14 the remaining finger cannot commit after cancellation.");
        gesture.Begin(1, 0f, start, start, target, false);
        gesture.Move(1, 0.4f, start, start, false);
        gesture.End(1, 0.5f, goal, goal, true);
        Require(target.Cancellations == 2 && target.Releases == 1, "E14 release over HUD cancels aim.");
    }

    private static IEnumerator TestProjectilesLive()
    {
        using var lawn = new Port41Round8BattleFixture();
        var first = lawn.Spawn(0, 0, 5f);
        var second = lawn.Spawn(0, 0, 7f);
        var anotherLane = lawn.Spawn(0, 1, 5f);
        foreach (var zombie in new[] { first, second, anotherLane }) zombie.theHealth = zombie.theMaxHealth = 1000;
        var origin = new Vector3(-3f, 0.5f, 1f);
        var piercing = BulletHelper.Spawn<Bullet_pierce>(0, origin, 0, damage: 20);
        Require(piercing != null, "E14 compatible projectile template spawns through the live factory.");
        piercing.maxDistinctHits = 2;
        var primary = first.GetComponent<Collider2D>();
        Require(piercing.TryImpact(primary) && Near(first.theHealth, 980), "E14 first piercing impact deals damage.");
        Require(!piercing.TryImpact(primary) && !piercing.TryImpact(anotherLane.GetComponent<Collider2D>()),
            "E14 piercing deduplication and lane filtering.");
        Require(piercing.TryImpact(second.GetComponent<Collider2D>()) && piercing.hitTimes == 2
            && piercing.hasHitTarget && Near(second.theHealth, 980),
            "E14 distinct targets consume the hit budget and retire the projectile.");

        var track = BulletHelper.Spawn<Bullet_magicTrack>(0, origin, 0, damage: 20);
        Require(track != null, "E14 homing projectile uses the same factory.");
        float deadline = Time.realtimeSinceStartup + 1f;
        while (track != null && track.zombie == null && Time.realtimeSinceStartup < deadline) yield return null;
        Require(track != null && track.zombie != null, "E14 homing projectile must acquire a live target.");
        var lost = track.zombie.GetComponent<Zombie>();
        int status = lost.theStatus;
        lost.theStatus = 1;
        deadline = Time.realtimeSinceStartup + 1f;
        while (track != null && track.zombie == lost.gameObject && Time.realtimeSinceStartup < deadline) yield return null;
        Require(track != null && track.zombie != null && track.zombie != lost.gameObject,
            "E14 homing projectile reselects a target after losing it.");
        lost.theStatus = status;

        var bounce = BulletHelper.Spawn<Bullet_zombieBlock>(0, new Vector3(0.95f, -2f, 1f), 2);
        var doubleBounce = BulletHelper.Spawn<Bullet_zombieBlock2>(0, new Vector3(0.95f, -2.5f, 1f), 3);
        Require(bounce != null && doubleBounce != null, "E14 both bounce types use the shared runtime path.");
        bounce.leftEdge = doubleBounce.leftEdge = -1f;
        bounce.rightEdge = doubleBounce.rightEdge = 1f;
        deadline = Time.realtimeSinceStartup + 0.5f;
        while (bounce != null && bounce.transform.position.x >= 0.9f && Time.realtimeSinceStartup < deadline) yield return null;
        Require(bounce != null && bounce.transform.position.x < 0.9f, "E14 reflected projectile moves in the opposite direction.");
        Debug.Log("[E14 PROJECTILES LIVE PASS] Piercing, homing retargeting and ricochet on the live board.");
    }

    private static IEnumerator TestTouchLive()
    {
        using var lawn = new Port41Round8BattleFixture();
        var ui = new GameObject("E14 HUD", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(EventSystem));
        var canvas = ui.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var overlay = new GameObject("E14 HUD button", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(ui.transform, false);
        var rect = overlay.GetComponent<RectTransform>();
        rect.anchorMin = rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.anchorMax = Vector2.one;
        try
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            Vector2 screen = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Require(!TouchSkillRouter.IsPointerOverUI(4, screen, out _), "E14 decorative Graphic does not intercept the lawn.");
            overlay.AddComponent<Button>().targetGraphic = overlay.GetComponent<Image>();
            Require(TouchSkillRouter.IsPointerOverUI(4, screen, out var hit) && hit == overlay, "E14 actual GraphicRaycaster blocks HUD touches.");
            overlay.SetActive(false);
            var pot = GridItem.Spawn(3, 0, 4) as ScaryPot;
            Require(pot != null, "E14 actual pot actor.");
            var collider = pot.GetComponentInChildren<Collider2D>();
            var resolve = typeof(TouchSkillRouter).GetMethod("FindTarget", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var skill = resolve?.Invoke(null, new object[] { collider }) as ITouchSkillTarget;
            Require(skill != null, "E14 the pot exposes its existing tap action through the router.");
            pot.thePlantType = -1;
            pot.theZombieType = -1;
            bool opened = false;
            pot.Opened += _ => opened = true;
            Vector2 point = pot.transform.position;
            var press = new TouchSkillGesture();
            Require(press.Begin(4, 0f, screen, point, skill, false), "E14 real pot press begins.");
            press.End(4, 0.1f, screen, point, false);
            float potDeadline = Time.realtimeSinceStartup + 2f;
            while (!opened && Time.realtimeSinceStartup < potDeadline) yield return null;
            Require(opened, "E14 the tap reaches the existing grid actor.");
        }
        finally { Object.DestroyImmediate(ui); }
        Debug.Log("[E14 TOUCH LIVE PASS] HUD raycast blocks input and a lawn tap opens a real pot.");
    }

    private static IEnumerator LiveImplementationGate()
    {
        VerifyW8Completeness();
        yield break;
    }

    private static void VerifyW8Completeness()
    {
        string root = Path.Combine(Application.dataPath, "Scripts", "Port41_W8");
        var counts = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Select(path => EmptyMethod.Matches(File.ReadAllText(path)).Count)
            .Where(count => count > 0).ToArray();
        int remaining = counts.Sum();
        Debug.Log($"[E14 W8 AUDIT] {counts.Length} scripts, {remaining} empty methods.");
        Require(remaining == 0, $"E14 milestone incomplete: {remaining} W8 empty methods remain in {counts.Length} scripts.");
    }
}
