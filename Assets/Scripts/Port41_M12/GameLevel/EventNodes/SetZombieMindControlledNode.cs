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
    public class SetZombieMindControlledNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string zombie_PortName = "僵尸";
        private EventNodeBase zombieSourceNode;
        private string zombieSourcePort;

        public SetZombieMindControlledNode()
        {
        }
        public override void Execute()
        {
            var zombie = ReadInput<Zombie>(string.IsNullOrEmpty(zombie_PortName) ? "僵尸" : zombie_PortName, null);
            if (zombie == null) return;
            zombie.SetMindControl();
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(zombie_PortName) ? "僵尸" : zombie_PortName, PortType.Zombie, legacyName: "zombie")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return Array.Empty<PortDefinition>();
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
