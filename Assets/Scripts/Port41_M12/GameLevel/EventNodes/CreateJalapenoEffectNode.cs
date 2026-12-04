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
    public class CreateJalapenoEffectNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string row_PortName = "行";
        public string damage_PortName = "伤害值";
        private EventNodeBase rowSourceNode;
        private string rowSourcePort;
        private EventNodeBase damageSourceNode;
        private string damageSourcePort;

        public CreateJalapenoEffectNode()
        {
        }
        public override void Execute()
        {
            var action = Board.Instance?.boardAction;
            if (action == null) return;
            int row = ReadInput(string.IsNullOrEmpty(row_PortName) ? "行" : row_PortName, 0);
            int damage = ReadInput(string.IsNullOrEmpty(damage_PortName) ? "伤害值" : damage_PortName, 1800);
            action.CreateFireLine(row, damage);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(row_PortName) ? "行" : row_PortName, PortType.Int, legacyName: "row"),
                InputPort(string.IsNullOrEmpty(damage_PortName) ? "伤害值" : damage_PortName, PortType.Int, legacyName: "damage")
            };
        }
        public override PortDefinition[] GetOutputPorts() => Array.Empty<PortDefinition>();
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
