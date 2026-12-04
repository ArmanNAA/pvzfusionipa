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
    public class PlantTypeListStorageNode : EventNodeBase
    {
        public string trigger_PortName = "触发";
        public string list_PortName = "列表";
        public string plantType_PortName = "植物类型";
        public string currentList_PortName = "当前列表";
        public string count_PortName = "列表长度";
        public string onComplete_PortName = "完成";
        public ListStorageOperation operation;
        public bool initializeEmpty = true;
        private List<PlantType> storedList = new List<PlantType>();

        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort(Name(trigger_PortName, "触发"), legacyName: "trigger"),
            InputPort(Name(plantType_PortName, "植物类型"), PortType.PlantType, legacyName: "plantType"),
            InputPort(Name(list_PortName, "列表"), PortType.PlantTypeList, legacyName: "list")
        };

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(Name(currentList_PortName, "当前列表"), PortType.PlantTypeList, legacyName: "currentList"),
            OutputPort(Name(count_PortName, "列表长度"), PortType.Int, legacyName: "count"),
            OutputPort(Name(onComplete_PortName, "完成"), legacyName: "onComplete")
        };

        public override void Execute()
        {
            var source = ReadInput<List<PlantType>>(Name(list_PortName, "列表"), null);
            if (source != null)
            {
                if (operation == ListStorageOperation.Set)
                    storedList = new List<PlantType>(source);
                else
                    EditList(source);
            }
            TriggerConnectedNodes(Name(onComplete_PortName, "完成"));
        }

        private void EditList(List<PlantType> source)
        {
            const PlantType missing = (PlantType)(-1);
            PlantType type = ReadInput(Name(plantType_PortName, "植物类型"), missing);
            if (type == missing) return;
            if (operation == ListStorageOperation.Add)
            {
                storedList = new List<PlantType>(source) { type };
            }
            else if (operation == ListStorageOperation.Remove)
            {
                storedList = new List<PlantType>(source);
                storedList.RemoveAll(candidate => candidate == type);
            }
        }

        public override void OnBoardStart(Board board)
        {
            if (initializeEmpty) storedList = new List<PlantType>();
        }

        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            if (portName == Name(count_PortName, "列表长度") || portName == "列表长度")
                return ConvertValue(storedList.Count, defaultValue);
            if (portName == Name(currentList_PortName, "当前列表") || portName == "当前列表")
                return ConvertValue(storedList, defaultValue);
            return defaultValue;
        }

        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            return NodeEditorControls.Enum(ui, operation, value => operation = value)
                + NodeEditorControls.Text(ui, "缓存", storedList.Count.ToString(), _ => { });
        }

        private static string Name(string configured, string fallback) =>
            string.IsNullOrEmpty(configured) ? fallback : configured;
    }
}
