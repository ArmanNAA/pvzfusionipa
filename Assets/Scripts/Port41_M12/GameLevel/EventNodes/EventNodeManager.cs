using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;

namespace GameLevel.EventNodes
{
    public class EventNodeManager : MonoBehaviour
    {
        private static EventNodeManager _instance;
        private readonly List<OnWaveClearedNode> waveClearedNodes = new List<OnWaveClearedNode>();
        private readonly List<OnZombieHealthBelowNode> healthNodes = new List<OnZombieHealthBelowNode>();
        private readonly List<OnPlantMixedNode> mixedNodes = new List<OnPlantMixedNode>();
        private readonly Dictionary<int, HashSet<Zombie>> waveEnemies = new Dictionary<int, HashSet<Zombie>>();
        private readonly HashSet<Zombie> trackedWaveEnemies = new HashSet<Zombie>();
        private readonly HashSet<int> finishedSpawnWaves = new HashSet<int>();
        private readonly HashSet<int> clearedWaves = new HashSet<int>();
        private readonly List<int> wavesToCheck = new List<int>();
        private readonly List<OnWaveClearedNode> waveClearedSnapshot = new List<OnWaveClearedNode>();
        private bool initialized;
        public EventNodeGraph currentGraph;
        private readonly List<WaveEventNode> waveEventNodes = new List<WaveEventNode>();
        private readonly List<OnBoardStartNode> boardStartNodes = new List<OnBoardStartNode>();
        private readonly List<OnPlantCreateNode> plantCreateNodes = new List<OnPlantCreateNode>();
        private readonly List<OnMouseClickNode> mouseClickNodes = new List<OnMouseClickNode>();
        private readonly List<OnZombieDieNode> zombieDieNodes = new List<OnZombieDieNode>();
        private readonly List<OnZombieSpawnNode> zombieSpawnNodes = new List<OnZombieSpawnNode>();
        private readonly List<OnPlantDieNode> plantDieNodes = new List<OnPlantDieNode>();
        private readonly List<OnPlantDeathCompleteNode> plantDeathCompleteNodes = new List<OnPlantDeathCompleteNode>();
        private readonly List<OnPlantClickNode> plantClickNodes = new List<OnPlantClickNode>();
        public readonly List<OnKeyPressNode> keyPressNodes = new List<OnKeyPressNode>();
        public readonly List<OnGameStartNode> gameStartNodes = new List<OnGameStartNode>();
        private readonly List<OnZombieClickNode> zombieClickNodes = new List<OnZombieClickNode>();
        private readonly List<OnWorldPlantEffectNode> worldEffectNodes = new List<OnWorldPlantEffectNode>();
        private readonly Collider2D[] zombieClickHits = new Collider2D[32];
        private int zombieClickMask;

