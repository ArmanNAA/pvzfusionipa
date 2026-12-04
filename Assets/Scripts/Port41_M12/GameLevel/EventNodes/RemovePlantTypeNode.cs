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
    public class RemovePlantTypeNode : EventNodeBase
    {
        public string list_PortName = "植物类型列表";
        public string plantType_PortName = "要删除的类型";
        public string resultList_PortName = "结果列表";
        public string success_PortName = "是否成功";

        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort(Name(list_PortName, "植物类型列表"), PortType.PlantTypeList, legacyName: "list"),
            InputPort(Name(plantType_PortName, "要删除的类型"), PortType.PlantType, legacyName: "plantType")
        };

        public override PortDefinition[] GetOutputPorts() => new[]
        {
            OutputPort(Name(resultList_PortName, "结果列表"), PortType.PlantTypeList, legacyName: "resultList"),
            OutputPort(Name(success_PortName, "是否成功"), PortType.Bool, legacyName: "success")
        };

        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            bool successPort = portName == Name(success_PortName, "是否成功")
                || portName == "成功" || portName == "是否成功";
            if (!successPort && portName != Name(resultList_PortName, "结果列表") && portName != "结果列表")
                return defaultValue;

            var source = ReadInput<List<PlantType>>(Name(list_PortName, "植物类型列表"), null);
            var result = source == null ? new List<PlantType>() : new List<PlantType>(source);
            bool removed = source != null && result.Remove(ReadInput(Name(plantType_PortName, "要删除的类型"), (PlantType)(-1)));
            return successPort ? ConvertValue(removed, defaultValue) : ConvertValue(result, defaultValue);
        }

        private static string Name(string configured, string fallback) =>
            string.IsNullOrEmpty(configured) ? fallback : configured;
    }
}
