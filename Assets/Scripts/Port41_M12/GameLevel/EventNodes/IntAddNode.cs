using System;

namespace GameLevel.EventNodes
{
    public class IntAddNode : EventNodeBase
    {
        public IntAddNode() { }

        public string a_PortName = "A";
        public string b_PortName = "B";
        public string result_PortName = "和";

        private string LeftPort => string.IsNullOrEmpty(a_PortName) ? "A" : a_PortName;
        private string RightPort => string.IsNullOrEmpty(b_PortName) ? "B" : b_PortName;
        private string ResultPort => string.IsNullOrEmpty(result_PortName) ? "和" : result_PortName;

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
            return portName == ResultPort || portName == "result"
                ? ConvertValue(ReadInput(LeftPort, 0) + ReadInput(RightPort, 0), defaultValue)
                : defaultValue;
        }

        public override void InitializeConnections(EventNodeGraph graph) => base.InitializeConnections(graph);
    }
}
