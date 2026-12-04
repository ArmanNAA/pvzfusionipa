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
    public class GetMouseWorldPositionNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;

        public GetMouseWorldPositionNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return Array.Empty<PortDefinition>();
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("坐标", PortType.Vector3, PortDirection.Output), new PortDefinition("行", PortType.Int, PortDirection.Output), new PortDefinition("列", PortType.Int, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            var mouse = Mouse.Instance;
            if (mouse == null) return fallback;
            if (port == "行") return Result(mouse.theMouseRow, fallback);
            if (port == "列") return Result(mouse.theMouseColumn, fallback);
            if (port == "坐标" && Camera.main != null) return Result(mouse.WorldPointerPosition, fallback);
            return fallback;
        }
    }
}