        public static EventNodeManager ExistingInstance => _instance;
        public static EventNodeManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<EventNodeManager>();
                    if (_instance == null)
                    {
                        var go = new GameObject("EventNodeManager");
                        _instance = go.AddComponent<EventNodeManager>();
                    }
                }
                return _instance;
            }
        }

        public EventNodeManager()
        {
        }
        private void EmitWorldEffect(EventWorldEffect effect, int row)
        {
            foreach (var n in worldEffectNodes.ToArray())
            {
                if (n != null && n.effect == effect)
                {
                    ExecuteAt(n, row, 0, false, () => n.SetRow(row));
                }
            }
        }
        public void ExecuteEvent(EventNodeBase node)
        {
            if (node == null || currentGraph == null || currentGraph.Runtime == null) return;
            currentGraph.Runtime.ExecuteEvent(node);
        }

        private void ExecuteAt(EventNodeBase node, int row, int column, bool hasPosition, Action prepare)
        {
            currentGraph?.Runtime?.ExecuteEvent(node, row, column, hasPosition, prepare);
        }
        public void Initialize()
        {
            if (initialized) return;
            initialized = true;
            _instance = this;
            RegisterCreativeEvents();
            if (currentGraph != null)
                foreach (var node in currentGraph.nodes)
                    node?.OnBoardStart(Board.Instance);
            foreach (var n in boardStartNodes.ToArray())
                ExecuteEvent(n);
        }
        private void OnDestroy()
        {
            Unregister();
            currentGraph?.Runtime?.Dispose();
            currentGraph = null;
            if (_instance == this) _instance = null;
        }
        private void OnMouseClick(object data)
        {
            if (!(data is MouseClickData click))
            {
                EventNodeDebug.LogWarning($"[EventNodeManager] OnMouseClick事件收到的数据不是MouseClickData对象，而是: {data?.GetType().Name}");
                return;
            }
            foreach (var n in mouseClickNodes.ToArray())
            {
                ExecuteAt(n, click.row, click.column, click.row >= 0 && click.column >= 0, () => n.SetClickData(click));
            }
        }
        private void OnPlantClick(object data)
        {
            if (!(data is Plant p))
            {
                EventNodeDebug.LogWarning($"[EventNodeManager] OnPlantClick事件收到的数据不是Plant对象，而是: {data?.GetType().Name}");
                return;
            }
            foreach (var n in plantClickNodes.ToArray())
            {
                ExecuteAt(n, p.thePlantRow, p.thePlantColumn, true, () => n.SetPlant(p));
            }
        }
        private void OnPlantCreate(object data)
        {
            if (!(data is Plant p))
            {
                EventNodeDebug.LogWarning($"[EventNodeManager] OnPlantCreate事件收到的数据不是Plant对象，而是: {data?.GetType().Name}");
                return;
            }
            foreach (var n in plantCreateNodes.ToArray())
            {
                ExecuteAt(n, p.thePlantRow, p.thePlantColumn, true, () => n.SetPlant(p));
            }
        }
        private void OnPlantDeath(object data)
        {
            if (!(data is Plant p))
            {
                EventNodeDebug.LogWarning($"[EventNodeManager] OnPlantDeath事件收到的数据不是Plant对象，而是: {data?.GetType().Name}");
                return;
            }
            foreach (var n in plantDieNodes.ToArray())
            {
                ExecuteAt(n, p.thePlantRow, p.thePlantColumn, true, () => n.SetPlant(p));
            }
        }
        public void OnPlantDeathComplete(Plant plant, DieReason reason)
        {
            if (ReferenceEquals(plant, null)) return;
            foreach (var n in plantDeathCompleteNodes.ToArray())
                ExecuteAt(n, plant.thePlantRow, plant.thePlantColumn, true, () => n.SetPlantDeath(plant, reason));
        }
        private void OnPlantMixed(object data)
        {
            if (!(data is Plant p)) return;
            foreach (var n in mixedNodes.ToArray())
            {
                ExecuteAt(n, p.thePlantRow, p.thePlantColumn, true, () => n.SetPlant(p));
            }
        }
        private void OnSpawnFinished()
        {
            int wave = Board.Instance != null ? Board.Instance.theWave : 0;
            finishedSpawnWaves.Add(wave);
            if (!waveEnemies.ContainsKey(wave)) waveEnemies[wave] = new HashSet<Zombie>();
        }
        private void OnSuggestedFire(object value)
        {
            int row = value is int r ? r : -1;
            EmitWorldEffect(EventWorldEffect.火爆辣椒, row);
        }
        private void OnSuggestedFreeze()
        {
            EmitWorldEffect(EventWorldEffect.寒冰菇, -1);
        }
        private void OnSuggestedMouseClick(object value)
        {
            if (!initialized || zombieClickNodes.Count == 0 || !(value is MouseClickData)
                || Mouse.Instance == null || Camera.main == null) return;
            Vector2 world = Mouse.Instance.WorldPointerPosition;
            int hits = Physics2D.OverlapPointNonAlloc(world, zombieClickHits, zombieClickMask != 0 ? zombieClickMask : ~0);
            for (int i = 0; i < hits; i++)
            {
                var z = zombieClickHits[i] != null ? zombieClickHits[i].GetComponentInParent<Zombie>() : null;
                if (z != null && z.theStatus != 1)
                {
                    foreach (var n in zombieClickNodes.ToArray())
                    {
                        ExecuteAt(n, z.theZombieRow, z.Column, true, () => n.SetZombie(z));
                    }
                    break;
                }
            }
        }
        private void OnWaveAdd()
        {
            foreach (var n in waveEventNodes.ToArray())
                ExecuteEvent(n);
        }
        private void OnWaveZombieSpawn(object data)
        {
            if (data is Zombie z && z != null)
                TrackWaveEnemy(z, Board.Instance != null ? Board.Instance.theWave : 0);
        }
        private void OnZombieDeath(object data)
        {
            if (!(data is Zombie z))
            {
                EventNodeDebug.LogWarning($"[EventNodeManager] OnZombieDeath事件收到的数据不是Zombie对象，而是: {data?.GetType().Name}");
                return;
            }
            trackedWaveEnemies.Remove(z);
            foreach (var n in zombieDieNodes.ToArray())
            {
                ExecuteAt(n, z.theZombieRow, z.Column, true, () => n.SetZombie(z));
            }
        }
        private void OnZombieSpawn(object data)
        {
            if (!(data is Zombie z))
            {
                EventNodeDebug.LogWarning($"[EventNodeManager] OnZombieSpawn事件收到的数据不是Zombie对象，而是: {data?.GetType().Name}");
                return;
            }
            TrackWaveEnemy(z, Board.Instance != null ? Board.Instance.theWave : 0);
            foreach (var n in zombieSpawnNodes.ToArray())
            {
                ExecuteAt(n, z.theZombieRow, z.Column, true, () => n.SetZombie(z));
            }
        }
        private void PollWaveCleared()
        {
            if (!initialized || currentGraph == null || finishedSpawnWaves.Count == 0) return;
            wavesToCheck.Clear();
            foreach (int w in finishedSpawnWaves)
                if (!clearedWaves.Contains(w)) wavesToCheck.Add(w);
            if (wavesToCheck.Count == 0) return;
            wavesToCheck.Sort();
            foreach (int w in wavesToCheck)
            {
                if (waveEnemies.TryGetValue(w, out var set))
                {
                    set.RemoveWhere(RemoveInactiveWaveEnemy);
                    if (set.Count > 0) continue;
                    waveEnemies.Remove(w);
                }
                clearedWaves.Add(w);
                waveClearedSnapshot.Clear();
                waveClearedSnapshot.AddRange(waveClearedNodes);
                foreach (var n in waveClearedSnapshot)
                {
                    if (n == null || (n.wave != 0 && n.wave != w)) continue;
                    n.ClearedWave = w;
                    ExecuteEvent(n);
                }
            }
        }
        private void RegisterCreativeEvents()
        {
            EventManager.AddListener(GameEvent.BoardWaveAdd, OnWaveAdd, this);
            EventManager.AddListener(GameEvent.SpawnOver, OnSpawnFinished, this);
            EventManager.AddListener_obj(GameEvent.OnPlantCreate, OnPlantCreate, this);
            EventManager.AddListener_obj(GameEvent.OnPlantMix, OnPlantMixed, this);
            EventManager.AddListener_obj(GameEvent.OnPlantDeath, OnPlantDeath, this);
            EventManager.AddListener_obj(GameEvent.OnPlantClick, OnPlantClick, this);
            EventManager.AddListener_obj(GameEvent.OnZombieSpawn, OnZombieSpawn, this);
            EventManager.AddListener_obj(GameEvent.ZombieDeath, OnZombieDeath, this);
            EventManager.AddListener_obj(GameEvent.OnMouseClick, OnMouseClick, this);
            RegisterSuggestionEvents();
        }
        public void RegisterGraph(EventNodeGraph graph)
        {
            Unregister();
            if (currentGraph != graph) currentGraph?.Runtime?.Dispose();
            currentGraph = graph;
            waveClearedNodes.Clear();
            healthNodes.Clear();
            mixedNodes.Clear();
            waveEventNodes.Clear();
            boardStartNodes.Clear();
            plantCreateNodes.Clear();
            mouseClickNodes.Clear();
            zombieDieNodes.Clear();
            zombieSpawnNodes.Clear();
            plantDieNodes.Clear();
            plantDeathCompleteNodes.Clear();
            plantClickNodes.Clear();
            keyPressNodes.Clear();
            gameStartNodes.Clear();
            zombieClickNodes.Clear();
            worldEffectNodes.Clear();
            if (graph == null) return;
            if (graph.Runtime == null) new EventNodeRuntime(graph);
            foreach (var n in graph.nodes)
            {
                if (n is OnWaveClearedNode wc) waveClearedNodes.Add(wc);
                if (n is OnZombieHealthBelowNode zh) healthNodes.Add(zh);
                if (n is OnPlantMixedNode pm) mixedNodes.Add(pm);
                else if (n is OnPlantCreateNode pc) plantCreateNodes.Add(pc);
                if (n is WaveEventNode we) waveEventNodes.Add(we);
                if (n is OnBoardStartNode bs) boardStartNodes.Add(bs);
                if (n is OnMouseClickNode mc) mouseClickNodes.Add(mc);
                if (n is OnZombieDieNode zd) zombieDieNodes.Add(zd);
                if (n is OnZombieSpawnNode zs) zombieSpawnNodes.Add(zs);
                if (n is OnPlantDieNode pd) plantDieNodes.Add(pd);
                if (n is OnPlantDeathCompleteNode pdc) plantDeathCompleteNodes.Add(pdc);
                if (n is OnPlantClickNode pcl) plantClickNodes.Add(pcl);
                if (n is OnKeyPressNode kp) keyPressNodes.Add(kp);
                if (n is OnGameStartNode gs) gameStartNodes.Add(gs);
                if (n is OnZombieClickNode zc) zombieClickNodes.Add(zc);
                if (n is OnWorldPlantEffectNode wf) worldEffectNodes.Add(wf);
            }
            Initialize();
        }
        private void RegisterSuggestionEvents()
        {
            zombieClickMask = LayerMask.GetMask("Zombie");
            EventManager.AddListener_obj(GameEvent.OnMouseClick, OnSuggestedMouseClick, this);
            EventManager.AddListener_obj(GameEvent.OnJalapeno, OnSuggestedFire, this);
            EventManager.AddListener(GameEvent.OnIceShroom, OnSuggestedFreeze, this);
        }
        private bool RemoveInactiveWaveEnemy(Zombie zombie)
        {
            return zombie == null || zombie.theStatus == 1 || zombie.isMindControlled;
        }
        public void StartCycleTask(string nodeId, string outputPortName, float interval, CancellationToken cancellationToken, List<EventNodeBase> targetNodes)
        {
            currentGraph?.Runtime?.StartCycle(nodeId, outputPortName, interval, cancellationToken, targetNodes);
        }
        public void StartWaitTask(string nodeId, string outputPortName, float duration, CancellationToken cancellationToken)
        {
            currentGraph?.Runtime?.StartWait(nodeId, outputPortName, duration, cancellationToken);
        }
        private void TrackWaveEnemy(Zombie zombie, int wave)
        {
            if (zombie == null || zombie.isMindControlled || zombie.theStatus == 1) return;
            if (!trackedWaveEnemies.Add(zombie)) return;
            if (!waveEnemies.TryGetValue(wave, out var set))
                waveEnemies[wave] = set = new HashSet<Zombie>();
            set.Add(zombie);
        }
        public void Unregister()
        {
            UnregisterCreativeEvents();
            initialized = false;
            waveEnemies.Clear();
            trackedWaveEnemies.Clear();
            finishedSpawnWaves.Clear();
            clearedWaves.Clear();
        }
        private void UnregisterCreativeEvents()
        {
            EventManager.RemoveListener(GameEvent.BoardWaveAdd, OnWaveAdd);
            EventManager.RemoveListener(GameEvent.SpawnOver, OnSpawnFinished);
            EventManager.RemoveListener(GameEvent.OnPlantCreate, OnPlantCreate);
            EventManager.RemoveListener(GameEvent.OnPlantMix, OnPlantMixed);
            EventManager.RemoveListener(GameEvent.OnPlantDeath, OnPlantDeath);
            EventManager.RemoveListener(GameEvent.OnPlantClick, OnPlantClick);
            EventManager.RemoveListener(GameEvent.OnZombieSpawn, OnZombieSpawn);
            EventManager.RemoveListener(GameEvent.ZombieDeath, OnZombieDeath);
            EventManager.RemoveListener(GameEvent.OnMouseClick, OnMouseClick);
            UnregisterSuggestionEvents();
        }
        private void UnregisterSuggestionEvents()
        {
            EventManager.RemoveListener(GameEvent.OnMouseClick, OnSuggestedMouseClick);
            EventManager.RemoveListener(GameEvent.OnJalapeno, OnSuggestedFire);
            EventManager.RemoveListener(GameEvent.OnIceShroom, OnSuggestedFreeze);
            Array.Clear(zombieClickHits, 0, zombieClickHits.Length);
        }
        private void Update()
        {
            if (!initialized || currentGraph == null) return;
            PollWaveCleared();
            foreach (var n in healthNodes.ToArray())
            {
                if (n != null && n.Poll()) ExecuteEvent(n);
            }
            foreach (var n in keyPressNodes.ToArray())
            {
                if (n != null && n.targetKey != KeyCode.None && GameAPP.GetKeyDown(n.targetKey))
                    ExecuteEvent(n);
            }
        }
    }
}
