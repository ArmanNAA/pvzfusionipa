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
    public class DiePlantNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string plant_PortName = "植物";
        public string onCompleted_PortName = "死亡完成";
        private EventNodeBase plantSourceNode;
        private string plantSourcePort;
        private List<EventNodeBase> onCompletedTargets = new List<EventNodeBase>();
        private EventNodeGraph cachedGraph;

        public DiePlantNode()
        {
        }
        public override void Execute()
        {
            var p = plantSourceNode != null ? plantSourceNode.ReadPortValue<Plant>(plantSourcePort, null) : ReadInput<Plant>(string.IsNullOrEmpty(plant_PortName) ? "植物" : plant_PortName, null);
            if (p != null) p.Die();
            TriggerCompletedPort();
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(plant_PortName) ? "植物" : plant_PortName, PortType.Plant, legacyName: "plant")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(onCompleted_PortName) ? "死亡完成" : onCompleted_PortName, legacyName: "onCompleted") };
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
            cachedGraph = graph;
            if (graph == null) return;
            var ps = graph.GetSourceNodes(nodeId, string.IsNullOrEmpty(plant_PortName) ? "植物" : plant_PortName);
            plantSourceNode = ps.Count > 0 ? ps[0].sourceNode : null; plantSourcePort = ps.Count > 0 ? ps[0].sourcePortName : null;
            onCompletedTargets = graph.GetConnectedNodes(nodeId, string.IsNullOrEmpty(onCompleted_PortName) ? "死亡完成" : onCompleted_PortName);
        }
        private void TriggerCompletedPort()
        {
            var g = cachedGraph ?? ownerGraph;
            if (g == null) return;
            foreach (var n in g.GetConnectedNodes(nodeId, string.IsNullOrEmpty(onCompleted_PortName) ? "死亡完成" : onCompleted_PortName))
                n?.Run();
        }
    }
}
