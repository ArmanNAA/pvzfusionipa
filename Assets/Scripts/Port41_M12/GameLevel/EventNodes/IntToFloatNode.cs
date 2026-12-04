using System;

namespace GameLevel.EventNodes
{
    public class IntToFloatNode : EventNodeBase
    {
        public IntToFloatNode() { }

        public string int_PortName = "整数";
        public string float_PortName = "浮点数";

        private string ValuePort => string.IsNullOrEmpty(int_PortName) ? "整数" : int_PortName;
        private string ResultPort => string.IsNullOrEmpty(float_PortName) ? "浮点数" : float_PortName;

        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort(ValuePort, PortType.Int, legacyName: "int")
        };

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(ResultPort, PortType.Float, legacyName: "float")
        };

        public override T GetPortValue<T>(string portName, T defaultValue) =>
            portName == ResultPort ? ConvertValue((float)ReadInput(ValuePort, 0), defaultValue) : defaultValue;

        public override void InitializeConnections(EventNodeGraph graph) => base.InitializeConnections(graph);
    }
}
