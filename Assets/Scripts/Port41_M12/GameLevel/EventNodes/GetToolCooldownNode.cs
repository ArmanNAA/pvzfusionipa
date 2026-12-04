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
    public class GetToolCooldownNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;

        public GetToolCooldownNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("类型", PortType.ToolType, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("总秒数", PortType.Float, PortDirection.Output), new PortDefinition("剩余秒数", PortType.Float, PortDirection.Output), new PortDefinition("存在", PortType.Bool, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            var type = Input("类型", EventToolType.无);
            bool exists = EventToolOperations.TryGetCooldown(type, out float duration, out float remaining);
            switch (port)
            {
                case "存在": return Result(exists, fallback);
                case "总秒数": return Result(duration, fallback);
                case "剩余秒数": return Result(remaining, fallback);
                default: return fallback;
            }
        }
    }
}
