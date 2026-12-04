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
    public class UseSunNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string sunAmount_PortName = "阳光数量";
        public string onSuccess_PortName = "消耗成功";
        public string onFailed_PortName = "阳光不足";
        private EventNodeBase sunAmountSourceNode;
        private string sunAmountSourcePort;
        private List<EventNodeBase> onSuccessTargets = new List<EventNodeBase>();
        private List<EventNodeBase> onFailedTargets = new List<EventNodeBase>();

        public UseSunNode()
        {
        }
        public override void Execute()
        {
            int amt = sunAmountSourceNode != null ? sunAmountSourceNode.ReadPortValue(sunAmountSourcePort, 0) : ReadInput(string.IsNullOrEmpty(sunAmount_PortName) ? "阳光数量" : sunAmount_PortName, 0);
            var b = Board.Instance;
            float cost = Lawnf.TravelDebuff(37) ? amt * 1.5f : amt;
            if (b != null && !b.over && amt >= 0 && (double)cost <= int.MaxValue && b.theSun >= Mathf.RoundToInt(cost))
            {
                b.UseSun(amt);
                TriggerConnectedNodes(string.IsNullOrEmpty(onSuccess_PortName) ? "消耗成功" : onSuccess_PortName);
            }
            else
            {
                TriggerConnectedNodes(string.IsNullOrEmpty(onFailed_PortName) ? "阳光不足" : onFailed_PortName);
            }
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(sunAmount_PortName) ? "阳光数量" : sunAmount_PortName, PortType.Int, legacyName: "sunAmount")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(string.IsNullOrEmpty(onSuccess_PortName) ? "消耗成功" : onSuccess_PortName, legacyName: "onSuccess"),
                OutputPort(string.IsNullOrEmpty(onFailed_PortName) ? "阳光不足" : onFailed_PortName, legacyName: "onFailed")
            };
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
            if (graph == null) return;
            var s = graph.GetSourceNodes(nodeId, string.IsNullOrEmpty(sunAmount_PortName) ? "阳光数量" : sunAmount_PortName);
            sunAmountSourceNode = s.Count > 0 ? s[0].sourceNode : null; sunAmountSourcePort = s.Count > 0 ? s[0].sourcePortName : null;
            onSuccessTargets = graph.GetConnectedNodes(nodeId, string.IsNullOrEmpty(onSuccess_PortName) ? "消耗成功" : onSuccess_PortName);
            onFailedTargets = graph.GetConnectedNodes(nodeId, string.IsNullOrEmpty(onFailed_PortName) ? "阳光不足" : onFailed_PortName);
        }
    }
}
