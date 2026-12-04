using System;

namespace GameLevel.EventNodes
{
    public class OnMouseClickNode : EventNodeBase
    {
        public OnMouseClickNode() { }

        public string trigger_PortName = "触发";
        public string row_PortName = "行";
        public string column_PortName = "列";
        public string item_PortName = "手上的物品";
        public string isLeftButton_PortName = "是左键";

        private MouseClickData clickData;

        private string TriggerPort => string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName;
        private string RowPort => string.IsNullOrEmpty(row_PortName) ? "行" : row_PortName;
        private string ColumnPort => string.IsNullOrEmpty(column_PortName) ? "列" : column_PortName;
        private string ItemPort => string.IsNullOrEmpty(item_PortName) ? "手上的物品" : item_PortName;
        private string IsLeftPort => string.IsNullOrEmpty(isLeftButton_PortName) ? "是左键" : isLeftButton_PortName;

        public override PortDefinition[] GetInputPorts() => Array.Empty<PortDefinition>();

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(TriggerPort, PortType.Trigger, legacyName: "完成"),
            OutputPort(RowPort, PortType.Int, legacyName: "row"),
            OutputPort(ColumnPort, PortType.Int, legacyName: "column"),
            OutputPort(ItemPort, PortType.GameObject, legacyName: "item"),
            OutputPort(IsLeftPort, PortType.Bool, legacyName: "isLeftButton")
        };

        public override void Execute()
        {
            if (clickData != null) TriggerConnectedNodes(TriggerPort);
        }

        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            if (clickData == null) return defaultValue;
            if (portName == RowPort || portName == "行") return ConvertValue(clickData.row, defaultValue);
            if (portName == ColumnPort || portName == "列") return ConvertValue(clickData.column, defaultValue);
            if (portName == ItemPort || portName == "物品") return ConvertValue(clickData.itemOnMouse, defaultValue);
            if (portName == IsLeftPort || portName == "是否左键") return ConvertValue(clickData.isLeftButton, defaultValue);
            return defaultValue;
        }

        public void SetClickData(MouseClickData data) => clickData = data;
    }
}
