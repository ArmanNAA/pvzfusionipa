using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameLevel.EventNodes
{
    public static class EventNodeDiagnostics
    {
        public sealed class Entry
        {
            public string graphId;
            public string nodeId;
            public string action;
            public string message;
            public float time;
            public bool error;

            public Entry() { }
        }

        public static bool Enabled;
        public static bool Recording = true;
        public static readonly List<Entry> Entries = new List<Entry>();

        public static void Record(string nodeId, string action, string message, bool error = false, string graphId = null)
        {
            if (!Recording && !error) return;
            if (Entries.Count >= 256) Entries.RemoveAt(0);
            Entries.Add(new Entry
            {
                graphId = graphId,
                nodeId = nodeId ?? string.Empty,
                action = action ?? string.Empty,
                message = message ?? string.Empty,
                time = Time.realtimeSinceStartup,
                error = error,
            });
            if (error && Enabled)
                Debug.LogWarning($"[EventNode:{nodeId}] {action}: {message}");
        }

        private static void Reset()
        {
            Entries.Clear();
        }
    }
}
