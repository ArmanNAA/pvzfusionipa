using TMPro;
using System.Globalization;
using System;
using UnityEngine;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class FloatValueNode : EventNodeBase
    {
        public float value = 3f;
        public string value_PortName = "值";
        public override PortDefinition[] GetInputPorts() => Array.Empty<PortDefinition>();
        public override PortDefinition[] GetOutputPorts() => new[] { OutputPort(value_PortName, PortType.Float, legacyName: "value") };
        public override T GetPortValue<T>(string portName, T fallback) =>
            portName == value_PortName ? ConvertValue(value, fallback) : fallback;
    
        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            if (ui == null || ui.inputFieldPrefab == null || ui.valueEditContainer == null) return 0;
            var go = UnityEngine.Object.Instantiate(ui.inputFieldPrefab, ui.valueEditContainer, false);
            var input = go.GetComponent<TMP_InputField>();
            if (input != null)
            {
                input.contentType = TMP_InputField.ContentType.DecimalNumber;
                input.SetTextWithoutNotify(value.ToString(CultureInfo.InvariantCulture));
                input.onValueChanged.AddListener(s => { if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var f)) value = f; });
            }
            return 1;
        }
}
}
