using UnityEngine.UI;
using System;
using UnityEngine;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class BoolValueNode : EventNodeBase
    {
        public bool value;
        public string value_PortName = "值";
        public override PortDefinition[] GetInputPorts() => Array.Empty<PortDefinition>();
        public override PortDefinition[] GetOutputPorts() => new[] { OutputPort(value_PortName, PortType.Bool, legacyName: "value") };
        public override T GetPortValue<T>(string portName, T fallback) =>
            portName == value_PortName ? ConvertValue(value, fallback) : fallback;
    
        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            if (ui == null || ui.togglePrefab == null || ui.valueEditContainer == null) return 0;
            var go = UnityEngine.Object.Instantiate(ui.togglePrefab, ui.valueEditContainer, false);
            var toggle = go.GetComponent<Toggle>();
            if (toggle != null)
            {
                toggle.SetIsOnWithoutNotify(value);
                toggle.onValueChanged.RemoveAllListeners();
                toggle.onValueChanged.AddListener(v => value = v);
            }
            return 1;
        }
}
}
