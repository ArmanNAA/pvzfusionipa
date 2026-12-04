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
    public class GetZombieStatusNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        public EventZombieStatus status;

        public GetZombieStatusNode()
        {
        }
        public override PortDefinition[] GetInputPorts() => new[] { InputPort("僵尸", PortType.Zombie) };
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort("数值", PortType.Float),
                OutputPort("存在", PortType.Bool)
            };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            var zombie = Input<Zombie>("僵尸", null);
            float value = EventCombatOperations.GetStatus(zombie, status);
            if (portName == "存在") return Result(value > 0f, defaultValue);
            return portName == "数值" ? Result(value, defaultValue) : defaultValue;
        }
        public override int ShowEditorUI(RuntimeNodeUI ui) => NodeEditorControls.Enum(ui, status, value => status = value);
    }
}
