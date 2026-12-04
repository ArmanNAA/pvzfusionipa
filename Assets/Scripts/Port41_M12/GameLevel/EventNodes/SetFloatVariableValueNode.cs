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
    public class SetFloatVariableValueNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string variable_PortName = "变量";
        public string value_PortName = "新值";
        public string variableOut_PortName = "变量";
        public string onComplete_PortName = "完成";
        private FloatVariableNode variableNode;
        private EventNodeBase variableSourceNode;
        private string variableSourcePort;
        private EventNodeBase valueSourceNode;
        private string valueSourcePort;
        private List<EventNodeBase> onCompleteTargets = new List<EventNodeBase>();

        public SetFloatVariableValueNode()
        {
        }
        public override void Execute()
        {
            string vp = string.IsNullOrEmpty(variable_PortName) ? "变量" : variable_PortName;
            string valP = string.IsNullOrEmpty(value_PortName) ? "新值" : value_PortName;
            string outDone = string.IsNullOrEmpty(onComplete_PortName) ? "完成" : onComplete_PortName;
            variableNode = variableSourceNode != null ? variableSourceNode.ReadPortValue<FloatVariableNode>(variableSourcePort, null) : ReadInput<FloatVariableNode>(vp, null);
            if (variableNode == null)
            {
                EventNodeDebug.LogWarning($"[SetFloatVariableValueNode] 变量节点未连接，节点ID: {nodeId}");
                return;
            }
            float newVal = ReadInput(valP, 0f);
            variableNode.Value = newVal;
            TriggerConnectedNodes(outDone);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(variable_PortName) ? "变量" : variable_PortName, PortType.FloatVariable, legacyName: "variable"),
                InputPort(string.IsNullOrEmpty(value_PortName) ? "新值" : value_PortName, PortType.Float, legacyName: "value")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(string.IsNullOrEmpty(onComplete_PortName) ? "完成" : onComplete_PortName, legacyName: "onComplete"),
                OutputPort(string.IsNullOrEmpty(variableOut_PortName) ? "变量" : variableOut_PortName, PortType.FloatVariable, legacyName: "variableOut")
            };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            string vo = string.IsNullOrEmpty(variableOut_PortName) ? "变量" : variableOut_PortName;
            string vp = string.IsNullOrEmpty(variable_PortName) ? "变量" : variable_PortName;
            if (portName == vo || portName == vp || typeof(T) == typeof(FloatVariableNode))
            {
                var n = variableNode ?? (variableSourceNode != null ? variableSourceNode.ReadPortValue<FloatVariableNode>(variableSourcePort, null) : ReadInput<FloatVariableNode>(vp, null));
                return ConvertValue(n, defaultValue);
            }
            return defaultValue;
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
