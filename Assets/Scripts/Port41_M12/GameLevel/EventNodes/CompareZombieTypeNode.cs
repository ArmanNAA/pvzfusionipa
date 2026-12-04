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
    public class CompareZombieTypeNode : EventNodeBase
    {
        public string zombieTypeA_PortName = "僵尸类型A";
        public string zombieTypeB_PortName = "僵尸类型B";
        public string equal_PortName = "相同";
        private EventNodeBase zombieTypeASourceNode;
        private string zombieTypeASourcePort;
        private EventNodeBase zombieTypeBSourceNode;
        private string zombieTypeBSourcePort;

        public CompareZombieTypeNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(zombieTypeA_PortName) ? "僵尸类型A" : zombieTypeA_PortName, PortType.ZombieType, legacyName: "zombieTypeA"),
                InputPort(string.IsNullOrEmpty(zombieTypeB_PortName) ? "僵尸类型B" : zombieTypeB_PortName, PortType.ZombieType, legacyName: "zombieTypeB")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(equal_PortName) ? "相同" : equal_PortName, PortType.Bool, legacyName: "equal") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            var a = zombieTypeASourceNode != null ? zombieTypeASourceNode.ReadPortValue(zombieTypeASourcePort, (ZombieType)0) : ReadInput(string.IsNullOrEmpty(zombieTypeA_PortName) ? "僵尸类型A" : zombieTypeA_PortName, (ZombieType)0);
            var b = zombieTypeBSourceNode != null ? zombieTypeBSourceNode.ReadPortValue(zombieTypeBSourcePort, (ZombieType)0) : ReadInput(string.IsNullOrEmpty(zombieTypeB_PortName) ? "僵尸类型B" : zombieTypeB_PortName, (ZombieType)0);
            return ConvertValue(a == b, defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
