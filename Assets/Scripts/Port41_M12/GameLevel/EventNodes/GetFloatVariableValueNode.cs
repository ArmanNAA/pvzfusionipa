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
    public class GetFloatVariableValueNode : EventNodeBase
    {
        public string variable_PortName = "变量";
        public string value_PortName = "值";
        private EventNodeBase variableSourceNode;
        private string variableSourcePort;

        public GetFloatVariableValueNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { InputPort(string.IsNullOrEmpty(variable_PortName) ? "变量" : variable_PortName, PortType.FloatVariable, legacyName: "variable") };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(value_PortName) ? "值" : value_PortName, PortType.Float, legacyName: "value") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            string vp = string.IsNullOrEmpty(variable_PortName) ? "变量" : variable_PortName;
            var node = variableSourceNode != null ? variableSourceNode.ReadPortValue<FloatVariableNode>(variableSourcePort, null) : ReadInput<FloatVariableNode>(vp, null);
            if (node == null) return defaultValue;
            return ConvertValue(node.Value, defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
