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
    public class FloatToIntNode : EventNodeBase
    {
        public string float_PortName = "浮点数";
        public string int_PortName = "整数";
        private EventNodeBase floatSourceNode;
        private string floatSourcePort;

        public FloatToIntNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { InputPort(string.IsNullOrEmpty(float_PortName) ? "浮点数" : float_PortName, PortType.Float, legacyName: "float") };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(int_PortName) ? "整数" : int_PortName, PortType.Int, legacyName: "int") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            string fp = string.IsNullOrEmpty(float_PortName) ? "浮点数" : float_PortName;
            float v = floatSourceNode != null ? floatSourceNode.ReadPortValue(floatSourcePort, 0f) : ReadInput(fp, 0f);
            return ConvertValue((int)v, defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
