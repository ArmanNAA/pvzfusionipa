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
    public class CompareGameObjectNode : EventNodeBase
    {
        public string gameObjectA_PortName = "对象A";
        public string gameObjectB_PortName = "对象B";
        public string equal_PortName = "相同";
        private EventNodeBase gameObjectASourceNode;
        private string gameObjectASourcePort;
        private EventNodeBase gameObjectBSourceNode;
        private string gameObjectBSourcePort;

        public CompareGameObjectNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(gameObjectA_PortName) ? "对象A" : gameObjectA_PortName, PortType.GameObject, legacyName: "gameObjectA"),
                InputPort(string.IsNullOrEmpty(gameObjectB_PortName) ? "对象B" : gameObjectB_PortName, PortType.GameObject, legacyName: "gameObjectB")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(equal_PortName) ? "相同" : equal_PortName, PortType.Bool, legacyName: "equal") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            var a = gameObjectASourceNode != null ? gameObjectASourceNode.ReadPortValue<GameObject>(gameObjectASourcePort, null) : ReadInput<GameObject>(string.IsNullOrEmpty(gameObjectA_PortName) ? "对象A" : gameObjectA_PortName, null);
            var b = gameObjectBSourceNode != null ? gameObjectBSourceNode.ReadPortValue<GameObject>(gameObjectBSourcePort, null) : ReadInput<GameObject>(string.IsNullOrEmpty(gameObjectB_PortName) ? "对象B" : gameObjectB_PortName, null);
            bool eq = ReferenceEquals(a, b) || (a != null && b != null && string.Equals(a.name, b.name, StringComparison.Ordinal));
            return ConvertValue(eq, defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
