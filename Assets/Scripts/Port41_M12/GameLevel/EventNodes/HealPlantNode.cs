using System;
using UnityEngine;

namespace GameLevel.EventNodes
{
    public class HealPlantNode : EventNodeBase
    {
        public HealPlantNode() { }

        public string trigger_PortName = "触发";
        public string plant_PortName = "植物";
        public string healAmount_PortName = "回血量";
        public string onHealed_PortName = "回血成功";

        private string TriggerPort => string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName;
        private string PlantPort => string.IsNullOrEmpty(plant_PortName) ? "植物" : plant_PortName;
        private string AmountPort => string.IsNullOrEmpty(healAmount_PortName) ? "回血量" : healAmount_PortName;
        private string HealedPort => string.IsNullOrEmpty(onHealed_PortName) ? "回血成功" : onHealed_PortName;

        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort(TriggerPort, PortType.Trigger, legacyName: "trigger"),
            InputPort(PlantPort, PortType.Plant, legacyName: "plant"),
            InputPort(AmountPort, PortType.Float, legacyName: "healAmount")
        };

        public override PortDefinition[] GetOutputPorts() => Array.Empty<PortDefinition>();

        public override void Execute()
        {
            Plant plant = ReadInput<Plant>(PlantPort, null);
            if (plant == null)
            {
                EventNodeDebug.LogWarning($"[HealPlantNode] 植物对象为空，无法回血，节点ID: {nodeId}");
                return;
            }

            float amount = ReadInput(AmountPort, 0f);
            if (float.IsNaN(amount) || float.IsInfinity(amount)) return;
            plant.Recover(Mathf.RoundToInt(amount));
        }

        public override void InitializeConnections(EventNodeGraph graph) => base.InitializeConnections(graph);
    }
}
