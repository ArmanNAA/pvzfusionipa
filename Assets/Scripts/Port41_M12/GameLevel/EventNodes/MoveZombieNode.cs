using System;

namespace GameLevel.EventNodes
{
    public class MoveZombieNode : EventNodeBase
    {
        public MoveZombieNode() { }

        public string trigger_PortName = "触发";
        public string zombie_PortName = "僵尸";
        public string column_PortName = "目标列";
        public string row_PortName = "目标行";
        public string onMoved_PortName = "移动成功";
        public string movedZombie_PortName = "僵尸";

        private const string FractionalColumnPort = "目标列（小数）";
        private Zombie movedZombie;

        private string TriggerPort => string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName;
        private string ZombiePort => string.IsNullOrEmpty(zombie_PortName) ? "僵尸" : zombie_PortName;
        private string ColumnPort => string.IsNullOrEmpty(column_PortName) ? "目标列" : column_PortName;
        private string RowPort => string.IsNullOrEmpty(row_PortName) ? "目标行" : row_PortName;
        private string MovedPort => string.IsNullOrEmpty(onMoved_PortName) ? "移动成功" : onMoved_PortName;
        private string ZombieOutput => string.IsNullOrEmpty(movedZombie_PortName) ? "僵尸" : movedZombie_PortName;

        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort(TriggerPort, PortType.Trigger, legacyName: "trigger"),
            InputPort(ZombiePort, PortType.Zombie, legacyName: "zombie"),
            InputPort(ColumnPort, PortType.Int, legacyName: "column"),
            InputPort(RowPort, PortType.Int, legacyName: "row"),
            InputPort(FractionalColumnPort, PortType.Float)
        };

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(MovedPort, PortType.Trigger, legacyName: "onMoved"),
            OutputPort(ZombieOutput, PortType.Zombie, legacyName: "movedZombie")
        };

        public override void Execute()
        {
            movedZombie = null;
            var zombie = ReadInput<Zombie>(ZombiePort, null);
            var board = Runtime?.GetEntity<Board>("board") ?? Board.Instance;
            var mouse = Mouse.Instance;
            if (zombie == null || board == null || board != Board.Instance || zombie.board != board || mouse == null) return;

            int column = ReadInput(ColumnPort, zombie.Column);
            int row = ReadInput(RowPort, zombie.theZombieRow);
            if (row < 0 || row >= board.roadNum) return;
            float fractionalColumn = ReadInput(FractionalColumnPort, (float)column);
            if (!mouse.MoveZombie(zombie, EventCombatOperations.ColumnX(fractionalColumn, column), row, true)) return;
            movedZombie = zombie;
            TriggerConnectedNodes(MovedPort);
        }

        public override T GetPortValue<T>(string portName, T defaultValue) =>
            portName == ZombieOutput && movedZombie != null ? ConvertValue(movedZombie, defaultValue) : defaultValue;

        public override void InitializeConnections(EventNodeGraph graph) => base.InitializeConnections(graph);
    }
}
