using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;
using SceneCatalog = GameLevel.Scene.SceneManager;
using GameLevel.Abyss;

public static class Port41Round14MemoryTests
{
    public static void Run()
    {
        VerifyTowerSerialization();
        EventManager.ForceClearAllEvents();
        try
        {
            int once = 0;
            int regular = 0;
            Action persistent = () => regular++;
            Action<object> removeBeforeDispatch = _ => throw new InvalidOperationException("A listener removed during dispatch was invoked.");
            Action<object> afterDispatch = _ => regular += 10;

            EventManager.AddListenerOnce(GameEvent.BoardWaveAdd, () =>
            {
                once++;
                EventManager.TriggerEvent(GameEvent.BoardWaveAdd);
                EventManager.RemoveListener(GameEvent.BoardWaveAdd, removeBeforeDispatch);
                EventManager.AddListener_obj(GameEvent.BoardWaveAdd, afterDispatch);
            });
            EventManager.AddListener(GameEvent.BoardWaveAdd, persistent, dontDestroy: true);

            EventManager.TriggerEvent(GameEvent.BoardWaveAdd);
            // A separate channel tests listener replacement during dispatch without nested delivery.
            EventManager.AddListenerOnce(GameEvent.OnBoardWin, () =>
            {
                EventManager.RemoveListener(GameEvent.OnBoardWin, removeBeforeDispatch);
                EventManager.AddListener_obj(GameEvent.OnBoardWin, afterDispatch);
            });
            EventManager.AddListener_obj(GameEvent.OnBoardWin, removeBeforeDispatch);
            EventManager.TriggerEvent(GameEvent.OnBoardWin);
            Require(once == 1 && regular == 2, "E17 one-shot, reentrant calls and deferred listener registration.");
            EventManager.TriggerEvent(GameEvent.OnBoardWin);
            Require(regular == 12, "E17 a listener added during dispatch runs on the following trigger.");

            object received = null;
            EventManager.AddListener_obj(GameEvent.OnPlantCreate, payload => received = payload);
            object data = new object();
            EventManager.TriggerEvent(GameEvent.OnPlantCreate, data);
            Require(ReferenceEquals(data, received), "E17 payloads reach the correctly typed listener.");

            int damage = 0;
            Action<DamageInfo> hit = info => damage += (int)info.damage;
            EventManager.AddListenerOnZombieTakeDamage(hit);
            EventManager.TriggerEventOnZombieTakeDamage(new DamageInfo { damage = 7 });
            EventManager.RemoveListenerOnZombieTakeDamage(hit);
            EventManager.TriggerEventOnZombieTakeDamage(new DamageInfo { damage = 7 });
            Require(damage == 7, "E17 damage subscription and removal.");

            EventManager.ClearAllEvents();
            Require(EventManager.ActiveListenerCount == 1 && EventManager.GetDontDestroyListenerCount() == 1,
                "E17 only the explicit persistent listener survives a mode transition.");
            EventManager.RemoveListener(GameEvent.BoardWaveAdd, persistent);
            Require(!EventManager.HasListener(GameEvent.BoardWaveAdd) && EventManager.ActiveListenerCount == 0,
                "E17 removing the persistent listener releases its callback.");
        }
        finally
        {
            EventManager.ForceClearAllEvents();
        }
        Debug.Log("[E17 EVENT PASS] Reentrant one-shot, in-flight removal, payload, damage and transition cleanup.");
    }

