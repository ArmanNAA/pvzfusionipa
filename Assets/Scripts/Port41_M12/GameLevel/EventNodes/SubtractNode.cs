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
    public class SubtractNode : EventNodeBase
    {
        public string a_PortName = "被减数";
        public string b_PortName = "减数";
        public string result_PortName = "差";
        private EventNodeBase aSourceNode;
        private string aSourcePort;
        private EventNodeBase bSourceNode;
        private string bSourcePort;

        public SubtractNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(a_PortName) ? "被减数" : a_PortName, PortType.Float, legacyName: "a"),
                InputPort(string.IsNullOrEmpty(b_PortName) ? "减数" : b_PortName, PortType.Float, legacyName: "b"),
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(string.IsNullOrEmpty(result_PortName) ? "差" : result_PortName, PortType.Float, legacyName: "result"),
            };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            return ConvertValue(ReadInput(string.IsNullOrEmpty(a_PortName) ? "被减数" : a_PortName, 0f) - ReadInput(string.IsNullOrEmpty(b_PortName) ? "减数" : b_PortName, 0f), defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
