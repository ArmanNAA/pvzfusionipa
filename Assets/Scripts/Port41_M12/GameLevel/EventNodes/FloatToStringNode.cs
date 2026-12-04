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
    public class FloatToStringNode : EventNodeBase
    {
        public string value_PortName = "数值";
        public string decimals_PortName = "小数位数";
        public string result_PortName = "字符串";
        private EventNodeBase valueSourceNode;
        private string valueSourcePort;
        private EventNodeBase decimalsSourceNode;
        private string decimalsSourcePort;

        public FloatToStringNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(value_PortName) ? "数值" : value_PortName, PortType.Float, legacyName: "value"),
                InputPort(string.IsNullOrEmpty(decimals_PortName) ? "小数位数" : decimals_PortName, PortType.Int, legacyName: "decimals")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(result_PortName) ? "字符串" : result_PortName, PortType.String, legacyName: "result") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            if (portName != (string.IsNullOrEmpty(result_PortName) ? "字符串" : result_PortName)) return defaultValue;
            float value = ReadInput(string.IsNullOrEmpty(value_PortName) ? "数值" : value_PortName, 0f);
            int decimals = Mathf.Clamp(ReadInput(string.IsNullOrEmpty(decimals_PortName) ? "小数位数" : decimals_PortName, 0), 0, 6);
            return ConvertValue(value.ToString("F" + decimals), defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
