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
    public class ForEachPlantNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string plantList_PortName = "植物列表";
        public string loopBody_PortName = "循环体";
        public string currentPlant_PortName = "当前植物";
        public string currentIndex_PortName = "当前索引";
        public string onCompleted_PortName = "循环完成";
        private EventNodeBase plantListSourceNode;
        private string plantListSourcePort;
        private List<EventNodeBase> loopBodyTargets = new List<EventNodeBase>();
        private List<EventNodeBase> onCompletedTargets = new List<EventNodeBase>();
        private Plant currentPlant;
        private int currentIndex;

        public ForEachPlantNode()
        {
        }
        public override void Execute()
        {
            var list = ReadInput<List<Plant>>(string.IsNullOrEmpty(plantList_PortName) ? "植物列表" : plantList_PortName, null)?.ToArray();
            var runtime = Runtime;
            if (runtime == null) return;
            string body = string.IsNullOrEmpty(loopBody_PortName) ? "循环体" : loopBody_PortName;
            string completed = string.IsNullOrEmpty(onCompleted_PortName) ? "循环完成" : onCompleted_PortName;
            int index = 0;
            Advance();

            void Advance()
            {
                if (list == null || index >= list.Length)
                {
                    TriggerConnectedNodes(completed);
                    return;
                }
                runtime.ConsumeIteration(this);
                currentIndex = index;
                currentPlant = list[index++];
                runtime.Continue(this, Advance);
                TriggerConnectedNodes(body);
            }
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(plantList_PortName) ? "植物列表" : plantList_PortName, PortType.PlantList, legacyName: "plantList")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(string.IsNullOrEmpty(loopBody_PortName) ? "循环体" : loopBody_PortName, legacyName: "loopBody"),
                OutputPort(string.IsNullOrEmpty(currentPlant_PortName) ? "当前植物" : currentPlant_PortName, PortType.Plant, legacyName: "currentPlant"),
                OutputPort(string.IsNullOrEmpty(currentIndex_PortName) ? "当前索引" : currentIndex_PortName, PortType.Int, legacyName: "currentIndex"),
                OutputPort(string.IsNullOrEmpty(onCompleted_PortName) ? "循环完成" : onCompleted_PortName, legacyName: "onCompleted")
            };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            string ip = string.IsNullOrEmpty(currentIndex_PortName) ? "当前索引" : currentIndex_PortName;
            if (portName == ip || portName == "索引" || typeof(T) == typeof(int))
                return ConvertValue(currentIndex, defaultValue);
            return ConvertValue(currentPlant, defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
