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
    public class CreateIceBlockNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string column_PortName = "列";
        public string row_PortName = "行";
        public string plantType_PortName = "冻住的植物";
        private EventNodeBase columnSourceNode;
        private string columnSourcePort;
        private EventNodeBase rowSourceNode;
        private string rowSourcePort;
        private EventNodeBase plantTypeSourceNode;
        private string plantTypeSourcePort;

        public CreateIceBlockNode()
        {
        }
        public override void Execute()
        {
            int c = columnSourceNode != null ? columnSourceNode.ReadPortValue(columnSourcePort, 0) : ReadInput(string.IsNullOrEmpty(column_PortName) ? "列" : column_PortName, 0);
            int r = rowSourceNode != null ? rowSourceNode.ReadPortValue(rowSourcePort, 0) : ReadInput(string.IsNullOrEmpty(row_PortName) ? "行" : row_PortName, 0);
            PlantType pt = plantTypeSourceNode != null ? plantTypeSourceNode.ReadPortValue(plantTypeSourcePort, (PlantType)(-1)) : ReadInput(string.IsNullOrEmpty(plantType_PortName) ? "冻住的植物" : plantType_PortName, (PlantType)(-1));
            var gi = GridItem.SetGridItem(c, r, GridItemType.IceBlock);
            if (gi is FreezedPlant frozen && (int)pt >= 0) frozen.InitFreezedPlant(pt);
            else if (gi == null) EventNodeDebug.LogWarning($"[CreateIceBlockNode] 创建冰块失败在 ({c}, {r})，节点ID: {nodeId}");
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(column_PortName) ? "列" : column_PortName, PortType.Int, legacyName: "column"),
                InputPort(string.IsNullOrEmpty(row_PortName) ? "行" : row_PortName, PortType.Int, legacyName: "row"),
                InputPort(string.IsNullOrEmpty(plantType_PortName) ? "冻住的植物" : plantType_PortName, PortType.PlantType, legacyName: "plantType")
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
