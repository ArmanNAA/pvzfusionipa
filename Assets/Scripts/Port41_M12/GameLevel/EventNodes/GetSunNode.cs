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
    [Serializable]
    public class GetSunNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string sunAmount_PortName = "阳光数量";
        private EventNodeBase sunAmountSourceNode;
        private string sunAmountSourcePort;

        public GetSunNode()
        {
        }
        public override void Execute()
        {
            int amount = ReadInput(string.IsNullOrEmpty(sunAmount_PortName) ? "阳光数量" : sunAmount_PortName, ReadInput("阳光", 50));
            Board.Instance?.GetSun(amount, true);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(sunAmount_PortName) ? "阳光数量" : sunAmount_PortName, PortType.Int, legacyName: "sunAmount")
            };
        }
        public override PortDefinition[] GetOutputPorts() => Array.Empty<PortDefinition>();
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
