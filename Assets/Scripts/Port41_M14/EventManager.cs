using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

public static class EventManager
{
    private static readonly Dictionary<GameEvent, ListenerList<Action>> Signals = new Dictionary<GameEvent, ListenerList<Action>>();
    private static readonly Dictionary<GameEvent, ListenerList<Action<object>>> Payloads = new Dictionary<GameEvent, ListenerList<Action<object>>>();
    private static readonly ListenerList<Action<DamageInfo>> DamageListeners = new ListenerList<Action<DamageInfo>>();

    public static bool enableLog;

    public static void AddListener(GameEvent eventName, Action listener, bool dontDestroy = false) =>
        AddListener(eventName, listener, null, dontDestroy);

    public static void AddListener(GameEvent eventName, Action listener, Object owner, bool dontDestroy = false) =>
        GetOrCreate(Signals, eventName)?.Add(listener, owner, dontDestroy);

    public static void AddListener_obj(GameEvent eventName, Action<object> listener, bool dontDestroy = false) =>
        AddListener_obj(eventName, listener, null, dontDestroy);

    public static void AddListener_obj(GameEvent eventName, Action<object> listener, Object owner, bool dontDestroy = false) =>
        GetOrCreate(Payloads, eventName)?.Add(listener, owner, dontDestroy);

    public static void AddListenerOnce(GameEvent eventName, Action listener) =>
        AddListenerOnce(eventName, listener, null);

    public static void AddListenerOnce(GameEvent eventName, Action listener, Object owner) =>
        GetOrCreate(Signals, eventName)?.Add(listener, owner, once: true);

    public static void AddListenerOnZombieTakeDamage(Action<DamageInfo> action) =>
        AddListenerOnZombieTakeDamage(action, null);

    public static void AddListenerOnZombieTakeDamage(Action<DamageInfo> action, Object owner) =>
        DamageListeners.Add(action, owner);

    public static void RemoveListener(GameEvent eventName, Action listener)
    {
        if (listener == null) return;
        if (Signals.TryGetValue(eventName, out var list) && list != null)
            list.Remove(listener);
        if (enableLog) Debug.Log($"[EventManager] Removed Action listener for {eventName}");
    }

    public static void RemoveListener(GameEvent eventName, Action<object> listener)
    {
        if (listener == null) return;
        if (Payloads.TryGetValue(eventName, out var list) && list != null)
            list.Remove(listener);
        if (enableLog) Debug.Log($"[EventManager] Removed Action<object> listener for {eventName}");
    }

    public static void RemoveListenerOnZombieTakeDamage(Action<DamageInfo> action) =>
        DamageListeners.Remove(action);

    public static void ClearAllEvents()
    {
        Clear(keepPersistent: true);
        DamageListeners.Clear(keepPersistent: true);
        if (enableLog) Debug.Log($"[EventManager] Cleared non-persistent events; remaining={ActiveListenerCount}");
    }

    public static void ForceClearAllEvents() => Clear(keepPersistent: false);

    public static void RemoveOwner(Object owner)
    {
        if (ReferenceEquals(owner, null)) return;
        foreach (var list in Signals.Values) list.RemoveOwner(owner);
        foreach (var list in Payloads.Values) list.RemoveOwner(owner);
        DamageListeners.RemoveOwner(owner);
    }

    public static int GetDontDestroyListenerCount() => Count(persistentOnly: true);

    public static int ActiveListenerCount => Count(persistentOnly: false);

    public static int GetListenerCount(GameEvent eventName) =>
        (Get(Signals, eventName)?.Count(false) ?? 0) + (Get(Payloads, eventName)?.Count(false) ?? 0);

    public static bool HasListener(GameEvent eventName) => GetListenerCount(eventName) > 0;

    public static void TriggerEvent(GameEvent eventName) => TriggerEvent(eventName, null);

    public static void TriggerEvent(GameEvent eventName, object data)
    {
        if (enableLog) Debug.Log($"[EventManager] {eventName}");
        var signals = Get(Signals, eventName);
        var payloads = Get(Payloads, eventName);
        // Take both queue limits before invoking a listener. A candidate added during delivery waits
        // for the next trigger, even when it belongs to the other callback signature.
        int signalLimit = signals?.Length ?? 0;
        int payloadLimit = payloads?.Length ?? 0;
        signals?.BeginDispatch();
        payloads?.BeginDispatch();
        try
        {
            signals?.Dispatch(signalLimit, (byte)0, static (callback, _) => callback());
            payloads?.Dispatch(payloadLimit, data, static (callback, value) => callback(value));
        }
        finally
        {
            signals?.EndDispatch();
            payloads?.EndDispatch();
        }
    }

