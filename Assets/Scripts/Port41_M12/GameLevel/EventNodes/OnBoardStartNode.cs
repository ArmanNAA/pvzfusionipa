using System;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class OnBoardStartNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public override void OnBoardStart(Board board) => Run();
        public override void Execute() => TriggerConnectedNodes(trigger_PortName);
        public override PortDefinition[] GetInputPorts() => Array.Empty<PortDefinition>();
        public override PortDefinition[] GetOutputPorts() => new[] { OutputPort(trigger_PortName, legacyName: "trigger") };
    }
}
