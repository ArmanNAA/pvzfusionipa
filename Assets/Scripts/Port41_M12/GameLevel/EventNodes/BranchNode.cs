using System.Collections.Generic;
using System;
using UnityEngine;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class BranchNode : EventNodeBase
    {
    private EventNodeBase conditionSource;
    private string conditionPort;
    private List<EventNodeBase> thenTargets = new List<EventNodeBase>();
    private List<EventNodeBase> elseTargets = new List<EventNodeBase>();

        public string trigger_PortName = "触发";
        public string condition_PortName = "条件";
        public string then_PortName = "真（触发）";
        public string else_PortName = "假（停止）";
        public override void Execute() =>
            TriggerConnectedNodes(ReadInput(condition_PortName, false) ? then_PortName : else_PortName);
        public override PortDefinition[] GetInputPorts() =>
            new[] { InputPort(trigger_PortName, legacyName: "trigger"), InputPort(condition_PortName, PortType.Bool, legacyName: "condition") };
        public override PortDefinition[] GetOutputPorts() =>
            new[] { OutputPort(then_PortName, legacyName: "then"), OutputPort(else_PortName, legacyName: "else") };
    
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
            if (graph == null) return;
            var cond = graph.GetSourceNodes(nodeId, condition_PortName);
            conditionSource = cond.Count > 0 ? cond[0].sourceNode : null;
            conditionPort = cond.Count > 0 ? cond[0].sourcePortName : null;
            thenTargets = graph.GetConnectedNodes(nodeId, then_PortName);
            elseTargets = graph.GetConnectedNodes(nodeId, else_PortName);
        }
}
}
