using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using System;
using UnityEngine;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class WaitNode : EventNodeBase
    {
    private EventNodeBase durationSource;
    private string durationPort;
    private List<EventNodeBase> doneTargets = new List<EventNodeBase>();

        public string trigger_PortName = "触发";
        public string duration_PortName = "等待时间";
        public string output_PortName = "触发";
        public float duration;
        public override void Execute()
        {
            float d = durationSource != null ? durationSource.ReadPortValue(durationPort, duration) : ReadInput(duration_PortName, duration);
            if (d < 0f) d = 0f;
            if (Runtime != null)
            {
                Runtime.StartWait(nodeId, output_PortName, d, default);
                return;
            }
            TriggerConnectedNodes(output_PortName);
        }
        public override PortDefinition[] GetInputPorts() =>
            new[] { InputPort(trigger_PortName, legacyName: "trigger"), InputPort(duration_PortName, PortType.Float, legacyName: "duration") };
        public override PortDefinition[] GetOutputPorts() => new[] { OutputPort(output_PortName, legacyName: "done") };
    
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
            if (graph == null) return;
            var srcs = graph.GetSourceNodes(nodeId, duration_PortName);
            durationSource = srcs.Count > 0 ? srcs[0].sourceNode : null;
            durationPort = srcs.Count > 0 ? srcs[0].sourcePortName : null;
            doneTargets = graph.GetConnectedNodes(nodeId, output_PortName);
        }
}
}
