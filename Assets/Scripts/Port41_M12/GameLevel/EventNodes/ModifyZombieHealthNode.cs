using System;

namespace GameLevel.EventNodes
{
    public class ModifyZombieHealthNode : EventNodeBase
    {
        public ModifyZombieHealthNode() { }

        public string trigger_PortName = "触发";
        public string zombie_PortName = "僵尸";
        public string ratio_PortName = "血量倍率";
        public string onModified_PortName = "修改成功";
        public string zombieOut_PortName = "僵尸";

        private Zombie target;

        private string TriggerPort => string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName;
        private string EntityPort => string.IsNullOrEmpty(zombie_PortName) ? "僵尸" : zombie_PortName;
        private string AmountPort => string.IsNullOrEmpty(ratio_PortName) ? "血量倍率" : ratio_PortName;
        private string ModifiedPort => string.IsNullOrEmpty(onModified_PortName) ? "修改成功" : onModified_PortName;
        private string EntityOutput => string.IsNullOrEmpty(zombieOut_PortName) ? "僵尸" : zombieOut_PortName;

        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort(TriggerPort, PortType.Trigger, legacyName: "trigger"),
            InputPort(EntityPort, PortType.Zombie, legacyName: "zombie"),
            InputPort(AmountPort, PortType.Float, legacyName: "ratio")
        };

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(ModifiedPort, PortType.Trigger, legacyName: "onModified"),
            OutputPort(EntityOutput, PortType.Zombie, legacyName: "zombieOut")
        };

        public override void Execute()
        {
            target = ReadInput<Zombie>(EntityPort, null);
            if (target == null) return;

            float value = ReadInput(AmountPort, 1f);
            if (float.IsNaN(value) || float.IsInfinity(value)) return;
            Lawnf.SetZombieHealth(target, value);
            TriggerConnectedNodes(ModifiedPort);
        }

        public override T GetPortValue<T>(string portName, T defaultValue) =>
            portName == EntityOutput && target != null ? ConvertValue(target, defaultValue) : defaultValue;

        public override void InitializeConnections(EventNodeGraph graph) => base.InitializeConnections(graph);
    }
}
