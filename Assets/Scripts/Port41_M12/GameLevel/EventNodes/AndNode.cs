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
    public class AndNode : EventNodeBase
    {
        public string a_PortName = "条件A";
        public string b_PortName = "条件B";
        public string output_PortName = "结果";
        private EventNodeBase aSourceNode;
        private string aSourcePort;
        private EventNodeBase bSourceNode;
        private string bSourcePort;

        public AndNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(a_PortName) ? "条件A" : a_PortName, PortType.Bool, legacyName: "a"),
                InputPort(string.IsNullOrEmpty(b_PortName) ? "条件B" : b_PortName, PortType.Bool, legacyName: "b")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(output_PortName) ? "结果" : output_PortName, PortType.Bool, legacyName: "output") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            if (portName != (string.IsNullOrEmpty(output_PortName) ? "结果" : output_PortName)) return defaultValue;
            return ConvertValue(ReadInput(string.IsNullOrEmpty(a_PortName) ? "条件A" : a_PortName, false) && ReadInput(string.IsNullOrEmpty(b_PortName) ? "条件B" : b_PortName, false), defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
