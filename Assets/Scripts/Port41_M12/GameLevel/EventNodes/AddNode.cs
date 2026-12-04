using System;
using UnityEngine;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class AddNode : EventNodeBase
    {
        public string a_PortName = "A";
        public string b_PortName = "B";
        public string result_PortName = "结果";
        public override PortDefinition[] GetInputPorts() =>
            new[] { InputPort(a_PortName, PortType.Float, legacyName: "a"), InputPort(b_PortName, PortType.Float, legacyName: "b") };
        public override PortDefinition[] GetOutputPorts() => new[] { OutputPort(result_PortName, PortType.Float, legacyName: "value") };
        public override T GetPortValue<T>(string portName, T fallback) =>
            portName == result_PortName ? ConvertValue(ReadInput(a_PortName, 0f) + ReadInput(b_PortName, 0f), fallback) : fallback;
    }
}
