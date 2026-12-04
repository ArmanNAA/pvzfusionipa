using System;

namespace GameLevel.EventNodes
{
    public class OnPlantDeathCompleteNode : EventNodeBase
    {
        public OnPlantDeathCompleteNode() { }

        public string trigger_PortName = "触发";
        public string plant_PortName = "植物";
        public string dieReason_PortName = "死亡原因";

        private Plant currentPlant;
        private int dieReason;

        private string TriggerPort => string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName;
        private string EntityPort => string.IsNullOrEmpty(plant_PortName) ? "植物" : plant_PortName;
        private string ReasonPort => string.IsNullOrEmpty(dieReason_PortName) ? "死亡原因" : dieReason_PortName;

        public override PortDefinition[] GetInputPorts() => Array.Empty<PortDefinition>();

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(TriggerPort, PortType.Trigger, legacyName: "完成"),
            OutputPort(EntityPort, PortType.Plant, legacyName: "plant"),
            OutputPort(ReasonPort, PortType.Int, legacyName: "dieReason")
        };

        public override void Execute()
        {
            if (currentPlant != null) TriggerConnectedNodes(TriggerPort);
        }

        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            if (portName == ReasonPort || portName == "死亡原因") return ConvertValue(dieReason, defaultValue);
            return (portName == EntityPort || portName == "植物") && currentPlant != null
                ? ConvertValue(currentPlant, defaultValue)
                : defaultValue;
        }

        public void SetPlantDeath(Plant plant, DieReason reason)
        {
            currentPlant = plant;
            dieReason = (int)reason;
        }
    }
}
