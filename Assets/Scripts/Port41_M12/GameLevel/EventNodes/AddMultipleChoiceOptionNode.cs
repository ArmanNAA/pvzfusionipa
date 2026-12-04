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
    [Serializable]
    public class AddMultipleChoiceOptionNode : EventNodeBase
    {
        public string title = "选项";
        public string description = "选项描述";
        public PlantType plantType = (PlantType)254;
        public ZombieType zombieType = (ZombieType)(-1);
        public string list_PortName = "选项列表";
        public string title_PortName = "标题";
        public string description_PortName = "描述";
        public string plantType_PortName = "植物类型";
        public string zombieType_PortName = "僵尸类型";
        public string optionSelected_PortName = "选项被点击";

        public AddMultipleChoiceOptionNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(list_PortName) ? "选项列表" : list_PortName, PortType.GameObject, legacyName: "list"),
                InputPort(string.IsNullOrEmpty(title_PortName) ? "标题" : title_PortName, PortType.String, legacyName: "title"),
                InputPort(string.IsNullOrEmpty(description_PortName) ? "描述" : description_PortName, PortType.String, legacyName: "description"),
                InputPort(string.IsNullOrEmpty(plantType_PortName) ? "植物类型" : plantType_PortName, PortType.PlantType, legacyName: "plantType"),
                InputPort(string.IsNullOrEmpty(zombieType_PortName) ? "僵尸类型" : zombieType_PortName, PortType.ZombieType, legacyName: "zombieType")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(string.IsNullOrEmpty(list_PortName) ? "选项列表" : list_PortName, PortType.GameObject, legacyName: "list"),
                OutputPort(string.IsNullOrEmpty(optionSelected_PortName) ? "选项被点击" : optionSelected_PortName, legacyName: "optionSelected")
            };
        }
        public override T GetPortValue<T>(string portName, T defaultValue = default)
        {
            if (portName != (string.IsNullOrEmpty(list_PortName) ? "选项列表" : list_PortName) && portName != "完成") return defaultValue;

            var received = ReadInput<List<MultipleChoiceOptionData>>(string.IsNullOrEmpty(list_PortName) ? "选项列表" : list_PortName, null);
            var options = received == null ? new List<MultipleChoiceOptionData>() : new List<MultipleChoiceOptionData>(received);
            string optionTitle = ReadInput(string.IsNullOrEmpty(title_PortName) ? "标题" : title_PortName, title);
            string optionDescription = ReadInput(string.IsNullOrEmpty(description_PortName) ? "描述" : description_PortName, description);
            var optionPlant = ReadInput(string.IsNullOrEmpty(plantType_PortName) ? "植物类型" : plantType_PortName, plantType);
            var optionZombie = ReadInput(string.IsNullOrEmpty(zombieType_PortName) ? "僵尸类型" : zombieType_PortName, zombieType);
            var selected = BindAction(OnOptionClicked);
            UnityAction callback = selected == null ? null : () => selected();
            options.Add(new MultipleChoiceOptionData(optionTitle, optionDescription, callback, optionPlant, optionZombie));
            return ConvertValue(options, defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
        private void OnOptionClicked()
        {
            TriggerConnectedNodes(string.IsNullOrEmpty(optionSelected_PortName) ? "选项被点击" : optionSelected_PortName);
        }
    }
}
