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
    public class StringValueNode : EventNodeBase
    {
        public string value;
        public string value_PortName = "值";

        public StringValueNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return Array.Empty<PortDefinition>();
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(string.IsNullOrEmpty(value_PortName) ? "值" : value_PortName, PortType.String, legacyName: "value"),
            };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            return ConvertValue(value, defaultValue);
        }
        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            if (ui == null) return 0;
            int rows = NodeEditorControls.Text(ui, "文本", value ?? string.Empty, val => value = val);
            if (ui.valueInputField != null) ui.valueInputField.lineType = TMP_InputField.LineType.MultiLineNewline;
            return rows;
        }
    }
}