    private static void VerifyTowerSerialization()
    {
        var directory = "Assets/Resources/Port41/Plants_W5";
        var fields = new[] { ("basicDamage", 1f), ("attackSpeed", 1f), ("attackTimer", 0f), ("attackInterval", 0f) };
        var flags = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance;
        int prefabs = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { directory }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.StartsWith(directory + "/Tower_", StringComparison.Ordinal)) continue;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null || !prefab.TryGetComponent<TowerPlant>(out var tower)) continue;
            prefabs++;
            Require(tower.transform.Find("Shadow") != null, $"E17 {prefab.name} keeps the standard Plant visual rig.");

            var serialized = new SerializedObject(tower);
            foreach (var (name, value) in fields)
            {
                int declarations = 0;
                for (Type current = tower.GetType(); current != null; current = current.BaseType)
                    if (current.GetField(name, flags) != null) declarations++;
                var field = serialized.FindProperty(name);
                Require(declarations == 1 && field != null && field.propertyType == SerializedPropertyType.Float
                    && field.floatValue == value, $"E17 {prefab.name} resolves one authored {name} ({value}).");
            }
        }
        Require(prefabs == 15, $"E17 validates all 15 authored tower unit prefabs, found {prefabs}.");
        Debug.Log("[E17 TOWER SERIALIZATION PASS] Preserved the four authored float fields on all 15 tower units.");
    }

    public static IEnumerator RunLive()
    {
        var transitions = new[]
        {
            (LevelType.Advanture, SceneType.Day),
            (LevelType.TravelAdvanture, SceneType.Day_6),
            (LevelType.AbyssRealm, SceneType.NightPool),
            (LevelType.TowerLevel, SceneType.ClassicTowerLawn)
        };
        var sceneStatus = GameAPP.theGameStatus;
        var sceneLevel = GameAPP.theBoardLevel;
        var sceneType = GameAPP.theBoardType;
        var changeMode = typeof(GameAPP).GetMethod("OnModeChanging", BindingFlags.Static | BindingFlags.NonPublic);
        var requestSweep = typeof(ModeResourceCleanup).GetMethod("Request", BindingFlags.Static | BindingFlags.NonPublic);
        ModeResourceCleanup.MemorySample first = default;
        int deadCallbacks = 0;
        Board board = null;
        string sandbox = Port41VerificationPaths.Scratch("E17-mode-lifecycle-" + Guid.NewGuid().ToString("N"));
        using var isolatedProfiles = EvolutionSaveProfiles.UseTestDirectory(sandbox);
        try
        {
            GameAPP.theGameStatus = (int)GameAPP.GameStatus.InInterlude;
            GameAPP.theBoardLevel = -1;
            EventManager.ForceClearAllEvents();
            for (int cycle = 0; cycle < 3; cycle++)
            {
                foreach (var (type, scene) in transitions)
                {
                    GameAPP.theBoardType = (int)type;
                    Require(SceneCatalog.TryCreateBoard(scene, out board, out string error), $"E17 {type}: {error}");
                    yield return null;
                    yield return null;
                    var travel = TravelMgr.Instance;
                    var tower = TowerManager.Instance;
                    if (type == LevelType.TravelAdvanture)
                    {
                        Require(travel != null && travel.gameObject == board.gameObject, "E17 travel runtime is scoped to this board.");
                        travel.ulockedPlants_temp.Capacity = 256;
                        travel.ulockedPlants_temp.Add((MixData.PlantType)0);
                        EventManager.AddListener_obj(GameEvent.OnGetSun, _ => deadCallbacks++, travel);
                    }
                    if (type == LevelType.AbyssRealm)
                        AbyssManager.Instance.ZombieBuffDescription[(ZombieBuff)0] = ("E17", 1);
                    if (type == LevelType.TowerLevel)
                        Require(tower != null && tower.board == board, "E17 tower runtime is scoped to this board.");

                    var actor = board.createZombie.SetZombie(0, 0, 0);
                    Require(actor != null && actor.TryGetComponent<Zombie>(out _), $"E17 {type} spawns an authored target.");
                    var zombie = actor.GetComponent<Zombie>();
                    long damage = 0;
                    EventManager.AddListenerOnZombieTakeDamage(info =>
                    {
                        if (info.zombie == zombie) damage += info.damage;
                    }, board);
                    zombie.TakeDamage(0, 7);
                    Require(damage > 0, "E17 the real zombie damage path dispatches.");
                    EventManager.AddListener(GameEvent.OnGetSun, zombie.transform.DetachChildren, dontDestroy: true);
                    EventManager.AddListener(GameEvent.OnGetSun, () => deadCallbacks++, zombie, dontDestroy: true);
                    Object.Destroy(actor);
                    yield return null;
                    yield return null;
                    Require(zombie == null, "E17 the combat object actually left the scene.");
                    EventManager.TriggerEvent(GameEvent.OnGetSun);
                    Require(EventManager.GetDontDestroyListenerCount() == 0 &&
                        deadCallbacks == (type == LevelType.TravelAdvanture ? 1 : 0),
                        "E17 destroyed callbacks are pruned even when explicitly persistent.");
                    deadCallbacks = 0;

                    // Some entry points explicitly close the mode, others just destroy the board.
                    if (type == LevelType.Advanture || type == LevelType.TravelAdvanture)
                        changeMode.Invoke(null, null);
                    Object.Destroy(board.gameObject);
                    yield return null;
                    yield return null;
                    Require(EventManager.ActiveListenerCount == 0 && ReferenceEquals(Board.Instance, null)
                        && ReferenceEquals(GameAPP.board, null) && ReferenceEquals(CreateZombie.Instance, null),
                        "E17 mode exit drops callbacks and actual CLR board/service references.");
                    Require(ReferenceEquals(TravelMgr.Instance, null) && ReferenceEquals(TowerManager.Instance, null)
                        && AbyssManager.Instance.ZombieBuffDescription.Count == 0,
                        "E17 inactive modes release session caches and singleton references.");
                    if (type == LevelType.TravelAdvanture)
                        Require(travel.ulockedPlants_temp.Count == 0 && travel.ulockedPlants_temp.Capacity <= 64,
                            "E17 a large travel buffer is shrunk when closing the mode.");
                    board = null;
                }
                double deadline = Time.realtimeSinceStartupAsDouble + 12;
                while (ModeResourceCleanup.IsBusy && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;
                Require(!ModeResourceCleanup.IsBusy && ModeResourceCleanup.CompletedSweeps > 0,
                    "E17 the actual asynchronous asset sweep finishes at mode exit.");
                if (cycle == 0) first = ModeResourceCleanup.AfterLastSweep;
            }

            // A replacement can activate before the outgoing board's deferred Destroy completes.
            GameAPP.theBoardType = (int)LevelType.Advanture;
            Require(SceneCatalog.TryCreateBoard(SceneType.Day, out board, out string replacementError),
                $"E17 outgoing scene: {replacementError}");
            var outgoing = board;
            EventManager.AddListener(GameEvent.OnGetSun, () => deadCallbacks++, outgoing);

            GameAPP.theBoardType = (int)LevelType.TowerLevel;
            Require(SceneCatalog.TryCreateBoard(SceneType.ClassicTowerLawn, out board, out replacementError),
                $"E17 replacement scene: {replacementError}");
            int incomingCallbacks = 0;
            EventManager.AddListener(GameEvent.OnGetSun, () => incomingCallbacks++, board);
            yield return null;
            yield return null;
            EventManager.TriggerEvent(GameEvent.OnGetSun);
            Require(outgoing == null && incomingCallbacks == 1 && deadCallbacks == 0 && Board.Instance == board,
                "E17 the outgoing board's deferred destruction preserves the incoming session.");
            Object.Destroy(board.gameObject);
            yield return null;
            yield return null;
            board = null;

            double replacementDeadline = Time.realtimeSinceStartupAsDouble + 12;
            while (ModeResourceCleanup.IsBusy && Time.realtimeSinceStartupAsDouble < replacementDeadline)
                yield return null;
            Require(!ModeResourceCleanup.IsBusy, "E17 the replacement session finishes its scheduled sweep.");

            // All four requests share a single sweep even when issued in quick succession.
            int before = ModeResourceCleanup.CompletedSweeps;
            for (int i = 0; i < 4; i++) requestSweep.Invoke(null, new object[] { false });
            double sweepDeadline = Time.realtimeSinceStartupAsDouble + 12;
            while (ModeResourceCleanup.IsBusy && Time.realtimeSinceStartupAsDouble < sweepDeadline)
                yield return null;
            Require(!ModeResourceCleanup.IsBusy && ModeResourceCleanup.CompletedSweeps == before + 1,
                "E17 burst cleanup requests are coalesced.");
            var last = ModeResourceCleanup.AfterLastSweep;
            const long MiB = 1024L * 1024;
            Require(first.ManagedBytes > 0 && last.ManagedBytes <= first.ManagedBytes + 64 * MiB
                && first.UnityBytes > 0 && last.UnityBytes <= first.UnityBytes + 192 * MiB,
                $"E17 memory smoke exceeded its retained allowance. Managed {first.ManagedBytes} -> {last.ManagedBytes}, Unity {first.UnityBytes} -> {last.UnityBytes}.");
            Debug.Log($"[E17 MEMORY LIVE PASS] 14 scene visits including a direct replacement, {ModeResourceCleanup.CompletedSweeps} coalesced sweeps, managed {first.ManagedBytes} -> {last.ManagedBytes} B, Unity {first.UnityBytes} -> {last.UnityBytes} B.");
        }
        finally
        {
            if (board != null) Object.DestroyImmediate(board.gameObject);
            EventManager.ForceClearAllEvents();
            GameAPP.theGameStatus = sceneStatus;
            GameAPP.theBoardLevel = sceneLevel;
            GameAPP.theBoardType = sceneType;
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }
    }
}
