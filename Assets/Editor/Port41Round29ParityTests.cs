using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GameLevel;
using UnityEngine;
using UnityEngine.UI;
using static Port41EngineeringTests;
using static Port41Round23FullParityTests;
using PlantType = MixData.PlantType;

public static class Port41Round29ParityTests
{
    private const float FootTolerance = 0.15f;
    private const int ObservationFrames = 180;

    public static void Run()
    {
        CheckAnimationMotion();
        Port41Round29MenuTests.Run();
        Debug.Log("[E32 PASS] Live-playtest parity contracts for battle, menus, modals, options and MaLiang.");
    }

    public static IEnumerator RunLive()
    {
        string gallery = Environment.GetEnvironmentVariable("PORT41_E32_CAPTURE_ROOT")
            ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../Codex_Runs/R29_Screenshots"));
        return Port41Round22ModeTests.Flatten(RunGallery(29, gallery, RunCampaign, includeParityScreens: false));
    }

    private static IEnumerator RunCampaign(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        IEnumerator Steps(IEnumerator run) => Port41Round22ModeTests.Flatten(run);
        yield return Port41Round4PlayRunner.RunSuites(29,
            ("Day root motion, touch planting and real pea impacts", Steps(CheckBattle(camera, input, capture, pool: false))),
            ("Pool root motion, touch planting and real pea impacts", Steps(CheckBattle(camera, input, capture, pool: true))),
            ("Authentic menus, safe modals, topmost toasts and MaLiang", Steps(Port41Round29MenuTests.RunLive(camera, input, capture))));
    }

