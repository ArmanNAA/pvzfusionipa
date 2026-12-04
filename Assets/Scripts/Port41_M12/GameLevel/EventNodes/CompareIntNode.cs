using System;
using UnityEngine;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class CompareIntNode : EventNodeBase
    {
        public string valueA_PortName = "值A";
        public string valueB_PortName = "值B";
        public string greater_PortName = "大于";
        public string less_PortName = "小于";
        public string equal_PortName = "等于";

        private int Compare()
        {
            int a = ReadInput(valueA_PortName, 0);
            int b = ReadInput(valueB_PortName, 0);
            return a.CompareTo(b);
        }
        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort(valueA_PortName, PortType.Int, legacyName: "a"),
            InputPort(valueB_PortName, PortType.Int, legacyName: "b")
        };
        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(greater_PortName, PortType.Bool, legacyName: "greater", alternateName: "isGreater"),
            OutputPort(less_PortName, PortType.Bool, legacyName: "less", alternateName: "isLess"),
            OutputPort(equal_PortName, PortType.Bool, legacyName: "equal", alternateName: "isEqual")
        };
        public override T GetPortValue<T>(string portName, T fallback)
        {
            if (portName == greater_PortName || portName == "isGreater") return ConvertValue(Compare() > 0, fallback);
            if (portName == less_PortName || portName == "isLess") return ConvertValue(Compare() < 0, fallback);
            if (portName == equal_PortName || portName == "isEqual") return ConvertValue(Compare() == 0, fallback);
            return fallback;
        }
    }
}
