using System;
using System.Collections.Generic;
using PlantType = MixData.PlantType;

namespace GameLevel.EventNodes
{
    public class MergePlantTypeListsNode : EventNodeBase
    {
        public MergePlantTypeListsNode() { }

        public string listA_PortName = "列表A";
        public string listB_PortName = "列表B";
        public string mergedList_PortName = "合并列表";
        public string count_PortName = "列表长度";

        private string FirstPort => string.IsNullOrEmpty(listA_PortName) ? "列表A" : listA_PortName;
        private string SecondPort => string.IsNullOrEmpty(listB_PortName) ? "列表B" : listB_PortName;
        private string MergedPort => string.IsNullOrEmpty(mergedList_PortName) ? "合并列表" : mergedList_PortName;
        private string CountPort => string.IsNullOrEmpty(count_PortName) ? "列表长度" : count_PortName;

        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort(FirstPort, PortType.PlantTypeList, legacyName: "listA"),
            InputPort(SecondPort, PortType.PlantTypeList, legacyName: "listB")
        };

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(MergedPort, PortType.PlantTypeList, legacyName: "mergedList"),
            OutputPort(CountPort, PortType.Int, legacyName: "count")
        };

        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            bool count = portName == CountPort || portName == "数量";
            if (!count && portName != MergedPort) return defaultValue;
            var first = ReadInput<List<PlantType>>(FirstPort, null);
            var second = ReadInput<List<PlantType>>(SecondPort, null);
            if (count) return ConvertValue((first?.Count ?? 0) + (second?.Count ?? 0), defaultValue);
            var merged = new List<PlantType>();
            if (first != null) merged.AddRange(first);
            if (second != null) merged.AddRange(second);
            return ConvertValue(merged, defaultValue);
        }

        public override void InitializeConnections(EventNodeGraph graph) => base.InitializeConnections(graph);
    }
}
