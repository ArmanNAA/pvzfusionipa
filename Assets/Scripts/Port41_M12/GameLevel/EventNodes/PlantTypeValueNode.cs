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
    public class PlantTypeValueNode : EventNodeBase
    {
        public PlantType value = (PlantType)(-1);
        public string value_PortName = "植物类型";

        public PlantTypeValueNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return Array.Empty<PortDefinition>();
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(value_PortName) ? "植物类型" : value_PortName, PortType.PlantType, legacyName: "value") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            string output = string.IsNullOrEmpty(value_PortName) ? "植物类型" : value_PortName;
            return portName == output || portName == "植物类型" || portName == "完成"
                ? ConvertValue(value, defaultValue) : defaultValue;
        }
        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            if (ui == null) return 0;
            string pName = Lawnf.GetName(value);
            if (string.IsNullOrEmpty(pName)) pName = value.ToString();
            int rows = NodeEditorControls.Text(ui, "植物类型", pName, s => { if (Enum.TryParse<PlantType>(s, true, out var pt)) value = pt; });
            return rows;
        }
    }
}
