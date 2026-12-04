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
    public class StringConcatNode : EventNodeBase
    {
        public string a_PortName = "A";
        public string b_PortName = "B";
        public string result_PortName = "结果";
        private EventNodeBase aSourceNode;
        private string aSourcePort;
        private EventNodeBase bSourceNode;
        private string bSourcePort;

        public StringConcatNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(a_PortName) ? "A" : a_PortName, PortType.String, legacyName: "a"),
                InputPort(string.IsNullOrEmpty(b_PortName) ? "B" : b_PortName, PortType.String, legacyName: "b"),
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(string.IsNullOrEmpty(result_PortName) ? "结果" : result_PortName, PortType.String, legacyName: "result"),
            };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            string a = aSourceNode != null ? aSourceNode.ReadPortValue(aSourcePort, string.Empty) : ReadInput(string.IsNullOrEmpty(a_PortName) ? "A" : a_PortName, string.Empty);
            string b = bSourceNode != null ? bSourceNode.ReadPortValue(bSourcePort, string.Empty) : ReadInput(string.IsNullOrEmpty(b_PortName) ? "B" : b_PortName, string.Empty);
            return ConvertValue(string.Concat(a ?? string.Empty, b ?? string.Empty), defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
