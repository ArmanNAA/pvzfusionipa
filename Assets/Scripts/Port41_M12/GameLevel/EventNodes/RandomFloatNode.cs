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
    public class RandomFloatNode : EventNodeBase
    {
        public string min_PortName = "最小值";
        public string max_PortName = "最大值";
        public string result_PortName = "随机浮点数";

        public RandomFloatNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(min_PortName) ? "最小值" : min_PortName, PortType.Float, legacyName: "min"),
                InputPort(string.IsNullOrEmpty(max_PortName) ? "最大值" : max_PortName, PortType.Float, legacyName: "max")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(result_PortName) ? "随机浮点数" : result_PortName, PortType.Float, legacyName: "result") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            string resultPort = string.IsNullOrEmpty(result_PortName) ? "随机浮点数" : result_PortName;
            if (portName != resultPort && portName != "随机浮点数") return defaultValue;
            float mn = ReadInput(string.IsNullOrEmpty(min_PortName) ? "最小值" : min_PortName, 0f);
            float mx = ReadInput(string.IsNullOrEmpty(max_PortName) ? "最大值" : max_PortName, 1f);
            if (mn > mx) { float tmp = mn; mn = mx; mx = tmp; }
            return ConvertValue(UnityEngine.Random.Range(mn, mx), defaultValue);
        }
    }
}
