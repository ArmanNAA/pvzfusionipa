using System;

namespace GameLevel.EventNodes
{
    public class NotNode : EventNodeBase
    {
        public NotNode() { }

        public string input_PortName = "输入";
        public string output_PortName = "输出";

        private string ValuePort => string.IsNullOrEmpty(input_PortName) ? "输入" : input_PortName;
        private string ResultPort => string.IsNullOrEmpty(output_PortName) ? "输出" : output_PortName;

        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort(ValuePort, PortType.Bool, legacyName: "input")
        };

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(ResultPort, PortType.Bool, legacyName: "output")
        };

        public override T GetPortValue<T>(string portName, T defaultValue) =>
            portName == ResultPort ? ConvertValue(!ReadInput(ValuePort, false), defaultValue) : defaultValue;

        public override void InitializeConnections(EventNodeGraph graph) => base.InitializeConnections(graph);
    }
}
