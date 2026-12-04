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
    public class ToolTypeValueNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        public EventToolType toolType;

        public ToolTypeValueNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return Array.Empty<PortDefinition>();
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort("工具类型", PortType.ToolType) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            return Result(toolType, fallback);
        }
        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            return NodeEditorControls.Enum(ui, toolType, value => toolType = value);
        }
    }
}
