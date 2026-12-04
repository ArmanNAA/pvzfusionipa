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
    public class GetPlantsOnLayerNode : EventNodeBase
    {
        public Layer layer;

        public GetPlantsOnLayerNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort("行", PortType.Int),
                InputPort("列", PortType.Int)
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort("植物列表", PortType.PlantList) };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            if (portName != "植物列表") return defaultValue;
            var grid = Board.Instance?.EnsureGridSystem()?.GetGrid(ReadInput("列", 0), ReadInput("行", 0));
            var plants = grid == null ? new List<Plant>() : grid.GetPlantsOnLayer(layer).Where(plant => plant != null).ToList();
            return ConvertValue(plants, defaultValue);
        }
        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            return NodeEditorControls.Enum(ui, layer, value => layer = value);
        }
    }
}
