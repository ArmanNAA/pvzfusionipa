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
    public class IntVariableNode : VariableNode
    {
        private int fallbackValue;
        public string variable_PortName = "变量";

        public int Value { get => asset is IntVariableAsset a ? a.value : fallbackValue; set { if (asset is IntVariableAsset a) a.value = value; else fallbackValue = value; } }

        public IntVariableNode()
        {
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(variable_PortName) ? "变量" : variable_PortName, PortType.IntVariable, legacyName: "variable") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            string p = string.IsNullOrEmpty(variable_PortName) ? "变量" : variable_PortName;
            if (portName == p || portName == "变量" || portName == "variable")
            {
                if (typeof(T) == typeof(IntVariableNode)) return ConvertValue(this, defaultValue);
                return ConvertValue(Value, defaultValue);
            }
            return defaultValue;
        }
    }
}
