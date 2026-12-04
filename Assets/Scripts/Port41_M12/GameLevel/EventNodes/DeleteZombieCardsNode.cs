using System;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class DeleteZombieCardsNode : EventSuggestedNode
    {
        private int count;

        public DeleteZombieCardsNode()
        {
        }
        public override void Execute()
        {
            count = EventCardOperations.DeleteZombieCards(Input("僵尸类型", (ZombieType)0));
            Complete();
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("触发", PortType.Trigger, PortDirection.Input), new PortDefinition("僵尸类型", PortType.ZombieType, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("完成", PortType.Trigger, PortDirection.Output), new PortDefinition("删除数量", PortType.Int, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            return port == "删除数量" ? Result(count, fallback) : fallback;
        }
    }
}
