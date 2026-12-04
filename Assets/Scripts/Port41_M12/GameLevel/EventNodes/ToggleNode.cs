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
    public class ToggleNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string state_PortName = "状态";
        public string onChanged_PortName = "状态改变时";
        private bool currentState;
        private List<EventNodeBase> onChangedTargets = new List<EventNodeBase>();

        public ToggleNode()
        {
        }
        public override void Execute()
        {
            currentState = !currentState;
            TriggerConnectedNodes(string.IsNullOrEmpty(onChanged_PortName) ? "状态改变时" : onChanged_PortName);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(string.IsNullOrEmpty(state_PortName) ? "状态" : state_PortName, PortType.Bool, legacyName: "state"),
                OutputPort(string.IsNullOrEmpty(onChanged_PortName) ? "状态改变时" : onChanged_PortName, legacyName: "onChanged"),
            };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            return portName == (string.IsNullOrEmpty(state_PortName) ? "状态" : state_PortName) || portName == "state"
                ? ConvertValue(currentState, defaultValue) : defaultValue;
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