    public static void TriggerEventOnZombieTakeDamage(DamageInfo info)
    {
        if (enableLog) Debug.Log($"[EventManager] Zombie damage: {info.damage}");
        DamageListeners.BeginDispatch();
        try
        {
            DamageListeners.Dispatch(DamageListeners.Length, info, static (callback, value) => callback(value));
        }
        finally
        {
            DamageListeners.EndDispatch();
        }
        // Box the struct only if that notification actually has a listener.
        if (HasListener(GameEvent.OnZombieDamaged)) TriggerEvent(GameEvent.OnZombieDamaged, info);
    }

    private static ListenerList<T> Get<T>(Dictionary<GameEvent, ListenerList<T>> source, GameEvent name) where T : Delegate =>
        source.TryGetValue(name, out var listeners) ? listeners : null;

    private static ListenerList<T> GetOrCreate<T>(Dictionary<GameEvent, ListenerList<T>> source, GameEvent name) where T : Delegate
    {
        var listeners = Get(source, name);
        if (listeners != null || !Enum.IsDefined(typeof(GameEvent), name)) return listeners;
        listeners = new ListenerList<T>();
        source.Add(name, listeners);
        return listeners;
    }

    private static int Count(bool persistentOnly)
    {
        int count = DamageListeners.Count(persistentOnly);
        foreach (var list in Signals.Values) count += list.Count(persistentOnly);
        foreach (var list in Payloads.Values) count += list.Count(persistentOnly);
        return count;
    }

    private static void Clear(bool keepPersistent)
    {
        foreach (var list in Signals.Values) list.Clear(keepPersistent);
        foreach (var list in Payloads.Values) list.Clear(keepPersistent);
        DamageListeners.Clear(keepPersistent);
    }

    private sealed class ListenerList<T> where T : Delegate
    {
        private sealed class Listener
        {
            public T Callback;
            public Object Owner;
            public bool Persistent;
            public bool Once;

            public bool IsAlive => Callback != null && (ReferenceEquals(Owner, null) || Owner != null);
        }

        private readonly List<Listener> entries = new List<Listener>();
        private int depth;
        private bool dirty;
        private bool shrink;

        public int Length => entries.Count;

        public void Add(T listener, Object owner, bool persistent = false, bool once = false)
        {
            if (listener == null || !ReferenceEquals(owner, null) && owner == null) return;
            foreach (var callback in listener.GetInvocationList())
            {
                var target = owner ?? callback.Target as Object;
                if (!ReferenceEquals(target, null) && target == null) continue;
                entries.Add(new Listener { Callback = (T)callback, Owner = target, Persistent = persistent, Once = once });
            }
        }

        public void Remove(T listener)
        {
            if (listener == null) return;
            // Like delegate removal, an individual unsubscribe removes the most recent registration.
            foreach (var callback in listener.GetInvocationList())
            {
                int index = entries.FindLastIndex(entry => Equals(entry.Callback, callback));
                if (index >= 0) RemoveAt(index);
            }
            Compact();
        }

        public void RemoveOwner(Object owner)
        {
            for (int i = 0; i < entries.Count; i++)
                if (ReferenceEquals(entries[i].Owner, owner) || !entries[i].IsAlive) RemoveAt(i);
            Compact();
        }

        public void Clear(bool keepPersistent)
        {
            for (int i = 0; i < entries.Count; i++)
                if (!keepPersistent || !entries[i].Persistent || !entries[i].IsAlive) RemoveAt(i);
            shrink = true;
            Compact();
        }

        public int Count(bool persistentOnly)
        {
            int count = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (!entry.IsAlive) RemoveAt(i);
                else if (!persistentOnly || entry.Persistent) count++;
            }
            Compact();
            return count;
        }

        public void BeginDispatch() => depth++;

        public void EndDispatch()
        {
            depth--;
            Compact();
        }

        public void Dispatch<TData>(int limit, TData data, Action<T, TData> invoke)
        {
            for (int i = 0; i < limit; i++)
            {
                var entry = entries[i];
                if (!entry.IsAlive)
                {
                    RemoveAt(i);
                    continue;
                }
                T callback = entry.Callback;
                if (entry.Once) RemoveAt(i);
                try { invoke(callback, data); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        private void RemoveAt(int index)
        {
            entries[index].Callback = null;
            entries[index].Owner = null;
            dirty = true;
        }

        private void Compact()
        {
            if (depth != 0) return;
            if (dirty) entries.RemoveAll(static entry => entry.Callback == null);
            if (shrink && entries.Capacity > 64) entries.TrimExcess();
            dirty = shrink = false;
        }
    }
}
