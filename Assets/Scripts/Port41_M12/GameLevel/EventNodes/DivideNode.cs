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
    public class DivideNode : EventNodeBase
    {
        public string a_PortName = "被除数";
        public string b_PortName = "除数";
        public string result_PortName = "商";
        private EventNodeBase aSourceNode;
        private string aSourcePort;
        private EventNodeBase bSourceNode;
        private string bSourcePort;

        public DivideNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(a_PortName) ? "被除数" : a_PortName, PortType.Float, legacyName: "a"),
                InputPort(string.IsNullOrEmpty(b_PortName) ? "除数" : b_PortName, PortType.Float, legacyName: "b")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(result_PortName) ? "商" : result_PortName, PortType.Float, legacyName: "result") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            if (portName != (string.IsNullOrEmpty(result_PortName) ? "商" : result_PortName)) return defaultValue;
            float divisor = ReadInput(string.IsNullOrEmpty(b_PortName) ? "除数" : b_PortName, 0f);
            if (Mathf.Abs(divisor) <= 1e-6f)
            {
                EventNodeDebug.LogWarning($"[DivideNode] 除数为零！返回0，节点ID: {nodeId}");
                return ConvertValue(0f, defaultValue);
            }
            return ConvertValue(ReadInput(string.IsNullOrEmpty(a_PortName) ? "被除数" : a_PortName, 0f) / divisor, defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
