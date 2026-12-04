using System.Collections.Generic;
using System;
using UnityEngine;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class WhileLoopNode : EventNodeBase
    {
    private EventNodeBase conditionSource;
    private string conditionPort;
    private List<EventNodeBase> bodyTargets = new List<EventNodeBase>();

        public string trigger_PortName = "触发";
        public string condition_PortName = "条件";
        public string output_PortName = "循环体";
        public string index_PortName = "当前索引";
        public string exit_PortName = "done";
        private int currentIndex;

        public override void Execute()
        {
            int index = 0;
            void Loop()
            {
                if (Runtime == null) return;
                if (!Runtime.ReadLoopCondition(this, condition_PortName))
                {
                    TriggerConnectedNodes(exit_PortName);
                    return;
                }
                Runtime.ConsumeIteration(this);
                currentIndex = index++;
                Runtime.Continue(this, Loop);
                TriggerConnectedNodes(output_PortName);
            }
            Loop();
        }

        public override PortDefinition[] GetInputPorts() =>
            new[] { InputPort(trigger_PortName, legacyName: "trigger"), InputPort(condition_PortName, PortType.Bool, legacyName: "condition") };
        public override PortDefinition[] GetOutputPorts() =>
            new[] { OutputPort(output_PortName, legacyName: "body"), OutputPort(index_PortName, PortType.Int, legacyName: "index") };
        public override T GetPortValue<T>(string portName, T fallback) =>
            portName == index_PortName ? ConvertValue(currentIndex, fallback) : fallback;
    
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
            if (graph == null) return;
            var cond = graph.GetSourceNodes(nodeId, condition_PortName);
            conditionSource = cond.Count > 0 ? cond[0].sourceNode : null;
            conditionPort = cond.Count > 0 ? cond[0].sourcePortName : null;
            bodyTargets = graph.GetConnectedNodes(nodeId, output_PortName);
        }

        private bool ReadCondition(EventNodeRuntime runtime)
        {
            if (runtime != null) return runtime.ReadLoopCondition(this, condition_PortName);
            if (conditionSource != null) return conditionSource.ReadPortValue(conditionPort, false);
            return false;
        }
}
}
