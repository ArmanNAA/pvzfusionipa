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
    public class GameOverNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string reason_PortName = "失败原因";
        private EventNodeBase reasonSourceNode;
        private string reasonSourcePort;

        public GameOverNode()
        {
        }
        public override void Execute()
        {
            string reason = reasonSourceNode != null ? reasonSourceNode.ReadPortValue(reasonSourcePort, string.Empty) : ReadInput(string.IsNullOrEmpty(reason_PortName) ? "失败原因" : reason_PortName, string.Empty);
            if (string.IsNullOrEmpty(reason)) UIMgr.EnterLoseMenu();
            else UIMgr.EnterLoseMenu(reason);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(reason_PortName) ? "失败原因" : reason_PortName, PortType.String, legacyName: "reason")
            };
        }
        public override PortDefinition[] GetOutputPorts() => Array.Empty<PortDefinition>();
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
