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
    public class CreateDoomShroomEffectNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string column_PortName = "列";
        public string row_PortName = "行";
        public string damage_PortName = "伤害值";
        public string setPit_PortName = "创建弹坑";
        private EventNodeBase columnSourceNode;
        private string columnSourcePort;
        private EventNodeBase rowSourceNode;
        private string rowSourcePort;
        private EventNodeBase damageSourceNode;
        private string damageSourcePort;
        private EventNodeBase setPitSourceNode;
        private string setPitSourcePort;

        public CreateDoomShroomEffectNode()
        {
        }
        public override void Execute()
        {
            var board = Board.Instance;
            if (board == null) return;
            int column = ReadInput(string.IsNullOrEmpty(column_PortName) ? "列" : column_PortName, ReadInput("列", 4));
            int row = ReadInput(string.IsNullOrEmpty(row_PortName) ? "行" : row_PortName, ReadInput("行", 2));
            int damage = ReadInput(string.IsNullOrEmpty(damage_PortName) ? "伤害值" : damage_PortName, ReadInput("伤害", 1800));
            bool setPit = ReadInput(string.IsNullOrEmpty(setPit_PortName) ? "创建弹坑" : setPit_PortName, true);
            board.boardAction?.SetDoom(column, row, setPit, damage: damage);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(column_PortName) ? "列" : column_PortName, PortType.Int, legacyName: "column"),
                InputPort(string.IsNullOrEmpty(row_PortName) ? "行" : row_PortName, PortType.Int, legacyName: "row"),
                InputPort(string.IsNullOrEmpty(damage_PortName) ? "伤害值" : damage_PortName, PortType.Int, legacyName: "damage"),
                InputPort(string.IsNullOrEmpty(setPit_PortName) ? "创建弹坑" : setPit_PortName, PortType.Bool, legacyName: "setPit")
            };
        }
        public override PortDefinition[] GetOutputPorts() => Array.Empty<PortDefinition>();
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
