using System;

namespace GameLevel.EventNodes
{
    public class OnZombieSpawnNode : EventNodeBase
    {
        public OnZombieSpawnNode() { }

        public string trigger_PortName = "触发";
        public string zombie_PortName = "僵尸";

        private Zombie currentZombie;

        private string TriggerPort => string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName;
        private string EntityPort => string.IsNullOrEmpty(zombie_PortName) ? "僵尸" : zombie_PortName;

        public override PortDefinition[] GetInputPorts() => Array.Empty<PortDefinition>();

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(TriggerPort, PortType.Trigger, legacyName: "完成"),
            OutputPort(EntityPort, PortType.Zombie, legacyName: "zombie")
        };

        public override void Execute()
        {
            if (currentZombie != null) TriggerConnectedNodes(TriggerPort);
        }

        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            return (portName == EntityPort || portName == "僵尸") && currentZombie != null
                ? ConvertValue(currentZombie, defaultValue)
                : defaultValue;
        }

        public void SetZombie(Zombie zombie) => currentZombie = zombie;
    }
}
