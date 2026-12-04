using System;

namespace GameLevel.EventNodes
{
    public class MovePlantNode : EventNodeBase
    {
        public MovePlantNode() { }

        public string trigger_PortName = "触发";
        public string plant_PortName = "植物";
        public string column_PortName;
        public string row_PortName;
        public string force_PortName = "强制";
        public string onMoved_PortName = "移动成功";
        public string movedPlant_PortName = "植物";

        private Plant movedPlant;

        private string TriggerPort => string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName;
        private string PlantPort => string.IsNullOrEmpty(plant_PortName) ? "植物" : plant_PortName;
        private string ColumnPort => string.IsNullOrEmpty(column_PortName) ? "列" : column_PortName;
        private string RowPort => string.IsNullOrEmpty(row_PortName) ? "行" : row_PortName;
        private string ForcePort => string.IsNullOrEmpty(force_PortName) ? "强制" : force_PortName;
        private string MovedPort => string.IsNullOrEmpty(onMoved_PortName) ? "移动成功" : onMoved_PortName;
        private string PlantOutput => string.IsNullOrEmpty(movedPlant_PortName) ? "植物" : movedPlant_PortName;

        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort(TriggerPort, PortType.Trigger, legacyName: "trigger"),
            InputPort(PlantPort, PortType.Plant, legacyName: "plant"),
            InputPort(ColumnPort, PortType.Int),
            InputPort(RowPort, PortType.Int),
            InputPort(ForcePort, PortType.Bool, legacyName: "force")
        };

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(MovedPort, PortType.Trigger, legacyName: "onMoved"),
            OutputPort(PlantOutput, PortType.Plant, legacyName: "movedPlant")
        };

        public override void Execute()
        {
            movedPlant = null;
            var plant = ReadInput<Plant>(PlantPort, null);
            var board = Runtime?.GetEntity<Board>("board") ?? Board.Instance;
            if (plant == null || board == null || board != Board.Instance || plant.board != board || board.createPlant == null) return;

            int column = ReadInput(ColumnPort, 0);
            int row = ReadInput(RowPort, 0);
            bool force = ReadInput(ForcePort, false);
            var instance = board.createPlant.SetPlant(column, row, plant.thePlantType, plant.gameObject, isFreeSet: force);
            if (instance == null || !instance.TryGetComponent(out movedPlant)) return;
            TriggerConnectedNodes(MovedPort);
        }

        public override T GetPortValue<T>(string portName, T defaultValue) =>
            portName == PlantOutput && movedPlant != null ? ConvertValue(movedPlant, defaultValue) : defaultValue;

        public override void InitializeConnections(EventNodeGraph graph) => base.InitializeConnections(graph);
    }
}
