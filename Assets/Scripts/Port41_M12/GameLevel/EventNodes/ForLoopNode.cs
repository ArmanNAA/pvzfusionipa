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
    public class ForLoopNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string count_PortName = "循环次数";
        public string output_PortName = "循环体";
        public string index_PortName = "当前索引";
        private EventNodeBase countSourceNode;
        private string countSourcePort;
        private List<EventNodeBase> outputTargets = new List<EventNodeBase>();
        private int currentIndex;

        public ForLoopNode()
        {
        }
        public override void Execute()
        {
            int count = ReadInput(string.IsNullOrEmpty(count_PortName) ? "循环次数" : count_PortName, 0);
            var runtime = Runtime;
            if (runtime == null || count <= 0) return;
            string body = string.IsNullOrEmpty(output_PortName) ? "循环体" : output_PortName;
            int index = 0;
            Advance();

            void Advance()
            {
                if (index >= count) return;
                runtime.ConsumeIteration(this);
                currentIndex = index++;
                if (index < count) runtime.Continue(this, Advance);
                TriggerConnectedNodes(body);
            }
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(count_PortName) ? "循环次数" : count_PortName, PortType.Int, legacyName: "count")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(string.IsNullOrEmpty(output_PortName) ? "循环体" : output_PortName, legacyName: "output"),
                OutputPort(string.IsNullOrEmpty(index_PortName) ? "当前索引" : index_PortName, PortType.Int, legacyName: "index")
            };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            return ConvertValue(currentIndex, defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
