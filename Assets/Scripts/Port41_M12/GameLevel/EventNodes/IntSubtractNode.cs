using System;

namespace GameLevel.EventNodes
{
    public class IntSubtractNode : EventNodeBase
    {
        public IntSubtractNode() { }

        public string a_PortName = "被减数";
        public string b_PortName = "减数";
        public string result_PortName = "差";

        private string LeftPort => string.IsNullOrEmpty(a_PortName) ? "被减数" : a_PortName;
        private string RightPort => string.IsNullOrEmpty(b_PortName) ? "减数" : b_PortName;
        private string ResultPort => string.IsNullOrEmpty(result_PortName) ? "差" : result_PortName;

        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort(LeftPort, PortType.Int, legacyName: "a"),
            InputPort(RightPort, PortType.Int, legacyName: "b")
        };

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(ResultPort, PortType.Int, legacyName: "result")
        };

        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            return portName == ResultPort
                ? ConvertValue(ReadInput(LeftPort, 0) - ReadInput(RightPort, 0), defaultValue)
                : defaultValue;
        }

        public override void InitializeConnections(EventNodeGraph graph) => base.InitializeConnections(graph);
    }
}
