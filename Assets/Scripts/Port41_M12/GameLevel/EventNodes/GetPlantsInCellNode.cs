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
    public class GetPlantsInCellNode : EventNodeBase
    {
        public string row_PortName = "行";
        public string column_PortName = "列";
        public string plants_PortName = "植物列表";
        private EventNodeBase rowSourceNode;
        private string rowSourcePort;
        private EventNodeBase columnSourceNode;
        private string columnSourcePort;

        public GetPlantsInCellNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(row_PortName) ? "行" : row_PortName, PortType.Int, legacyName: "row"),
                InputPort(string.IsNullOrEmpty(column_PortName) ? "列" : column_PortName, PortType.Int, legacyName: "column")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(plants_PortName) ? "植物列表" : plants_PortName, PortType.PlantList, legacyName: "plants") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            var b = Board.Instance;
            if (b == null)
            {
                EventNodeDebug.LogWarning($"[GetPlantsInCellNode] 棋盘不存在，节点ID: {nodeId}");
                return ConvertValue(new List<Plant>(), defaultValue);
            }
            int r = rowSourceNode != null ? rowSourceNode.ReadPortValue(rowSourcePort, 0) : ReadInput(string.IsNullOrEmpty(row_PortName) ? "行" : row_PortName, 0);
            int c = columnSourceNode != null ? columnSourceNode.ReadPortValue(columnSourcePort, 0) : ReadInput(string.IsNullOrEmpty(column_PortName) ? "列" : column_PortName, 0);
            var gs = b.EnsureGridSystem();
            var grid = gs != null ? gs.GetGrid(c, r) : null;
            var list = grid != null && grid.plants != null ? grid.plants.ToList() : Lawnf.Get1x1Plants(c, r);
            return ConvertValue(list, defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
