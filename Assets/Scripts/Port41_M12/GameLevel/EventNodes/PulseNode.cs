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
    public class PulseNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string state_PortName = "状态";
        public string onPulse_PortName = "脉冲触发时";
        private int dispatchDepth;
        private int dispatchErrorCount;

        private string StatePort => string.IsNullOrEmpty(state_PortName) ? "状态" : state_PortName;
        private string PulsePort => string.IsNullOrEmpty(onPulse_PortName) ? "脉冲触发时" : onPulse_PortName;

        public override PortDefinition[] GetInputPorts() =>
            new[] { InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger") };

        public override PortDefinition[] GetOutputPorts() =>
            new[] { OutputPort(PulsePort, legacyName: "onPulse"), OutputPort(StatePort, PortType.Bool, legacyName: "state") };

        public override void Execute()
        {
            if (!ReadInput(StatePort, true)) return;
            var runtime = Runtime;
            if (runtime == null)
            {
                dispatchDepth++;
                try { TriggerConnectedNodes(PulsePort); }
                finally { dispatchDepth--; }
                return;
            }

            runtime.Continue(this, () =>
            {
                if (dispatchErrorCount != runtime.ErrorCount) dispatchDepth = 0;
                dispatchErrorCount = runtime.ErrorCount;
                dispatchDepth++;
                // Queue the reset before scheduling the downstream work. The runtime
                // runs that work first in the same chain.
                runtime.Continue(this, () => dispatchDepth = Math.Max(0, dispatchDepth - 1));
                TriggerConnectedNodes(PulsePort);
            });
        }

        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            if (portName != StatePort && portName != "状态") return defaultValue;
            bool active = dispatchDepth > 0 && (Runtime == null || dispatchErrorCount == Runtime.ErrorCount);
            return ConvertValue(active, defaultValue);
        }

        public override void OnStageExited() => dispatchDepth = 0;
        public override void OnRuntimeStopped() => dispatchDepth = 0;
    }
}
