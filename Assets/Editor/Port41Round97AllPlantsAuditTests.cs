using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using GameLevel;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

public static class Port41Round97AllPlantsAuditTests
{
    private static readonly Regex RowDamageTemplate = new Regex(
        @"foreach\s*\([^)]*Lawnf\.GetZombiesByRow\(thePlantRow\)\)\s*\{[^}]*GetPlantAttackDamage\(thePlantType,\s*80\)",
        RegexOptions.CultureInvariant);

    public static void RunPlayMode() => Port41Round4PlayRunner.RunRound97();

    public static void RunEditMode()
    {
        typeof(GameAPP).GetMethod("LoadResources", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        Port41ContentBootstrap.ForceRegisterInEditorOrTests();
        var manifest = Port41ContentBootstrap.GetLoadedManifest();
        Require(manifest.plants.Select(p => p.seedType).Distinct().Count() == 653, "R97 requires the 653-plant expansion manifest.");
        var failures = new List<string>();
        var sources = new HashSet<string>();
        var rig = new GameObject("R97 inactive board");
        rig.SetActive(false);
        var board = rig.AddComponent<Board>();
        int checkedEvents = 0;
        var ids = GameAPP.plantPrefab.GetRegisteredIds();
        Debug.Log($"[R97 CATALOG] Auditing {ids.Count} registered combat plant prefabs.");
        try
        {
            foreach (int id in ids)
            {
                var prefab = GameAPP.plantPrefab[id];
                if (prefab == null) { failures.Add($"{id} missing registered combat prefab"); continue; }
                var go = Object.Instantiate(prefab, rig.transform);
                try
                {
                    if (!go.TryGetComponent(out Plant plant)) { failures.Add($"{id} root has no Plant"); continue; }
                    plant.board = board;
                    if (go.transform.Find("Shadow") == null) failures.Add($"{id} {prefab.name} missing Shadow");
                    foreach (var node in go.GetComponentsInChildren<Transform>(true))
                        if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) != 0)
                            failures.Add($"{id} {node.name} missing script");
                    var script = AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(plant));
                    if (sources.Add(script) && RowDamageTemplate.IsMatch(File.ReadAllText(script)))
                        failures.Add($"{id} {script} generic lane-damage template");
                    foreach (var animator in go.GetComponentsInChildren<Animator>(true))
                    {
                        if (animator.runtimeAnimatorController == null) continue;
                        var receivers = animator.GetComponents<MonoBehaviour>().Where(c => c != null).Select(c => c.GetType()).ToArray();
                        foreach (var clip in animator.runtimeAnimatorController.animationClips.Distinct())
                        foreach (var evt in AnimationUtility.GetAnimationEvents(clip))
                        {
                            if (string.IsNullOrEmpty(evt.functionName)) continue;
                            checkedEvents++;
                            if (!receivers.Any(t => CanReceive(t, evt.functionName)) && !IsDormantPcClip(id, clip.name, evt.functionName))
                                failures.Add($"{id} {prefab.name}/{animator.name}/{clip.name} missing {evt.functionName}");
                        }
                    }
                    if (plant is Shooter && plant.thePlantAttackInterval <= 0 && PlantData.plantData[id].attackInterval <= 0
                        && !HasCustomAttack(plant.GetType()))
                        failures.Add($"{id} {plant.GetType().Name} inherits a timed shooter without a positive interval.");
                }
                finally { Object.DestroyImmediate(go); }
            }
            CheckResourceLoads(failures);
        }
        finally { Object.DestroyImmediate(rig); }
        string path = Port41VerificationPaths.Artifact("round97_edit_findings.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllLines(path, failures);
        Require(failures.Count == 0, $"R97 {failures.Count} catalog findings:\n" + string.Join("\n", failures));
        Debug.Log($"[R97 EDIT PASS] {manifest.plants.Count} expansion plants, {ids.Count} registered prefabs, {checkedEvents} animation event bindings, {sources.Count} active behavior scripts.");
    }

    // Certain PC prefabs share a controller with another plant. Each entry below is a specific
    // unreachable clip/event, verified against the ripped controller and the native type's ISIL.
    // A new event, clip, or plant still fails the audit.
    private static bool IsDormantPcClip(int id, string clip, string evt) => (id, clip, evt) switch
    {
        // The transformation plants replace themselves in Start, before their shared shooter can fire.
        (1396 or 1397, "shoot", "AnimShoot") => true,
        // The detonation state has no incoming edge in these shared controllers.
        (305 or 938 or 1251 or 1252, "explode", "AnimExplode") => true,
        // DoomStar.Start plays shake, then the attribute timer creates the meteorites directly.
        (364 or 1277, "shoot", "AnimShoot") => true,
        // The armor and mine use the native damage callback and delayed death, respectively.
        (995, "attack", "AnimShoot") or (354, "mashed", "AnimMeshed") => true,
        // The torch transforms incoming stars and the caltrop supplies butter through AttributeEvent.
        (1197, "shoot", "AnimShoot") or (1337, "attack", "AnimAttack") => true,
        // UltimateExplodeCannon uses shoot/shoot2. Only UltimateCannon schedules the subshoot state.
        (953, "subshoot", "AnimSubShoot") => true,
        _ => false
    };

    internal static bool CanReceive(Type t, string name, bool requireAccessible = false)
    {
        for (; t != null && t != typeof(MonoBehaviour); t = t.BaseType)
        {
            foreach (var method in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (method.Name != name) continue;
                if (requireAccessible && (!method.IsPublic && !method.IsFamily && !method.IsFamilyOrAssembly && !method.IsFamilyAndAssembly
                    || method.IsGenericMethod)) continue;
                var args = method.GetParameters();
                if (args.Length == 0) return true;
                if (args.Length != 1) continue;
                var a = args[0].ParameterType;
                if (a == typeof(AnimationEvent) || a == typeof(int) || a == typeof(float) || a == typeof(string)
                    || a.IsEnum || typeof(Object).IsAssignableFrom(a)) return true;
            }
        }
        return false;
    }

    private static bool HasCustomAttack(Type t)
    {
        // Bare Shooter's repeat timer needs an interval. Specialized combat may use a trigger, contact, charge or manual activation.
        return new[] { "PlantShootUpdate", "Update", "Start", "Awake", "OnUpdate", "OnFixedUpdate", "OnClicked" }
            .Select(n => t.GetMethod(n, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
            .Any(method => method != null && method.DeclaringType.IsSubclassOf(typeof(Shooter)));
    }

    private static void CheckResourceLoads(List<string> failures)
    {
        var loads = new Regex(@"\bResources\.Load(?:<([\w.]+)>)?\(\s*""([^""]+)""\s*\)");
        var checkedPaths = new HashSet<(string, string)>();
        var gameTypes = typeof(Plant).Assembly.GetTypes().Concat(typeof(NewPVZ.GameAPP).Assembly.GetTypes());
        foreach (string file in Directory.EnumerateFiles(Path.Combine(Application.dataPath, "Scripts"), "*.cs", SearchOption.AllDirectories))
        foreach (Match match in loads.Matches(File.ReadAllText(file)))
        {
            string typeName = match.Groups[1].Value;
            string key = match.Groups[2].Value;
            if (!checkedPaths.Add((typeName, key))) continue;
            Type type = typeName switch
            {
                "" => typeof(Object),
                "GameObject" => typeof(GameObject),
                "Sprite" => typeof(Sprite),
                "TextAsset" => typeof(TextAsset),
                "Material" => typeof(Material),
                "Texture2D" => typeof(Texture2D),
                "PhysicsMaterial2D" => typeof(PhysicsMaterial2D),
                "AudioClip" => typeof(AudioClip),
                "Shader" => typeof(Shader),
                "TMP_FontAsset" => typeof(TMPro.TMP_FontAsset),
                _ => gameTypes.SingleOrDefault(t => (t.FullName == typeName || t.Name == typeName) && typeof(Object).IsAssignableFrom(t))
            };
            if (type == null || Resources.Load(key, type) == null)
                failures.Add($"Missing Resources.Load<{typeName}>({key}) used in {Path.GetFileName(file)}");
        }
        Debug.Log($"[R97 RESOURCES] Loaded {checkedPaths.Count} distinct literal path/type pairs.");
    }

    public static IEnumerator RunLive() => Port41Round22ModeTests.Flatten(CheckBoards());

    private static IEnumerator CheckBoards()
    {
        float originalSpeed = Time.timeScale;
        int originalDifficulty = GameAPP.difficulty;
        var drawing = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1f);
        try
        {
            yield return Port41Round23StickTouchTests.Wait(() => Object.FindObjectOfType<MainMenu>() != null, "R97 title loads");
            GameAPP.difficulty = 2;
            foreach (bool maLiang in new[] { false, true })
            {
                UIMgr.EnterGame((int)(maLiang ? LevelType.Challenge : LevelType.Advanture), maLiang ? (int)ChallengeLevel.MaLiang : 1);
                yield return Port41Round23StickTouchTests.Wait(() => Board.Instance != null && InGameUI.Instance != null, "R97 HUD ready");
                var board = Board.Instance;
                board.boardTag.disableSummonZombie = true;
                if (maLiang)
                {
                    yield return Port41Round23StickTouchTests.Wait(() => Object.FindObjectOfType<MultipleChoiceMenu>()?.OptionCount == 3, "R97 mode chooser");
                    Object.FindObjectOfType<MultipleChoiceMenu>().optionDatas.Single(o => o.title == "抽象模式").call();
                    Require(LevelManager.TryGetLevelData(out var level) && level is MaLiangLevelData, "R97 MaLiang level data");
                    var drawings = (Dictionary<MixData.PlantType, MaLiangLevelData.SpriteData>)typeof(MaLiangLevelData)
                        .GetField("spriteDictionary", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(level);
                    foreach (int id in GameAPP.plantPrefab.GetRegisteredIds())
                        drawings[(MixData.PlantType)id] = new MaLiangLevelData.SpriteData(drawing, .8f, 3.5f);
                }
                else
                {
                    yield return Port41Round23StickTouchTests.Wait(() => GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting, "R97 seed selection");
                    InGameUI.Instance.OnStartBattleButtonClick();
                }
                yield return Port41Round23StickTouchTests.Wait(() => GameAPP.theGameStatus == 0, "R97 active board");
                board.boardTag.disableSummonZombie = true;
                yield return FireAndPlantSuites(board);
                UIMgr.EnterMainMenu();
                yield return Port41Round23StickTouchTests.Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "R97 title restored");
            }
            Debug.Log("[R97 LIVE PASS] Combat and skills verified on normal and MaLiang boards.");
        }
        finally { Time.timeScale = originalSpeed; GameAPP.difficulty = originalDifficulty; Object.DestroyImmediate(drawing); }
    }

    private static IEnumerator FireAndPlantSuites(Board board)
    {
        // Each concrete suite owns its targets, expected effects and cleanup.
        yield return Port41Round4PlayRunner.RunSuites(97,
            ("Fire", Port41Round22ModeTests.Flatten(Isolated(Port41Round97FireTests.RunLive(board)))),
            ("Variants", Port41Round22ModeTests.Flatten(Isolated(Port41Round97VariantTests.RunLive(board)))),
            ("Lifecycle", Port41Round22ModeTests.Flatten(Isolated(Port41Round97LifecycleTests.RunLive(board)))),
            ("Projectiles", Port41Round22ModeTests.Flatten(Isolated(Port41Round97ProjectileTests.RunLive(board)))));

        IEnumerator Isolated(IEnumerator suite)
        {
            try { yield return suite; }
            finally
            {
                foreach (var actor in board.GetComponentsInChildren<Plant>()) if (actor != null) Object.DestroyImmediate(actor.gameObject);
                foreach (var actor in board.GetComponentsInChildren<Zombie>()) if (actor != null) Object.DestroyImmediate(actor.gameObject);
                foreach (var bullet in Object.FindObjectsOfType<Bullet>()) if (bullet != null) Object.DestroyImmediate(bullet.gameObject);
            }
        }
    }
}
