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
    public class ForEachPlantTypeNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string plantTypeList_PortName = "植物类型列表";
        public string loopBody_PortName = "循环体";
        public string currentPlantType_PortName = "当前类型";
        public string currentIndex_PortName = "当前索引";
        public string onCompleted_PortName = "循环完成";
        private EventNodeBase plantTypeListSourceNode;
        private string plantTypeListSourcePort;
        private List<EventNodeBase> loopBodyTargets = new List<EventNodeBase>();
        private List<EventNodeBase> onCompletedTargets = new List<EventNodeBase>();
        private PlantType currentPlantType;
        private int currentIndex;

        public ForEachPlantTypeNode()
        {
        }
        public override void Execute()
        {
            var list = ReadInput<List<PlantType>>(string.IsNullOrEmpty(plantTypeList_PortName) ? "植物类型列表" : plantTypeList_PortName, null)?.ToArray();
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
                currentPlantType = list[index++];
                runtime.Continue(this, Advance);
                TriggerConnectedNodes(body);
            }
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(plantTypeList_PortName) ? "植物类型列表" : plantTypeList_PortName, PortType.PlantTypeList, legacyName: "plantTypeList")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(string.IsNullOrEmpty(loopBody_PortName) ? "循环体" : loopBody_PortName, legacyName: "loopBody"),
                OutputPort(string.IsNullOrEmpty(currentPlantType_PortName) ? "当前类型" : currentPlantType_PortName, PortType.PlantType, legacyName: "currentPlantType"),
                OutputPort(string.IsNullOrEmpty(currentIndex_PortName) ? "当前索引" : currentIndex_PortName, PortType.Int, legacyName: "currentIndex"),
                OutputPort(string.IsNullOrEmpty(onCompleted_PortName) ? "循环完成" : onCompleted_PortName, legacyName: "onCompleted")
            };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            string ip = string.IsNullOrEmpty(currentIndex_PortName) ? "当前索引" : currentIndex_PortName;
            if (portName == ip || portName == "索引" || typeof(T) == typeof(int))
                return ConvertValue(currentIndex, defaultValue);
            return ConvertValue(currentPlantType, defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
