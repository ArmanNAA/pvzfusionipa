namespace GameLevel.EventNodes
{
    public class IntVariableArithmeticNode : EventSuggestedNode
    {
        public IntVariableArithmeticNode() { }

        public EventArithmeticOperation operation;

        public override void Execute()
        {
            var variable = Input<IntVariableNode>("变量", null);
            if (variable == null)
            {
                Complete(false);
                return;
            }

            long left = variable.Value;
            long right = Input("操作数", 1);
            long result;
            switch (operation)
            {
                case EventArithmeticOperation.加: result = left + right; break;
                case EventArithmeticOperation.减: result = left - right; break;
                case EventArithmeticOperation.乘: result = left * right; break;
                case EventArithmeticOperation.除 when right != 0: result = left / right; break;
                case EventArithmeticOperation.取余 when right != 0: result = left % right; break;
                case EventArithmeticOperation.除:
                case EventArithmeticOperation.取余:
                    Reject("除数不能为0");
                    return;
                default:
                    Complete(false);
                    return;
            }

            if (result < int.MinValue || result > int.MaxValue)
            {
                Reject("整数运算溢出，原值保留");
                return;
            }
            variable.Value = (int)result;
            Complete(true);
        }

        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort("触发"),
            InputPort("变量", PortType.IntVariable),
            InputPort("操作数", PortType.Int)
        };

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort("完成"),
            OutputPort("失败"),
            OutputPort("变量", PortType.IntVariable),
            OutputPort("结果", PortType.Int)
        };

        public override T GetPortValue<T>(string port, T fallback)
        {
            if (port != "变量" && port != "结果") return fallback;
            var variable = Input<IntVariableNode>("变量", null);
            return port == "变量" ? Result(variable, fallback) : Result(variable?.Value ?? 0, fallback);
        }

        public override int ShowEditorUI(RuntimeNodeUI ui) =>
            NodeEditorControls.Enum(ui, operation, value => operation = value);
    }
}
