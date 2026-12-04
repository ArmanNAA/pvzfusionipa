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
    public class CompareFloatNode : EventNodeBase
    {
        public string valueA_PortName = "值A";
        public string valueB_PortName = "值B";
        public string greater_PortName = "大于";
        public string less_PortName = "小于";
        public string equal_PortName = "等于";
        private EventNodeBase valueASourceNode;
        private string valueASourcePort;
        private EventNodeBase valueBSourceNode;
        private string valueBSourcePort;

        public CompareFloatNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(valueA_PortName) ? "值A" : valueA_PortName, PortType.Float, legacyName: "valueA"),
                InputPort(string.IsNullOrEmpty(valueB_PortName) ? "值B" : valueB_PortName, PortType.Float, legacyName: "valueB")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(string.IsNullOrEmpty(greater_PortName) ? "大于" : greater_PortName, PortType.Bool, legacyName: "greater"),
                OutputPort(string.IsNullOrEmpty(less_PortName) ? "小于" : less_PortName, PortType.Bool, legacyName: "less"),
                OutputPort(string.IsNullOrEmpty(equal_PortName) ? "等于" : equal_PortName, PortType.Bool, legacyName: "equal")
            };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            float a = valueASourceNode != null ? valueASourceNode.ReadPortValue(valueASourcePort, 0f) : ReadInput(string.IsNullOrEmpty(valueA_PortName) ? "值A" : valueA_PortName, 0f);
            float b = valueBSourceNode != null ? valueBSourceNode.ReadPortValue(valueBSourcePort, 0f) : ReadInput(string.IsNullOrEmpty(valueB_PortName) ? "值B" : valueB_PortName, 0f);
            string gp = string.IsNullOrEmpty(greater_PortName) ? "大于" : greater_PortName;
            string lp = string.IsNullOrEmpty(less_PortName) ? "小于" : less_PortName;
            string ep = string.IsNullOrEmpty(equal_PortName) ? "等于" : equal_PortName;
            if (portName == gp || portName == "大于") return ConvertValue(a > b, defaultValue);
            if (portName == lp || portName == "小于") return ConvertValue(a < b, defaultValue);
            if (portName == ep || portName == "等于") return ConvertValue(Mathf.Approximately(a, b), defaultValue);
            return defaultValue;
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
