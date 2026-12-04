using System;

namespace GameLevel.EventNodes
{
    public class ModifyPlantAttackNode : EventNodeBase
    {
        public ModifyPlantAttackNode() { }

        public string trigger_PortName = "触发";
        public string plant_PortName = "植物";
        public string multiplier_PortName = "攻击力加成x100%";
        public string onModified_PortName = "修改成功";
        public string plantOut_PortName = "植物";

        private Plant target;

        private string TriggerPort => string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName;
        private string EntityPort => string.IsNullOrEmpty(plant_PortName) ? "植物" : plant_PortName;
        private string AmountPort => string.IsNullOrEmpty(multiplier_PortName) ? "攻击力加成x100%" : multiplier_PortName;
        private string ModifiedPort => string.IsNullOrEmpty(onModified_PortName) ? "修改成功" : onModified_PortName;
        private string EntityOutput => string.IsNullOrEmpty(plantOut_PortName) ? "植物" : plantOut_PortName;

        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort(TriggerPort, PortType.Trigger, legacyName: "trigger"),
            InputPort(EntityPort, PortType.Plant, legacyName: "plant"),
            InputPort(AmountPort, PortType.Float, legacyName: "multiplier")
        };

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(ModifiedPort, PortType.Trigger, legacyName: "onModified"),
            OutputPort(EntityOutput, PortType.Plant, legacyName: "plantOut")
        };

        public override void Execute()
        {
            target = ReadInput<Plant>(EntityPort, null);
            if (target == null) return;

            float value = ReadInput(AmountPort, 1f);
            if (float.IsNaN(value) || float.IsInfinity(value)) return;
            target.ModifyDamage(PlantDamageAdder.EventNode, value);
            TriggerConnectedNodes(ModifiedPort);
        }

        public override T GetPortValue<T>(string portName, T defaultValue) =>
            portName == EntityOutput && target != null ? ConvertValue(target, defaultValue) : defaultValue;

        public override void InitializeConnections(EventNodeGraph graph) => base.InitializeConnections(graph);
    }
}
