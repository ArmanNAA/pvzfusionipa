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
    public class UseMoneyNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string moneyAmount_PortName = "金币数量";
        public string onSuccess_PortName = "消耗成功";
        public string onFailed_PortName = "金币不足";
        private EventNodeBase moneyAmountSourceNode;
        private string moneyAmountSourcePort;
        private List<EventNodeBase> onSuccessTargets = new List<EventNodeBase>();
        private List<EventNodeBase> onFailedTargets = new List<EventNodeBase>();

        public UseMoneyNode()
        {
        }
        public override void Execute()
        {
            int amt = moneyAmountSourceNode != null ? moneyAmountSourceNode.ReadPortValue(moneyAmountSourcePort, 0) : ReadInput(string.IsNullOrEmpty(moneyAmount_PortName) ? "金币数量" : moneyAmount_PortName, 0);
            var b = Board.Instance;
            if (b != null && !b.over && amt >= 0 && b.theMoney >= amt)
            {
                b.theMoney -= amt;
                TriggerConnectedNodes(string.IsNullOrEmpty(onSuccess_PortName) ? "消耗成功" : onSuccess_PortName);
            }
            else
            {
                TriggerConnectedNodes(string.IsNullOrEmpty(onFailed_PortName) ? "金币不足" : onFailed_PortName);
            }
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(moneyAmount_PortName) ? "金币数量" : moneyAmount_PortName, PortType.Int, legacyName: "moneyAmount")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(string.IsNullOrEmpty(onSuccess_PortName) ? "消耗成功" : onSuccess_PortName, legacyName: "onSuccess"),
                OutputPort(string.IsNullOrEmpty(onFailed_PortName) ? "金币不足" : onFailed_PortName, legacyName: "onFailed")
            };
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
            if (graph == null) return;
            var s = graph.GetSourceNodes(nodeId, string.IsNullOrEmpty(moneyAmount_PortName) ? "金币数量" : moneyAmount_PortName);
            moneyAmountSourceNode = s.Count > 0 ? s[0].sourceNode : null; moneyAmountSourcePort = s.Count > 0 ? s[0].sourcePortName : null;
            onSuccessTargets = graph.GetConnectedNodes(nodeId, string.IsNullOrEmpty(onSuccess_PortName) ? "消耗成功" : onSuccess_PortName);
            onFailedTargets = graph.GetConnectedNodes(nodeId, string.IsNullOrEmpty(onFailed_PortName) ? "金币不足" : onFailed_PortName);
        }
    }
}
