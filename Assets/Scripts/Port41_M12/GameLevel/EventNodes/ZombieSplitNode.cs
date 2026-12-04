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
    public class ZombieSplitNode : EventNodeBase
    {
        public string zombie_PortName = "僵尸";
        public string column_PortName = "列";
        public string row_PortName = "行";
        public string zombieType_PortName = "僵尸类型";
        public string isHypnotized_PortName = "是否被魅惑";
        private EventNodeBase zombieSourceNode;
        private string zombieSourcePort;

        public ZombieSplitNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(zombie_PortName) ? "僵尸" : zombie_PortName, PortType.Zombie, legacyName: "zombie"),
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(string.IsNullOrEmpty(column_PortName) ? "列" : column_PortName, PortType.Int, legacyName: "column"),
                OutputPort(string.IsNullOrEmpty(row_PortName) ? "行" : row_PortName, PortType.Int, legacyName: "row"),
                OutputPort(string.IsNullOrEmpty(zombieType_PortName) ? "僵尸类型" : zombieType_PortName, PortType.ZombieType, legacyName: "zombieType"),
                OutputPort(string.IsNullOrEmpty(isHypnotized_PortName) ? "是否被魅惑" : isHypnotized_PortName, PortType.Bool, legacyName: "isHypnotized"),
                OutputPort("列（小数）", PortType.Float),
            };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            var z = zombieSourceNode != null ? zombieSourceNode.ReadPortValue<Zombie>(zombieSourcePort, null) : ReadInput<Zombie>(string.IsNullOrEmpty(zombie_PortName) ? "僵尸" : zombie_PortName, null);
            if (z == null)
            {
                EventNodeDebug.LogWarning($"[ZombieSplitNode] 僵尸对象为空，返回默认值，节点ID: {nodeId}");
                return defaultValue;
            }
            if (portName == "列（小数）") return ConvertValue(EventCombatOperations.FractionalColumn(z.transform.position.x), defaultValue);
            if (portName == (string.IsNullOrEmpty(column_PortName) ? "列" : column_PortName) || portName == "列") return ConvertValue(z.Column, defaultValue);
            if (portName == (string.IsNullOrEmpty(row_PortName) ? "行" : row_PortName) || portName == "行") return ConvertValue(z.theZombieRow, defaultValue);
            if (portName == (string.IsNullOrEmpty(zombieType_PortName) ? "僵尸类型" : zombieType_PortName) || portName == "僵尸类型") return ConvertValue((ZombieType)z.theZombieType, defaultValue);
            if (portName == (string.IsNullOrEmpty(isHypnotized_PortName) ? "是否被魅惑" : isHypnotized_PortName) || portName == "是否魅惑") return ConvertValue(z.isMindControlled, defaultValue);
            return defaultValue;
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
