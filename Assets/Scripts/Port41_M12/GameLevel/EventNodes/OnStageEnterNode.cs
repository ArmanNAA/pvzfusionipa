using System;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class OnStageEnterNode : EventNodeBase
    {
        public string stageName = "战斗";
        public override void Execute() => TriggerConnectedNodes("触发");
        public override int ShowEditorUI(RuntimeNodeUI ui) =>
            NodeEditorControls.Text(ui, "进入阶段名称", stageName, value => stageName = value);
        public override PortDefinition[] GetInputPorts() => Array.Empty<PortDefinition>();
        public override PortDefinition[] GetOutputPorts() => new[] { OutputPort("触发") };
    }
}
