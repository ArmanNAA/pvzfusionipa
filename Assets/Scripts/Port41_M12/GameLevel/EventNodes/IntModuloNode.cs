using System;

namespace GameLevel.EventNodes
{
    public class IntModuloNode : EventNodeBase
    {
        public IntModuloNode() { }

        public string a_PortName = "被除数";
        public string b_PortName = "除数";
        public string result_PortName = "余数";

        private string LeftPort => string.IsNullOrEmpty(a_PortName) ? "被除数" : a_PortName;
        private string RightPort => string.IsNullOrEmpty(b_PortName) ? "除数" : b_PortName;
        private string ResultPort => string.IsNullOrEmpty(result_PortName) ? "余数" : result_PortName;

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
            if (portName != ResultPort) return defaultValue;
            int left = ReadInput(LeftPort, 0);
            int right = ReadInput(RightPort, 0);
            if (right == 0)
            {
                EventNodeDebug.LogWarning($"[IntModuloNode] 除数为零！返回0，节点ID: {nodeId}");
                return ConvertValue(0, defaultValue);
            }
            return ConvertValue(unchecked((int)((long)left % right)), defaultValue);
        }

        public override void InitializeConnections(EventNodeGraph graph) => base.InitializeConnections(graph);
    }
}
