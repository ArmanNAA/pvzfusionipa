using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class ShowTextNode : EventNodeBase
    {
        public string displayText = "示例文本";
        public float duration = 3f;
        public string trigger_PortName = "触发";
        public string text_PortName = "文本";
        public string duration_PortName = "持续时间";
        private EventNodeBase textSourceNode;
        private string textSourcePort;
        private EventNodeBase durationSourceNode;
        private string durationSourcePort;

        private string TextPort => string.IsNullOrEmpty(text_PortName) ? "文本" : text_PortName;
        private string DurationPort => string.IsNullOrEmpty(duration_PortName) ? "持续时间" : duration_PortName;

        public ShowTextNode()
        {
        }
        public override void Execute()
        {
            string text = ReadInput(TextPort, displayText ?? string.Empty);
            float seconds = ReadInput(DurationPort, duration);
            if (!float.IsNaN(seconds) && !float.IsInfinity(seconds) && !string.IsNullOrEmpty(text))
                InGameText.Instance.ShowText(text, Mathf.Max(0f, seconds));
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(TextPort, PortType.String, legacyName: "text"),
                InputPort(DurationPort, PortType.Float, legacyName: "duration"),
            };
        }
        public override PortDefinition[] GetOutputPorts() => Array.Empty<PortDefinition>();
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
