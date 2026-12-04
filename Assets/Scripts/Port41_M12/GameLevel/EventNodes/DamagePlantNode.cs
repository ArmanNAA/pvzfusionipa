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
    public class DamagePlantNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string plant_PortName = "植物";
        public string damage_PortName = "伤害值";
        public string onCompleted_PortName = "伤害完成";
        private EventNodeBase plantSourceNode;
        private string plantSourcePort;
        private EventNodeBase damageSourceNode;
        private string damageSourcePort;

        public DamagePlantNode()
        {
        }
        public override void Execute()
        {
            var runtime = Runtime;
            var plant = runtime != null
                ? ReadInput<Plant>(string.IsNullOrEmpty(plant_PortName) ? "植物" : plant_PortName, null)
                : plantSourceNode?.ReadPortValue<Plant>(plantSourcePort, null);
            int damage = runtime != null
                ? ReadInput(string.IsNullOrEmpty(damage_PortName) ? "伤害值" : damage_PortName, 0)
                : damageSourceNode?.ReadPortValue(damageSourcePort, 0) ?? 0;
            if (plant == null)
            {
                EventNodeDebug.LogWarning($"[DamagePlantNode] 植物对象为空，节点ID: {nodeId}");
                return;
            }
            plant.TakeDamage(damage);
            plant.FlashOnce();
            TriggerConnectedNodes(string.IsNullOrEmpty(onCompleted_PortName) ? "伤害完成" : onCompleted_PortName);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(plant_PortName) ? "植物" : plant_PortName, PortType.Plant, legacyName: "plant"),
                InputPort(string.IsNullOrEmpty(damage_PortName) ? "伤害值" : damage_PortName, PortType.Int, legacyName: "damage")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(onCompleted_PortName) ? "伤害完成" : onCompleted_PortName, legacyName: "onCompleted") };
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
            var plants = graph?.GetSourceNodes(nodeId, string.IsNullOrEmpty(plant_PortName) ? "植物" : plant_PortName);
            plantSourceNode = plants?.Count > 0 ? plants[0].sourceNode : null;
            plantSourcePort = plants?.Count > 0 ? plants[0].sourcePortName : null;
            var damages = graph?.GetSourceNodes(nodeId, string.IsNullOrEmpty(damage_PortName) ? "伤害值" : damage_PortName);
            damageSourceNode = damages?.Count > 0 ? damages[0].sourceNode : null;
            damageSourcePort = damages?.Count > 0 ? damages[0].sourcePortName : null;
        }
    }
}
