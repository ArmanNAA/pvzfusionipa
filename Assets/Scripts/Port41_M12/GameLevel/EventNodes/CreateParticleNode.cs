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
    public class CreateParticleNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string row_PortName = "行";
        public string column_PortName = "列";
        private EventNodeBase rowSourceNode;
        private string rowSourcePort;
        private EventNodeBase columnSourceNode;
        private string columnSourcePort;

        public CreateParticleNode()
        {
        }
        public override void Execute()
        {
            int r = rowSourceNode != null ? rowSourceNode.ReadPortValue(rowSourcePort, 0) : ReadInput(string.IsNullOrEmpty(row_PortName) ? "行" : row_PortName, 0);
            int c = columnSourceNode != null ? columnSourceNode.ReadPortValue(columnSourcePort, 0) : ReadInput(string.IsNullOrEmpty(column_PortName) ? "列" : column_PortName, 0);
            var board = Board.Instance;
            if (board?.gridSystem?.GetGrid(c, r) != null)
            {
                var manager = ParticleManager.Instance;
                if (manager == null)
                {
                    EventNodeDebug.LogWarning($"[CreateParticleNode] ParticleManager实例不存在，节点ID: {nodeId}");
                }
                else
                {
                    Vector2 position = board.SceneLayout?.CellToWorld(c, r)
                        ?? new Vector2(Lawnf.GetBoxXFromColumn(c), Lawnf.GetBoxYFromRow(r));
                    manager.SetParticle(ParticleType.RandomCloud, position, r);
                }
            }
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(row_PortName) ? "行" : row_PortName, PortType.Int, legacyName: "row"),
                InputPort(string.IsNullOrEmpty(column_PortName) ? "列" : column_PortName, PortType.Int, legacyName: "column")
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
