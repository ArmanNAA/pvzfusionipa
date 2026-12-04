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
    public class ToggleCycleNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string interval_PortName = "周期间隔";
        public string cycle_PortName = "周期事件";
        public string onEnable_PortName = "切换开始时";
        public string onDisable_PortName = "切换关闭时";
        private EventNodeBase intervalSourceNode;
        private string intervalSourcePort;
        private List<EventNodeBase> cycleTargets = new List<EventNodeBase>();
        private List<EventNodeBase> onEnableTargets = new List<EventNodeBase>();
        private List<EventNodeBase> onDisableTargets = new List<EventNodeBase>();
        private bool isEnabled;
        private CancellationTokenSource cancellationTokenSource;

        private string IntervalPort => string.IsNullOrEmpty(interval_PortName) ? "周期间隔" : interval_PortName;
        private string CyclePort => string.IsNullOrEmpty(cycle_PortName) ? "周期事件" : cycle_PortName;
        private string OnEnablePort => string.IsNullOrEmpty(onEnable_PortName) ? "切换开始时" : onEnable_PortName;
        private string OnDisablePort => string.IsNullOrEmpty(onDisable_PortName) ? "切换关闭时" : onDisable_PortName;

        public ToggleCycleNode()
        {
        }
        public override void Execute()
        {
            if (isEnabled)
            {
                OnRuntimeStopped();
                TriggerConnectedNodes(OnDisablePort);
                return;
            }

            float interval = ReadInput(IntervalPort, 1f);
            if (Runtime == null || !Runtime.IsActive || float.IsNaN(interval) || float.IsInfinity(interval))
                return;
            isEnabled = true;
            cancellationTokenSource = new CancellationTokenSource();
            Runtime.StartCycle(nodeId, CyclePort, interval, cancellationTokenSource.Token, null);
            TriggerConnectedNodes(OnEnablePort);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(IntervalPort, PortType.Float, legacyName: "interval"),
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(CyclePort, legacyName: "cycle"),
                OutputPort(OnEnablePort, legacyName: "onEnable"),
                OutputPort(OnDisablePort, legacyName: "onDisable"),
            };
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
            if (graph == null) return;
            var isrc = graph.GetSourceNodes(nodeId, string.IsNullOrEmpty(interval_PortName) ? "周期间隔" : interval_PortName);
            intervalSourceNode = isrc.Count > 0 ? isrc[0].sourceNode : null; intervalSourcePort = isrc.Count > 0 ? isrc[0].sourcePortName : null;
            cycleTargets = graph.GetConnectedNodes(nodeId, string.IsNullOrEmpty(cycle_PortName) ? "周期事件" : cycle_PortName);
            onEnableTargets = graph.GetConnectedNodes(nodeId, string.IsNullOrEmpty(onEnable_PortName) ? "切换开始时" : onEnable_PortName);
            onDisableTargets = graph.GetConnectedNodes(nodeId, string.IsNullOrEmpty(onDisable_PortName) ? "切换关闭时" : onDisable_PortName);
        }
        public override void OnRuntimeStopped()
        {
            isEnabled = false;
            if (cancellationTokenSource != null)
            {
                cancellationTokenSource.Cancel();
                cancellationTokenSource.Dispose();
                cancellationTokenSource = null;
            }
        }
        public override void OnStageExited()
        {
        }
    }
}
