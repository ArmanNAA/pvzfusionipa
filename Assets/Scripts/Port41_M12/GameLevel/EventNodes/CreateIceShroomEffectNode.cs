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
    public class CreateIceShroomEffectNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string duration_PortName = "冻结时间";
        private EventNodeBase durationSourceNode;
        private string durationSourcePort;

        public CreateIceShroomEffectNode()
        {
        }
        public override void Execute()
        {
            var action = Board.Instance?.boardAction;
            if (action == null) return;
            float duration = ReadInput(string.IsNullOrEmpty(duration_PortName) ? "冻结时间" : duration_PortName, 4f);
            if (duration < 0f || float.IsNaN(duration) || float.IsInfinity(duration)) return;
            action.CreateFreeze(Vector2.zero, duration);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(duration_PortName) ? "冻结时间" : duration_PortName, PortType.Float, legacyName: "duration")
            };
        }
        public override PortDefinition[] GetOutputPorts() => Array.Empty<PortDefinition>();
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
