using System.Collections.Generic;
using System;
using UnityEngine;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class CounterNode : EventNodeBase
    {
    private EventNodeBase resetSource;
    private string resetPort;
    private List<EventNodeBase> doneTargets = new List<EventNodeBase>();

        public string trigger_PortName = "触发";
        public string shouldReset_PortName = "是否重置";
        public string count_PortName = "计数";
        public string onCount_PortName = "计数完成";
        public int startValue;
        private int currentCount;
        private bool initialized;

        public override void Execute()
        {
            if (!initialized)
            {
                currentCount = startValue;
                initialized = true;
            }
            if (ReadInput(shouldReset_PortName, false)) currentCount = 0;
            else currentCount = unchecked(currentCount + 1);
            TriggerConnectedNodes(onCount_PortName);
        }
        public void Reset() { initialized = false; currentCount = startValue; }
        public override void OnRuntimeStopped() => Reset();
        public override PortDefinition[] GetInputPorts() =>
            new[] { InputPort(trigger_PortName, legacyName: "trigger"), InputPort(shouldReset_PortName, PortType.Bool, legacyName: "reset") };
        public override PortDefinition[] GetOutputPorts() =>
            new[] { OutputPort(count_PortName, PortType.Int, legacyName: "count"), OutputPort(onCount_PortName, legacyName: "done") };
        public override T GetPortValue<T>(string portName, T fallback) =>
            portName == count_PortName ? ConvertValue(initialized ? currentCount : startValue, fallback) : fallback;
    
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
            if (graph == null) return;
            doneTargets = graph.GetConnectedNodes(nodeId, onCount_PortName);
            var srcs = graph.GetSourceNodes(nodeId, shouldReset_PortName);
            resetSource = srcs.Count > 0 ? srcs[0].sourceNode : null;
            resetPort = srcs.Count > 0 ? srcs[0].sourcePortName : null;
        }
}
}
