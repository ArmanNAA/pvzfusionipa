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
    public class CreatePlantCardNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string column_PortName = "列";
        public string row_PortName = "行";
        public string plantType_PortName = "植物类型";
        public string onCreated_PortName = "创建成功";
        public string outPlantType_PortName = "植物类型";
        private PlantType createdPlantType;

        public CreatePlantCardNode()
        {
        }
        public override void Execute()
        {
            int col = ReadInput(string.IsNullOrEmpty(column_PortName) ? "列" : column_PortName, 0);
            int row = ReadInput(string.IsNullOrEmpty(row_PortName) ? "行" : row_PortName, 0);
            var plantType = ReadInput(string.IsNullOrEmpty(plantType_PortName) ? "植物类型" : plantType_PortName, (PlantType)0);
            var board = Board.Instance;
            if (board == null || col < 0 || col >= board.columnNum || row < 0 || row >= board.roadNum) return;

            float x = Lawnf.GetBoxXFromColumn(col);
            float y = Mouse.Instance != null ? Mouse.Instance.GetLandY(x, row) : Lawnf.GetBoxYFromRow(row);
            if (Lawnf.SetDroppedCard(new Vector2(x, y), plantType, 0) == null) return;

            createdPlantType = plantType;
            TriggerConnectedNodes(string.IsNullOrEmpty(onCreated_PortName) ? "创建成功" : onCreated_PortName);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(column_PortName) ? "列" : column_PortName, PortType.Int, legacyName: "column"),
                InputPort(string.IsNullOrEmpty(row_PortName) ? "行" : row_PortName, PortType.Int, legacyName: "row"),
                InputPort(string.IsNullOrEmpty(plantType_PortName) ? "植物类型" : plantType_PortName, PortType.PlantType, legacyName: "plantType")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(string.IsNullOrEmpty(onCreated_PortName) ? "创建成功" : onCreated_PortName, legacyName: "onCreated"),
                OutputPort(string.IsNullOrEmpty(outPlantType_PortName) ? "植物类型" : outPlantType_PortName, PortType.PlantType, legacyName: "outPlantType")
            };
        }
        public override T GetPortValue<T>(string portName, T defaultValue) =>
            portName == (string.IsNullOrEmpty(outPlantType_PortName) ? "植物类型" : outPlantType_PortName)
                ? ConvertValue(createdPlantType, defaultValue) : defaultValue;
    }
}
