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
    public class GetRandomPlantTypeNode : EventNodeBase
    {
        public string list_PortName = "植物类型列表";
        public string result_PortName = "随机植物类型";
        private EventNodeBase listSourceNode;
        private string listSourcePort;

        public GetRandomPlantTypeNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { InputPort(string.IsNullOrEmpty(list_PortName) ? "植物类型列表" : list_PortName, PortType.PlantTypeList, legacyName: "list") };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(result_PortName) ? "随机植物类型" : result_PortName, PortType.PlantType, legacyName: "result") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            var list = listSourceNode != null ? listSourceNode.ReadPortValue<List<PlantType>>(listSourcePort, null) : ReadInput<List<PlantType>>(string.IsNullOrEmpty(list_PortName) ? "植物类型列表" : list_PortName, null);
            if (list == null || list.Count == 0)
            {
                EventNodeDebug.LogWarning($"[GetRandomPlantTypeNode] 列表为空，返回默认值 Nothing，节点ID: {nodeId}");
                return ConvertValue((PlantType)(-1), defaultValue);
            }
            return ConvertValue(list[UnityEngine.Random.Range(0, list.Count)], defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
