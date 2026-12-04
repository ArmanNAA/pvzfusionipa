using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace GameLevel.EventNodes
{
    public sealed class EventNodeRuntime : IDisposable
    {
        public sealed class Context
        {
            public Dictionary<string, object> values = new Dictionary<string, object>();
            public List<EventNodeBase> stack = new List<EventNodeBase>();
            public int steps;
            public int eventRow;
            public int eventColumn;
            public bool hasPosition;
            internal bool aborted;

            public Context Copy() => new Context
            {
                values = new Dictionary<string, object>(values),
                stack = new List<EventNodeBase>(stack),
                steps = steps, eventRow = eventRow, eventColumn = eventColumn,
                hasPosition = hasPosition, aborted = aborted
            };
        }

        public const int MaxDepth = 128;
        public const int MaxFrameSteps = 256;
        public const int MaxSteps = 10000;

        private readonly EventNodeGraph graph;
        private readonly LinkedList<Work> pending = new LinkedList<Work>();
        private readonly HashSet<(string, string)> reading = new HashSet<(string, string)>();
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private CancellationTokenSource stageLifetime = new CancellationTokenSource();
        private readonly Dictionary<string, object> namedEntities = new Dictionary<string, object>(StringComparer.Ordinal);
        private readonly Dictionary<string, GameObject> objects = new Dictionary<string, GameObject>(StringComparer.Ordinal);
        private readonly List<EventBulletHandle> eventBullets = new List<EventBulletHandle>();
        private Context context;
        private bool draining;
        private bool disposed;
        private int revision;
        private int frame = -1;
        private int frameSteps;
        private int spawnFrame = -1;
        private int frameSpawns;
        private int bulletSpawnFrame = -1;
        private int frameBulletSpawns;
        public readonly Dictionary<string, int> executionCounts = new Dictionary<string, int>(StringComparer.Ordinal);

        public int ErrorCount { get; private set; }
        public bool IsActive => !disposed;
        public string LastError { get; private set; }
        public int PendingTasks { get; private set; }
        public string Stage { get; private set; } = string.Empty;

        private sealed class Work
        {
            public EventNodeBase Node;
            public Action Action;
            public Context Scope;
            public int Revision;
        }

        public EventNodeRuntime(EventNodeGraph graph)
        {
            this.graph = graph ?? throw new ArgumentNullException(nameof(graph));
            graph.Runtime?.Dispose();
            graph.PrepareConnections();
            graph.runtime = this;
        }

        public void Execute(EventNodeBase node)
        {
            if (!IsActive || node == null || node.OwnerGraph != graph) return;
            Enqueue(node, node.Execute, context ?? new Context());
        }

        public void ExecuteEvent(EventNodeBase node) => ExecuteEvent(node, 0, 0, false);

        internal void ExecuteEvent(EventNodeBase node, int row, int column, bool hasPosition, Action prepare = null)
        {
            if (!IsActive || node == null || node.OwnerGraph != graph) return;
            Queue(node, () =>
            {
                prepare?.Invoke();
                node.Execute();
            }, new Context { eventRow = row, eventColumn = column, hasPosition = hasPosition }, false);
            Pump();
        }

        internal void ExecuteOrdered(List<EventNodeBase> targets)
        {
            var scope = context ?? new Context();
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                var target = targets[i];
                if (target != null && target.OwnerGraph == graph) Queue(target, target.Execute, scope, true);
            }
            Pump();
        }

        public void Trigger(string nodeId, string port)
        {
            if (!IsActive || string.IsNullOrEmpty(nodeId) || string.IsNullOrEmpty(port)) return;
            if (context != null) CaptureOutputs(graph.GetNodeById(nodeId), context);
            var targets = graph.GetConnectedNodes(nodeId, port);
            var scope = context ?? new Context();
            // Add all siblings before draining. Within a chain, execute downstream before its continuation.
            if (context == null)
            {
                foreach (var target in targets)
                    Queue(target, target.Execute, scope, false);
            }
            else
            {
                for (int i = targets.Count - 1; i >= 0; i--)
                    Queue(targets[i], targets[i].Execute, scope, true);
            }
            Pump();
        }

        internal void Continue(EventNodeBase origin, Action callback)
        {
            if (!IsActive || callback == null) return;
            Enqueue(origin, callback, context ?? new Context());
        }

        private void Enqueue(EventNodeBase node, Action callback, Context scope)
        {
            Queue(node, callback, scope, context != null);
            Pump();
        }

        private void Queue(EventNodeBase node, Action callback, Context scope, bool immediate)
        {
            if (scope.aborted || !IsActive) return;
            var item = new Work { Node = node, Action = callback, Scope = scope, Revision = revision };
            if (immediate) pending.AddFirst(item);
            else pending.AddLast(item);
        }

        private void Pump()
        {
            if (!draining && pending.Count > 0) Drain().Forget();
        }

        private async UniTask Drain()
        {
            draining = true;
            try
            {
                while (IsActive && pending.Count > 0)
                {
                    if (frame != Time.frameCount)
                    {
                        frame = Time.frameCount;
                        frameSteps = 0;
                    }
                    if (frameSteps >= MaxFrameSteps)
                    {
                        if (!Application.isPlaying)
                        {
                            pending.Clear();
                            ReportError("The event graph reached its frame budget outside PlayMode.");
                            return;
                        }
                        await UniTask.Yield(PlayerLoopTiming.Update, lifetime.Token);
                        continue;
                    }
                    var item = pending.First.Value;
                    pending.RemoveFirst();
                    frameSteps++;
                    if (item.Revision != revision || item.Scope.aborted) continue;
                    if (++item.Scope.steps > MaxSteps)
                    {
                        item.Scope.aborted = true;
                        ReportError("The event chain exceeded its step budget.", item.Node?.nodeId);
                        continue;
                    }
                    WithScope(item.Scope, () =>
                    {
                        try
                        {
                            string id = item.Node?.nodeId;
                            if (!string.IsNullOrEmpty(id))
                            {
                                executionCounts[id] = executionCounts.TryGetValue(id, out int count) ? count + 1 : 1;
                                EventNodeDiagnostics.Record(id, "执行", item.Node.nodeName, graphId: graph.graphId);
                            }
                            item.Action();
                        }
                        catch (Exception ex)
                        {
                            item.Scope.aborted = true;
                            ReportError(ex.Message, item.Node?.nodeId);
                        }
                    });
                }
            }
            catch (OperationCanceledException) { }
            finally { draining = false; }
        }

        private void WithScope(Context scope, Action action)
        {
            var previous = context;
            context = scope;
            try { action(); }
            finally { context = previous; }
        }

        public T Read<T>(EventNodeBase node, string port, T fallback)
        {
            if (!IsActive || node == null) return fallback;
            var key = (node.nodeId, graph.InputPortName(node.nodeId, port));
            if (reading.Count >= MaxDepth || !reading.Add(key))
            {
                ReportError("The graph contains a cyclic or excessively deep value input.");
                if (context != null) context.aborted = true;
                return fallback;
            }
            try
            {
                var sources = graph.GetSourceNodes(node.nodeId, port);
                if (sources.Count == 0) return fallback;
                var source = sources[0];
                if (graph.executionVersion > 0 && context != null &&
                    context.values.TryGetValue(source.sourceNode.nodeId + ":" + source.sourcePortName, out var saved))
                    return EventNodeBase.ConvertValue(saved, fallback);
                return source.sourceNode.ReadPortValue(source.sourcePortName, fallback);
            }
            finally { reading.Remove(key); }
        }

        public bool ReadLoopCondition(EventNodeBase node, string port) => Read(node, port, false);

        public void ConsumeIteration(EventNodeBase node)
        {
            if (context != null && ++context.steps > MaxSteps)
            {
                context.aborted = true;
                throw new InvalidOperationException("The event loop exceeded its step budget.");
            }
        }

        public void StartWait(string nodeId, string port, float seconds, CancellationToken external) =>
            StartDelay(nodeId, port, seconds, false, external, null);

        public void StartCycle(string nodeId, string port, float seconds, CancellationToken external, List<EventNodeBase> targets) =>
            StartDelay(nodeId, port, seconds, true, external, targets);

        private void StartDelay(string nodeId, string port, float seconds, bool repeat,
            CancellationToken external, List<EventNodeBase> targets)
        {
            if (!IsActive || float.IsInfinity(seconds) || float.IsNaN(seconds)) return;
            Delay(nodeId, port, Math.Max(0f, seconds), repeat, external, Capture(), targets?.ToArray()).Forget();
        }

        private async UniTask Delay(string nodeId, string port, float seconds, bool repeat,
            CancellationToken external, Context scope, EventNodeBase[] targets)
        {
            using var token = CancellationTokenSource.CreateLinkedTokenSource(stageLifetime.Token, external);
            PendingTasks++;
            try
            {
                do
                {
                    if (seconds > 0f) await UniTask.Delay(TimeSpan.FromSeconds(seconds), cancellationToken: token.Token);
                    else await UniTask.Yield(PlayerLoopTiming.Update, token.Token);
                    if (!IsActive || token.IsCancellationRequested || scope.aborted) return;
                    if (targets == null) WithScope(scope, () => Trigger(nodeId, port));
                    else
                    {
                        foreach (var target in targets)
                            if (target != null) Queue(target, target.Execute, scope, false);
                        Pump();
                    }
                } while (repeat);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { ReportError(ex.Message); }
            finally { PendingTasks = Math.Max(0, PendingTasks - 1); }
        }

        public void StartConditionWait(EventNodeBase node, float interval, int checks, Func<bool> condition,
            Action iteration, Action complete, Action timeout, CancellationToken external)
        {
            if (!IsActive || condition == null || float.IsNaN(interval) || float.IsInfinity(interval)) return;
            PollCondition(node, Math.Max(0f, interval), Math.Max(1, checks),
                condition, iteration, complete, timeout, external, Capture()).Forget();
        }

        private async UniTask PollCondition(EventNodeBase node, float interval, int checks, Func<bool> condition,
            Action iteration, Action complete, Action timeout, CancellationToken external, Context scope)
        {
            using var token = CancellationTokenSource.CreateLinkedTokenSource(stageLifetime.Token, external);
            PendingTasks++;
            try
            {
                for (int i = 0; i < checks; i++)
                {
                    if (!IsActive || token.IsCancellationRequested || scope.aborted) return;

                    // Each delayed check resumes from the original event context with its own dispatch budget.
                    var checkScope = scope.Copy();
                    bool ready = false;
                    WithScope(checkScope, () => ready = condition());
                    if (checkScope.aborted) return;
                    if (ready)
                    {
                        if (complete != null) Enqueue(node, complete, checkScope);
                        return;
                    }
                    if (iteration != null) Enqueue(node, iteration, checkScope);

                    if (interval > 0f) await UniTask.Delay(TimeSpan.FromSeconds(interval), cancellationToken: token.Token);
                    else await UniTask.Yield(PlayerLoopTiming.Update, token.Token);
                    if (checkScope.aborted) return;
                }
                if (timeout != null && IsActive && !token.IsCancellationRequested)
                    Enqueue(node, timeout, scope.Copy());
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { ReportError(ex.Message); }
            finally { PendingTasks = Math.Max(0, PendingTasks - 1); }
        }

        public void ChangeStage(string stage)
        {
            if (!IsActive) return;
            revision++;
            stageLifetime.Cancel();
            stageLifetime.Dispose();
            stageLifetime = new CancellationTokenSource();
            foreach (var node in graph.nodes) node?.OnStageExited();
            Stage = stage ?? string.Empty;
            foreach (var node in graph.nodes)
                if (node is OnStageEnterNode trigger && string.Equals(trigger.stageName, Stage, StringComparison.Ordinal))
                    Execute(trigger);
        }

        public Action BindCallback(Action action, EventNodeBase origin = null)
        {
            int boundRevision = revision;
            var scope = Capture();
            return () =>
            {
                if (IsActive && action != null && boundRevision == revision)
                    Enqueue(origin, action, scope.Copy());
            };
        }

        public Action<T> BindCallback<T>(Action<T> action, EventNodeBase origin = null)
        {
            int boundRevision = revision;
            var scope = Capture();
            return value =>
            {
                if (IsActive && action != null && boundRevision == revision)
                    Enqueue(origin, () => action(value), scope.Copy());
            };
        }

        public bool BindEntity(string name, object entity)
        {
            if (!IsActive || string.IsNullOrWhiteSpace(name) || entity == null) return false;
            namedEntities[name] = entity;
            return true;
        }

        public T GetEntity<T>(string name) =>
            name != null && namedEntities.TryGetValue(name, out var result) && result is T typed ? typed : default;

        public bool TryGetEventPosition(out int row, out int column)
        {
            row = context?.eventRow ?? 0;
            column = context?.eventColumn ?? 0;
            return context?.hasPosition ?? false;
        }

        public bool TrySpawnBudget()
        {
            if (!IsActive) return false;
            if (spawnFrame != Time.frameCount) { spawnFrame = Time.frameCount; frameSpawns = 0; }
            return ++frameSpawns <= 64;
        }

        public bool TrySpawnBullet()
        {
            if (!IsActive) return false;
            if (eventBullets.Count >= 1024)
            {
                eventBullets.RemoveAll(handle => handle.Value == null);
                if (eventBullets.Count >= 1024) return false;
            }
            if (bulletSpawnFrame != Time.frameCount)
            {
                bulletSpawnFrame = Time.frameCount;
                frameBulletSpawns = 0;
            }
            return ++frameBulletSpawns <= 128;
        }

        public EventBulletHandle TrackBullet(Bullet bullet)
        {
            if (!IsActive || bullet == null) return null;
            var handle = new EventBulletHandle(bullet);
            eventBullets.Add(handle);
            return handle;
        }

        public GameObject CreateObject(string name, Vector3 position)
        {
            if (!TrySpawnBudget()) return null;
            var item = new GameObject(string.IsNullOrEmpty(name) ? "Event object" : name);
            item.transform.position = position;
            objects.Add(Guid.NewGuid().ToString("N"), item);
            return item;
        }

        public string ObjectToken(GameObject item)
        {
            foreach (var entry in objects) if (entry.Value == item && item != null) return entry.Key;
            return string.Empty;
        }

        public bool OwnsObject(GameObject item) => !string.IsNullOrEmpty(ObjectToken(item));
        public GameObject ResolveObject(string token) => token != null && objects.TryGetValue(token, out var item) ? item : null;
        public bool DestroyObject(GameObject item)
        {
            string key = ObjectToken(item);
            if (string.IsNullOrEmpty(key)) return false;
            objects.Remove(key);
            Destroy(item);
            return true;
        }

        private static void Destroy(GameObject item)
        {
            if (item == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(item);
            else UnityEngine.Object.DestroyImmediate(item);
        }

        internal void ReportError(string error, string id = null)
        {
            ErrorCount++;
            LastError = error;
            EventNodeDiagnostics.Record(id, "错误", error, true, graph.graphId);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            stageLifetime.Cancel();
            lifetime.Cancel();
            pending.Clear();
            namedEntities.Clear();
            reading.Clear();
            foreach (var node in graph.nodes)
            {
                try { node?.OnRuntimeStopped(); }
                catch (Exception ex) { ReportError(ex.Message); }
            }
            foreach (var item in objects.Values) Destroy(item);
            objects.Clear();
            foreach (var projectile in eventBullets)
                if (projectile?.Value != null) projectile.Value.Die();
            eventBullets.Clear();
            PendingTasks = 0;
            stageLifetime.Dispose();
            lifetime.Dispose();
            if (graph.runtime == this) graph.runtime = null;
        }
    
        private Context Capture()
        {
            return context?.Copy() ?? new Context();
        }

        private void CaptureOutputs(EventNodeBase node, Context scope)
        {
            if (graph.executionVersion <= 0 || node == null) return;
            foreach (var port in node.GetOutputPorts())
            {
                if (port == null || port.portType == PortType.Trigger) continue;
                object value = node.ReadPortValue<object>(port.portName, null);
                if (value is System.Collections.IList list && value.GetType().GetConstructor(Type.EmptyTypes) != null &&
                    Activator.CreateInstance(value.GetType()) is System.Collections.IList copy)
                {
                    foreach (var item in list) copy.Add(item);
                    value = copy;
                }
                scope.values[node.nodeId + ":" + port.portName] = value;
            }
        }

        private void CheckBudget(string nodeId)
        {
            if (frame != Time.frameCount) { frame = Time.frameCount; frameSteps = 0; }
            if (++frameSteps > MaxFrameSteps)
                throw new InvalidOperationException($"EventNodeRuntime frame step budget exceeded at {nodeId}");
        }

        private void ClearObjects()
        {
            foreach (var item in objects.Values)
            {
                if (item != null) item.SetActive(false);
                Destroy(item);
            }
            objects.Clear();
            foreach (var b in eventBullets)
                if (b?.Value != null) b.Value.Die();
            eventBullets.Clear();
        }
}
}