    private static void CheckAnimationMotion()
    {
        string scriptRoot = Path.Combine(Application.dataPath, "Scripts");
        var animatorMove = new Regex(@"\bprotected\s+(?:override|virtual)\s+void\s+OnAnimatorMove\s*\(\s*\)");
        var positionWrite = new Regex(@"(?:base\.)?transform\.position\s*([+\-]?=)\s*([^;]+);");
        var horizontal = new Regex(@"^new\s+Vector3\s*\(\s*(?:delta\.x|dir\s*\*\s*theSpeed\s*\*\s*Time\.deltaTime\s*\*\s*0\.5f)\s*,\s*0f\s*,\s*0f\s*\)$");
        var towerStride = new Regex(@"^Vector3\.right\s*\*\s*_accumulatedRootMotionDelta\.x$");
        var ghostPositionWrite = new Regex(@"\bplantShadow\.transform\.position\s*=(?!=)");
        string mousePath = Path.Combine(scriptRoot, "Others/Mouse.cs");
        int callbacks = 0;
        int physicsNoopCallbacks = 0;
        foreach (string path in Directory.EnumerateFiles(scriptRoot, "*.cs", SearchOption.AllDirectories))
        {
            string source = File.ReadAllText(path);
            Require(path == mousePath || !ghostPositionWrite.IsMatch(source),
                $"E32 {Path.GetFileName(path)} leaves positioning of the shared plant preview to Mouse.");
            Match callback = animatorMove.Match(source);
            if (!callback.Success) continue;
            string body = MethodBody(source, callback.Index);
            string fileName = Path.GetFileName(path);
            if ((fileName is "DriverZombie.cs" or "ProjectileZombie.cs" or "GargantuarDolphin.cs" or "UltimateFootballDrownBoss.cs")
                && Regex.Replace(body, @"//[^\r\n]*", string.Empty).Trim().Length == 0)
            {
                physicsNoopCallbacks++;
                continue;
            }
            callbacks++;
            var writes = positionWrite.Matches(body);
            bool usesLayoutCorner = fileName == "ZombieCompatPartial.cs"
                && body.Contains("if (targetCorner != null && targetCorner.HasLayoutCell)");
            Require(writes.Cast<Match>().All(write => write.Groups[1].Value == "+="
                && (horizontal.IsMatch(write.Groups[2].Value.Trim())
                    || (usesLayoutCorner && towerStride.IsMatch(write.Groups[2].Value.Trim()))))
                && !body.Contains("ApplyBuiltinRootMotion") && !body.Contains("anim.rootPosition")
                && !body.Contains("transform.Translate")
                && (body.Contains("MoveYUpdate()") || body.Contains("base.OnAnimatorMove()")),
                $"E32 {fileName} takes horizontal root motion and uses the shared row correction.");
        }
        Require(callbacks == 15 && physicsNoopCallbacks == 4,
            $"E32 audits the base, 14 subclass root-motion callbacks and 4 physics/scripted-motion empty overrides, found root={callbacks}, physics={physicsNoopCallbacks}.");
        string shared = File.ReadAllText(Path.Combine(scriptRoot, "Port41_M11b_Helpers/ZombieCompatPartial.cs"));
        string correction = MethodBody(shared, shared.IndexOf("void MoveYUpdate()", StringComparison.Ordinal));
        string airborne = MethodBody(shared, shared.IndexOf("bool IsInAirborneOrJumpTransition()", StringComparison.Ordinal));
        string jackboxA = File.ReadAllText(Path.Combine(scriptRoot, "Port41_W7/Zombies/Jackbox_a.cs"));
        Require(correction.Contains("shadow.transform.position.y") && correction.Contains("GetLandY(footX, theZombieRow)")
            && correction.Contains("inWater ? 0.3f") && correction.Contains("IsInAirborneOrJumpTransition()")
            && airborne.Contains("Jackbox_b && theStatus == 20")
            && MethodBody(jackboxA, jackboxA.IndexOf("void FixedUpdate()", StringComparison.Ordinal)).Contains("theStatus != 20"),
            "E32 ground correction uses shadow position, lane height, water offset and jump transition guards including Jackbox_b.");
        string mouse = File.ReadAllText(mousePath);
        Require(ghostPositionWrite.Matches(mouse).Count == 4
            && MethodBody(mouse, mouse.IndexOf("void PlantPreviewUpdate()", StringComparison.Ordinal))
                .Contains("theBoxYofMouse + 0.7f"),
            "E32 the preview has one placement owner and its normal lawn ghost uses the +0.7 offset.");

        Port41ContentBootstrap.ForceRegisterInEditorOrTests();
        foreach (ZombieType type in new[] { ZombieType.KirovZombie, ZombieType.SuperKirov, ZombieType.Kirov_a, ZombieType.Kirov_b })
        {
            var prefab = GameAPP.zombiePrefab[(int)type];
            var box = prefab != null ? prefab.GetComponent<BoxCollider2D>() : null;
            Require(box != null && box.isTrigger && box.enabled && box.size.x > 0f && box.size.y > 0f,
                $"E32 {type} has a valid enabled trigger BoxCollider2D on its registered prefab root.");
        }
        Debug.Log($"[E32 MOTION PASS] {callbacks} root-motion callbacks, {physicsNoopCallbacks} physics-driven overrides, foot correction and four airship colliders.");
    }

    private static string MethodBody(string source, int start)
    {
        Require(start >= 0, "E32 source audit could not find the expected method.");
        int open = source.IndexOf('{', start);
        Require(open >= 0, "E32 source audit could not find the method body.");
        int depth = 1;
        for (int i = open + 1; i < source.Length; i++)
        {
            if (source[i] == '{') depth++;
            if (source[i] == '}' && --depth == 0) return source.Substring(open + 1, i - open - 1);
        }
        throw new InvalidOperationException("E32 source audit could not find the end of the method.");
    }

