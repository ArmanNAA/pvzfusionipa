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
    public class ObjectToStringNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;

        public ObjectToStringNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("对象", PortType.GameObject, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("文本", PortType.String, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            if (port != "文本") return fallback;
            var go = Input<GameObject>("对象", null);
            string tok = Runtime?.ObjectToken(go) ?? string.Empty;
            return Result(tok, fallback);
        }
    }
}
