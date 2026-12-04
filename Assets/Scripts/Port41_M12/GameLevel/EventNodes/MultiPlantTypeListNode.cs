using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine.Events;
using PlantType = MixData.PlantType;

namespace GameLevel.EventNodes
{
    public class MultiPlantTypeListNode : EventNodeBase
    {
        public MultiPlantTypeListNode() { }

        public string plantTypeList_PortName = "植物类型列表";
        public List<PlantType> plantTypes = new List<PlantType>();

        private string ListPort => string.IsNullOrEmpty(plantTypeList_PortName) ? "植物类型列表" : plantTypeList_PortName;

        public override PortDefinition[] GetInputPorts() => Array.Empty<PortDefinition>();

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(ListPort, PortType.PlantTypeList, legacyName: "plantTypeList")
        };

        public override T GetPortValue<T>(string portName, T defaultValue) =>
            portName == ListPort || portName == "完成" ? ConvertValue(plantTypes, defaultValue) : defaultValue;

        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            if (ui == null || ui.buttonPrefab == null || ui.valueEditContainer == null) return 0;
            var button = UnityEngine.Object.Instantiate(ui.buttonPrefab, ui.valueEditContainer, false);
            button.gameObject.SetActive(true);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            UpdateLabel();
            button.theEvent = new UnityEvent();
            button.theEvent.AddListener(() =>
            {
                if (UIResourcesLoader.Push<AlmanacPlantMenu>(UIType.AlmanacPlantMenu, out var menu) == null) return;
                menu.SetEventSelection(type =>
                {
                    if (ui == null) return true;
                    plantTypes ??= new List<PlantType>();
                    if (!plantTypes.Remove(type)) plantTypes.Add(type);
                    UpdateLabel();
                    return true;
                });
            });
            return 1;

            void UpdateLabel()
            {
                if (label != null) label.text = $"{plantTypes?.Count ?? 0}种类型";
            }
        }
    }
}
