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
    public class OnGameStartNode : EventNodeBase
    {
        public string trigger_PortName = "触发";

        public OnGameStartNode()
        {
        }
        public override void Execute()
        {
            if (Board.Instance == null)
            {
                EventNodeDebug.LogWarning($"[OnGameStartNode] Board.Instance 为 null，无法触发关卡开始事件，节点ID: {nodeId}");
                return;
            }
            TriggerConnectedNodes(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return Array.Empty<PortDefinition>();
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName,
                legacyName: "完成", alternateName: "trigger") };
        }
    }
}
