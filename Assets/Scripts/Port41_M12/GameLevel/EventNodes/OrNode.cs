using System;

namespace GameLevel.EventNodes
{
    public class OrNode : EventNodeBase
    {
        public OrNode() { }

        public string a_PortName = "条件A";
        public string b_PortName = "条件B";
        public string output_PortName = "结果";

        private string LeftPort => string.IsNullOrEmpty(a_PortName) ? "条件A" : a_PortName;
        private string RightPort => string.IsNullOrEmpty(b_PortName) ? "条件B" : b_PortName;
        private string ResultPort => string.IsNullOrEmpty(output_PortName) ? "结果" : output_PortName;

        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort(LeftPort, PortType.Bool, legacyName: "a"),
            InputPort(RightPort, PortType.Bool, legacyName: "b")
        };

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(ResultPort, PortType.Bool, legacyName: "output")
        };

        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            return portName == ResultPort
                ? ConvertValue(ReadInput(LeftPort, false) || ReadInput(RightPort, false), defaultValue)
                : defaultValue;
        }

        public override void InitializeConnections(EventNodeGraph graph) => base.InitializeConnections(graph);
    }
}
