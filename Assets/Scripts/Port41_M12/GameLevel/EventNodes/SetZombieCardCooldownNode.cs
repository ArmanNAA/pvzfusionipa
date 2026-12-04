using System;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class SetZombieCardCooldownNode : EventSuggestedNode
    {
        private int count;

        public SetZombieCardCooldownNode()
        {
        }
        public override void Execute()
        {
            count = 0;
            float total = Input("总秒数", 5f);
            float rem = Input("剩余秒数", 0f);
            if (!Finite(total) || total < 0f || total > EventCardOperations.MaximumZombieCardValue
                || !Finite(rem) || rem < 0f || rem > total)
            {
                Complete(false);
                return;
            }
            var zt = Input("僵尸类型", (ZombieType)0);
            foreach (var card in EventCardOperations.GetZombieCards(zt))
            {
                EventCardOperations.SetZombieCardCooldown(card, total, rem);
                count++;
            }
            Complete(true);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("触发", PortType.Trigger, PortDirection.Input), new PortDefinition("僵尸类型", PortType.ZombieType, PortDirection.Input), new PortDefinition("总秒数", PortType.Float, PortDirection.Input), new PortDefinition("剩余秒数", PortType.Float, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("完成", PortType.Trigger, PortDirection.Output), new PortDefinition("失败", PortType.Trigger, PortDirection.Output), new PortDefinition("修改数量", PortType.Int, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            return port == "修改数量" ? Result(count, fallback) : fallback;
        }
    }

    [Serializable, UnityEngine.Scripting.Preserve]
    public sealed class GetZombieCardCooldownNode : EventSuggestedNode
    {
        public override PortDefinition[] GetInputPorts() => new[]
        {
            new PortDefinition("僵尸类型", PortType.ZombieType, PortDirection.Input)
        };

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            new PortDefinition("总秒数", PortType.Float, PortDirection.Output),
            new PortDefinition("剩余秒数", PortType.Float, PortDirection.Output),
            new PortDefinition("存在", PortType.Bool, PortDirection.Output)
        };

        public override T GetPortValue<T>(string port, T fallback)
        {
            var type = Input("僵尸类型", (ZombieType)0);
            bool found = EventCardOperations.TryGetZombieCardCooldown(type, out float duration, out float remaining);
            switch (port)
            {
                case "存在": return Result(found, fallback);
                case "总秒数": return Result(duration, fallback);
                case "剩余秒数": return Result(remaining, fallback);
                default: return fallback;
            }
        }
    }
}
