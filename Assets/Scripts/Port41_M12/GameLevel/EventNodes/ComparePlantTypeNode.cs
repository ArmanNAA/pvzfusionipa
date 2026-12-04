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
    public class ComparePlantTypeNode : EventNodeBase
    {
        public string plantTypeA_PortName = "植物类型A";
        public string plantTypeB_PortName = "植物类型B";
        public string equal_PortName = "相同";
        private EventNodeBase plantTypeASourceNode;
        private string plantTypeASourcePort;
        private EventNodeBase plantTypeBSourceNode;
        private string plantTypeBSourcePort;

        public ComparePlantTypeNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(plantTypeA_PortName) ? "植物类型A" : plantTypeA_PortName, PortType.PlantType, legacyName: "plantTypeA"),
                InputPort(string.IsNullOrEmpty(plantTypeB_PortName) ? "植物类型B" : plantTypeB_PortName, PortType.PlantType, legacyName: "plantTypeB")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(equal_PortName) ? "相同" : equal_PortName, PortType.Bool, legacyName: "equal") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            var a = plantTypeASourceNode != null ? plantTypeASourceNode.ReadPortValue(plantTypeASourcePort, (PlantType)0) : ReadInput(string.IsNullOrEmpty(plantTypeA_PortName) ? "植物类型A" : plantTypeA_PortName, (PlantType)0);
            var b = plantTypeBSourceNode != null ? plantTypeBSourceNode.ReadPortValue(plantTypeBSourcePort, (PlantType)0) : ReadInput(string.IsNullOrEmpty(plantTypeB_PortName) ? "植物类型B" : plantTypeB_PortName, (PlantType)0);
            return ConvertValue(a == b, defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
