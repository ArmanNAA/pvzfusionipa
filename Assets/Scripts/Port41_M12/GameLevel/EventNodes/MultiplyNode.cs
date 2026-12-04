using System;

namespace GameLevel.EventNodes
{
    public class MultiplyNode : EventNodeBase
    {
        public MultiplyNode() { }

        public string a_PortName = "A";
        public string b_PortName = "B";
        public string result_PortName = "积";

        private string LeftPort => string.IsNullOrEmpty(a_PortName) ? "A" : a_PortName;
        private string RightPort => string.IsNullOrEmpty(b_PortName) ? "B" : b_PortName;
        private string ResultPort => string.IsNullOrEmpty(result_PortName) ? "积" : result_PortName;

        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort(LeftPort, PortType.Float, legacyName: "a"),
            InputPort(RightPort, PortType.Float, legacyName: "b")
        };

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(ResultPort, PortType.Float, legacyName: "result")
        };

        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            return portName == ResultPort
                ? ConvertValue(ReadInput(LeftPort, 0f) * ReadInput(RightPort, 0f), defaultValue)
                : defaultValue;
        }

        public override void InitializeConnections(EventNodeGraph graph) => base.InitializeConnections(graph);
    }
}
