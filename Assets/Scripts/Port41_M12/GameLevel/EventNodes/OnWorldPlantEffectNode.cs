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
    public class OnWorldPlantEffectNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        public EventWorldEffect effect;
        private int row;

        public OnWorldPlantEffectNode()
        {
        }
        public override void Execute()
        {
            TriggerConnectedNodes("触发");
        }
        public override PortDefinition[] GetInputPorts() => Array.Empty<PortDefinition>();
        public override PortDefinition[] GetOutputPorts() => new[] { OutputPort("触发"), OutputPort("行", PortType.Int) };
        public override T GetPortValue<T>(string port, T fallback) => port == "行" ? Result(row, fallback) : fallback;
        public void SetRow(int value) { row = value; }
        public override int ShowEditorUI(RuntimeNodeUI ui) => NodeEditorControls.Enum(ui, effect, value => effect = value);
    }
}
