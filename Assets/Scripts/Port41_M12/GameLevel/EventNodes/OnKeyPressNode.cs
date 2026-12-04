using System;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace GameLevel.EventNodes
{
    public class OnKeyPressNode : EventNodeBase
    {
        public OnKeyPressNode() { }

        public KeyCode targetKey;
        public string trigger_PortName = "触发";

        private string TriggerPort => string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName;

        public override PortDefinition[] GetInputPorts() => Array.Empty<PortDefinition>();

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(TriggerPort, PortType.Trigger, legacyName: "完成")
        };

        public override void Execute()
        {
            if (targetKey != KeyCode.None) TriggerConnectedNodes(TriggerPort);
        }

        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            if (ui == null) return 0;
            if (Application.isMobilePlatform || ui.buttonPrefab == null || ui.valueEditContainer == null)
            {
                string value = targetKey == KeyCode.None ? string.Empty : targetKey.ToString();
                return NodeEditorControls.Text(ui, "按键", value, text =>
                {
                    if (Enum.TryParse<KeyCode>(text, true, out var key) && Enum.IsDefined(typeof(KeyCode), key)) targetKey = key;
                });
            }

            var button = UnityEngine.Object.Instantiate(ui.buttonPrefab, ui.valueEditContainer, false);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = targetKey == KeyCode.None ? "请设置按键" : targetKey.ToString();
            button.gameObject.SetActive(true);
            button.theEvent = new UnityEvent();
            button.theEvent.AddListener(() => WaitSettingKey(button, label).Forget());
            return 1;
        }

        private async UniTask WaitSettingKey(TheButton button, TMP_Text label)
        {
            if (button == null || !button.Interactable) return;
            button.Interactable = false;
            if (label != null) label.text = "请按下按键";
            var keys = (KeyCode[])Enum.GetValues(typeof(KeyCode));
            try
            {
                do
                {
                    await UniTask.Yield(PlayerLoopTiming.Update);
                    if (button == null || !button.gameObject.activeInHierarchy) return;
                    if (!Input.anyKeyDown) continue;
                    foreach (var key in keys)
                    {
                        if (key == KeyCode.None || !Input.GetKeyDown(key)) continue;
                        targetKey = key;
                        return;
                    }
                } while (true);
            }
            finally
            {
                if (button != null) button.Interactable = true;
                if (label != null) label.text = targetKey == KeyCode.None ? "请设置按键" : targetKey.ToString();
            }
        }
    }
}
