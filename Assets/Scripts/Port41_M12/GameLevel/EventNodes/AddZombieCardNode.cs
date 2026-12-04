using System;
using UnityEngine;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class AddZombieCardNode : EventSuggestedNode
    {
        private GameObject card;

        public AddZombieCardNode()
        {
        }
        public override void Execute()
        {
            card = null;
            ZombieType zt = Input("僵尸类型", (ZombieType)0);
            int price = Input("价格", -1);
            float cd = Input("冷却秒数", -1f);
            bool ready = Input("立即可用", true);
            if (!Enum.IsDefined(typeof(ZombieType), zt) || price < -1
                || price > EventCardOperations.MaximumZombieCardValue || !Finite(cd)
                || cd < -1f || cd > EventCardOperations.MaximumZombieCardValue)
            {
                Complete(false);
                return;
            }
            var packet = EventCardOperations.AddZombieCard(zt, price, cd, ready);
            if (packet != null) card = packet.gameObject;
            Complete(packet != null);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("触发", PortType.Trigger, PortDirection.Input), new PortDefinition("僵尸类型", PortType.ZombieType, PortDirection.Input), new PortDefinition("价格", PortType.Int, PortDirection.Input), new PortDefinition("冷却秒数", PortType.Float, PortDirection.Input), new PortDefinition("立即可用", PortType.Bool, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("完成", PortType.Trigger, PortDirection.Output), new PortDefinition("失败", PortType.Trigger, PortDirection.Output), new PortDefinition("卡牌对象", PortType.GameObject, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            if (port == "卡牌对象") return Result(card, fallback);
            return fallback;
        }
    }
}
