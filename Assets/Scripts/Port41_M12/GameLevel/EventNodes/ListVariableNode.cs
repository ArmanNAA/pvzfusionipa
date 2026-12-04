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
    public class ListVariableNode : VariableNode
    {
        private static readonly PortDefinition[] ports;

        public ListVariableAsset Value => asset as ListVariableAsset;

        public ListVariableNode()
        {
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("列表", PortType.ListVariable, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string portName, T fallback)
        {
            if (portName == "列表")
            {
                if (typeof(T) == typeof(ListVariableAsset)) return ConvertValue(Value, fallback);
                return ConvertValue(this, fallback);
            }
            return fallback;
        }
    }
}