    private static IEnumerator CheckBattle(Camera camera, Port41Round20TouchInput input, Action<string> capture, bool pool)
    {
        yield return ReturnToTitle();
        int level = pool ? (int)AdvantureLevel.Pool1 : 1;
        yield return EnterBattle(LevelType.Advanture, level, camera, input);
        Board board = Board.Instance;
        var mouse = board.GetComponent<Mouse>();
        Require(mouse != null && board.roadNum == (pool ? 6 : 5) && board.IsPool == pool,
            $"E32 loads the real {(pool ? "Pool" : "Day")} lawn and pointer (rows={board.roadNum}, pool={board.IsPool}).");

        var roster = pool
            ? new[] { ZombieType.PolevaulterZombie, ZombieType.ImpZombie, ZombieType.NormalZombie,
                ZombieType.ConeZombie, ZombieType.HorseBoss, ZombieType.NormalZombie }
            : new[] { ZombieType.NormalZombie, ZombieType.ConeZombie, ZombieType.PolevaulterZombie,
                ZombieType.ImpZombie, ZombieType.HorseBoss };
        var grounded = new Zombie[roster.Length];
        var samples = new int[roster.Length];
        for (int row = 0; row < roster.Length; row++)
            grounded[row] = Spawn(board, roster[row], row, 6.9f);
        var balloon = Spawn(board, ZombieType.BalloonZombie, 1, 8.4f);
        var airship = Spawn(board, ZombieType.KirovZombie, pool ? 3 : 2, 8.6f);

        int hitRow = pool ? 2 : 0;
        const int column = 2;
        if (pool)
            Require(board.createPlant.SetPlant(column, hitRow, (int)PlantType.LilyPad, isFreeSet: true) != null,
                "E32 places a real Lily Pad on the Pool combat lane.");
        var hud = InGameUIMgr.Instance;
        var packet = hud.SeedBank.GetComponentsInChildren<CardUI>()
            .FirstOrDefault(card => card.theSeedType == (int)PlantType.Peashooter)
            ?? hud.CreateAndAddCard((int)PlantType.Peashooter, quick: true);
        Require(packet != null, "E32 has a real Peashooter seed packet.");
        board.theSun = Mathf.Max(board.theSun, 200);
        yield return null;
        yield return null;
        yield return Tap(input, camera, packet.GetComponent<Graphic>());
        Vector2 cell = board.SceneLayout != null ? board.SceneLayout.VisualCellCenter(column, hitRow)
            : new Vector2(mouse.GetBoxXFromColumn(column), 3.7f - (hitRow + 0.5f) * (pool ? 1.45f : 1.67f));
        var screen = (Vector2)camera.WorldToScreenPoint(cell);
        try
        {
            input.Begin(screen);
            yield return null;
            input.Move(screen);
            yield return null;
            yield return null;
            Require(mouse.plantShadow != null && mouse.theMouseRow == hitRow
                && Mathf.Abs(mouse.plantShadow.transform.position.y - (mouse.theBoxYofMouse + 0.7f)) < 0.005f,
                $"E32 {(pool ? "Pool" : "Day")} live touch ghost stays 0.7 above the selected box.");
            input.End(screen);
            yield return null;
        }
        finally { input.Release(); }

        var shooter = Lawnf.GetAllPlants(board).OfType<PeaShooter>()
            .FirstOrDefault(plant => plant.thePlantColumn == column && plant.thePlantRow == hitRow);
        Require(shooter != null,
            $"E32 the touch plants a Peashooter in its target lane {hitRow}.");
        var target = grounded[hitRow];
        int otherRow = pool ? 3 : 1;
        var adjacent = grounded[otherRow];
        long healthBefore = target.CurrentAllHealth;
        long adjacentHealthBefore = adjacent.CurrentAllHealth;
        int bulletsBefore = board.currentBulletNum;
        float captureDelta = Time.captureDeltaTime;
        float maxDrift = 0f;
        float samplePeaY = 0f;
        float maxPeaX = float.NegativeInfinity;
        bool sawPea = false;
        bool sawDamage = false;
        try
        {
            Time.captureDeltaTime = 1f / 60f;
            for (int frame = 0; frame < ObservationFrames || (frame < 280 && (!sawPea || !sawDamage)); frame++)
            {
                yield return null;
                foreach (var bullet in board.bulletArray)
                {
                    if (bullet == null || !(bullet is Pea) || bullet.isZombieBullet || bullet.theBulletRow != hitRow)
                        continue;
                    sawPea = true;
                    samplePeaY = bullet.transform.position.y;
                    maxPeaX = Mathf.Max(maxPeaX, bullet.transform.position.x);
                }
                sawDamage |= target != null && target.CurrentAllHealth < healthBefore;
                if (frame >= ObservationFrames) continue;
                for (int row = 0; row < grounded.Length; row++)
                {
                    Zombie actor = grounded[row];
                    if (actor == null || actor.theStatus == 1 || actor.isChangingRow || TypeMgr.IsAirborneZombie(actor)
                        || actor is PolevaulterZombie pole && (pole.polevaulterStatus == 1 || pole.theStatus == 3)
                        || actor is HorseBoss horse && horse.jumping)
                        continue;
                    Require(actor.theZombieRow == row && actor.shadow != null, $"E32 actor {roster[row]} retains lane {row} and its foot.");
                    Vector3 shadow = actor.shadow.transform.position;
                    float expected = mouse.GetLandY(shadow.x, row) + 0.1f + (actor.inWater ? 0.3f : 0f);
                    float drift = Mathf.Abs(shadow.y - expected);
                    maxDrift = Mathf.Max(maxDrift, drift);
                    samples[row]++;
                    Require(drift <= FootTolerance,
                        $"E32 {(pool ? "Pool" : "Day")} {roster[row]} row {row}, frame {frame}: foot y={shadow.y:F4}, target={expected:F4}.");
                }
            }
        }
        finally { Time.captureDeltaTime = captureDelta; }

        Require(samples.All(count => count >= 150),
            $"E32 all {grounded.Length} lanes are observed through the motion run, sample counts {string.Join(",", samples)}.");
        Require(!pool || (grounded[2] != null && grounded[2].inWater && grounded[3] != null && grounded[3].inWater),
            "E32 both real Pool water rows exercise water foot offsets.");
        Require(balloon != null && airship != null && TypeMgr.IsAirborneZombie(balloon) && TypeMgr.IsAirborneZombie(airship),
            "E32 Balloon and Kirov remain legitimate airborne targets instead of being clamped to the turf.");
        var hitBounds = target != null ? target.GetComponent<Collider2D>()?.bounds : null;
        Require(sawPea && sawDamage && adjacent != null && adjacent.CurrentAllHealth == adjacentHealthBefore,
            $"E32 a real pea projectile deals damage only in lane {hitRow} without hitting adjacent lane {otherRow}. "
            + $"pea={sawPea}, new bullets={board.currentBulletNum - bulletsBefore}, "
            + $"pea max x={maxPeaX:F3}, y={samplePeaY:F3}, target bounds={hitBounds}, "
            + $"HP={healthBefore}->{target?.CurrentAllHealth}, adjHP={adjacentHealthBefore}->{adjacent?.CurrentAllHealth}, "
            + $"status={target?.theStatus}, shoot timer={shooter.thePlantAttackCountDown:F3}, speed={shooter.thePlantSpeed:F3}, screen={Screen.width}x{Screen.height}.");
        capture(pool ? "r29-pool-combat" : "r29-zombie-row-combat");
        Debug.Log($"[E32 COMBAT PASS] {(pool ? "Pool" : "Day")} {ObservationFrames} frames, lane samples [{string.Join(",", samples)}], "
            + $"maximum foot drift {maxDrift:F4}, same-lane pea impact and real touch ghost.");
        yield return ReturnToTitle();
    }

    private static Zombie Spawn(Board board, ZombieType type, int row, float x)
    {
        var actor = board.createZombie.SetZombie(0, row, (int)type, x)?.GetComponent<Zombie>();
        Require(actor != null && actor.shadow != null && actor.theZombieRow == row
            && actor.TryGetComponent<Collider2D>(out var box) && box.enabled,
            $"E32 {type} spawns a live prefab with feet and collision on real lane {row}.");
        return actor;
    }
}
