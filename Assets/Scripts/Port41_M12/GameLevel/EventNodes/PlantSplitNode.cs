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
    public class PlantSplitNode : EventNodeBase
    {
        public string plant_PortName = "植物";
        public string column_PortName = "列";
        public string row_PortName = "行";
        public string plantType_PortName = "植物类型";
        public string health_PortName = "植物血量";
        public string attributeCountdown_PortName = "属性倒计时";

        public override PortDefinition[] GetInputPorts() =>
            new[] { InputPort(Name(plant_PortName, "植物"), PortType.Plant, legacyName: "plant") };

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(Name(column_PortName, "列"), PortType.Int, legacyName: "column"),
            OutputPort(Name(row_PortName, "行"), PortType.Int, legacyName: "row"),
            OutputPort(Name(plantType_PortName, "植物类型"), PortType.PlantType, legacyName: "plantType"),
            OutputPort(Name(health_PortName, "植物血量"), PortType.Int, legacyName: "health"),
            OutputPort(Name(attributeCountdown_PortName, "属性倒计时"), PortType.Float, legacyName: "attributeCountdown")
        };

        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            var plant = ReadInput<Plant>(Name(plant_PortName, "植物"), null);
            if (plant == null)
            {
                EventNodeDebug.LogWarning($"[PlantSplitNode] 植物对象为空，返回默认值，节点ID: {nodeId}");
                return defaultValue;
            }

            if (portName == Name(column_PortName, "列") || portName == "列")
                return ConvertValue(plant.thePlantColumn, defaultValue);
            if (portName == Name(row_PortName, "行") || portName == "行")
                return ConvertValue(plant.thePlantRow, defaultValue);
            if (portName == Name(plantType_PortName, "植物类型") || portName == "植物类型")
                return ConvertValue((PlantType)plant.thePlantType, defaultValue);
            if (portName == Name(health_PortName, "植物血量") || portName == "血量" || portName == "植物血量")
                return ConvertValue(plant.thePlantHealth, defaultValue);
            if (portName == Name(attributeCountdown_PortName, "属性倒计时") || portName == "属性倒计时")
                return ConvertValue(plant.attributeCountdown, defaultValue);
            return defaultValue;
        }

        private static string Name(string configured, string fallback) =>
            string.IsNullOrEmpty(configured) ? fallback : configured;
    }
}
