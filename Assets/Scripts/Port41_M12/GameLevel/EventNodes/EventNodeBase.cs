using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace GameLevel.EventNodes
{
    [Serializable]
    public abstract class EventNodeBase
    {
        public List<NodeInputDefault> inputDefaults = new List<NodeInputDefault>();
        internal EventNodeGraph ownerGraph;
        public string nodeId = Guid.NewGuid().ToString("N");
        public string nodeType;
        public Vector2 position;
        public string nodeName;

        public EventNodeGraph OwnerGraph => ownerGraph;
        protected EventNodeRuntime Runtime => ownerGraph?.Runtime;
        protected Action<T> BindAction<T>(Action<T> action) => Runtime?.BindCallback(action, this);
        protected Action BindAction(Action action) => Runtime?.BindCallback(action, this);
        public virtual void Execute() { }
        public abstract PortDefinition[] GetInputPorts();
        public abstract PortDefinition[] GetOutputPorts();
        public virtual T GetPortValue<T>(string portName, T defaultValue) => defaultValue;
        public virtual void InitializeConnections(EventNodeGraph graph)
        {
            ownerGraph = graph;
            if (string.IsNullOrEmpty(nodeType)) nodeType = GetType().Name;
        }
        public virtual void OnBoardStart(Board board) { }
        public virtual void OnRuntimeStopped() { }
        public virtual void OnStageExited() { }
        public T ReadInput<T>(string portName, T defaultValue) => Runtime != null ? Runtime.Read(this, portName, defaultValue) : defaultValue;
        public T ReadPortValue<T>(string portName, T defaultValue) =>
            GetPortValue(ownerGraph != null ? ownerGraph.OutputPortName(nodeId, portName) : portName, defaultValue);
        public void Run() => Runtime?.Execute(this);
        public virtual int ShowEditorUI(RuntimeNodeUI ui) => 0;
        protected void TriggerConnectedNodes(string portName)
        {
            if (Runtime != null) { Runtime.Trigger(nodeId, portName); return; }
            if (ownerGraph == null) return;
            var targets = ownerGraph.GetConnectedNodes(nodeId, portName);
            foreach (var t in targets)
            {
                if (t != null) t.Execute();
                else Debug.LogWarning($"[EventNode] Null target connected on port '{portName}'");
            }
        }

        protected static PortDefinition InputPort(string name, PortType type = PortType.Trigger, string legacyName = null) =>
            new PortDefinition(name, type, PortDirection.Input) { legacyName = legacyName };
        protected static PortDefinition OutputPort(string name, PortType type = PortType.Trigger,
            string legacyName = null, string alternateName = null) =>
            new PortDefinition(name, type, PortDirection.Output) { legacyName = legacyName, alternateName = alternateName };

        internal static T ConvertValue<T>(object value, T fallback)
        {
            if (value is T result) return result;
            if (value == null) return fallback;
            Type target = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
            try
            {
                if (target.IsEnum)
                {
                    if (value is string name && Enum.TryParse(target, name, true, out var member))
                        return (T)member;
                    return (T)Enum.ToObject(target, Convert.ToInt32(value, CultureInfo.InvariantCulture));
                }
                return (T)Convert.ChangeType(value, target, CultureInfo.InvariantCulture);
            }
            catch (Exception ex) when (ex is FormatException || ex is InvalidCastException || ex is OverflowException)
            {
                return fallback;
            }
        }
    }
}
