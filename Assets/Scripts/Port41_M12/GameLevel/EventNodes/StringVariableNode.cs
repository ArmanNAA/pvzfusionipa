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
    public class StringVariableNode : VariableNode
    {
        private string fallbackValue = string.Empty;
        private static readonly PortDefinition[] ports;

        public string Value { get => asset is StringVariableAsset a ? (a.value ?? string.Empty) : fallbackValue; set { if (asset is StringVariableAsset a) a.value = value ?? string.Empty; else fallbackValue = value ?? string.Empty; } }

        public StringVariableNode()
        {
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("变量", PortType.StringVariable, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string portName, T fallback)
        {
            if (portName == "变量")
            {
                if (typeof(T) == typeof(string)) return ConvertValue(Value, fallback);
                return ConvertValue(this, fallback);
            }
            return fallback;
        }
    }
}
