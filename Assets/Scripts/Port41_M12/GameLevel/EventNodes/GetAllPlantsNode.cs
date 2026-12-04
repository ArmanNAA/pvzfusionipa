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
    public class GetAllPlantsNode : EventNodeBase
    {
        public string plants_PortName = "全部植物";

        public GetAllPlantsNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return Array.Empty<PortDefinition>();
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(plants_PortName) ? "全部植物" : plants_PortName, PortType.PlantList, legacyName: "plants") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            var result = new List<Plant>();
            var b = Board.Instance;
            if (b == null)
            {
                EventNodeDebug.LogWarning($"[GetAllPlantsNode] Board不存在，节点ID: {nodeId}");
                return ConvertValue(result, defaultValue);
            }
            if (b.plantArray != null)
            {
                foreach (var go in b.plantArray)
                {
                    if (go != null && go.TryGetComponent<Plant>(out var p) && p != null && p.thePlantHealth > 0)
                        result.Add(p);
                }
            }
            return ConvertValue(result, defaultValue);
        }
    }
}
