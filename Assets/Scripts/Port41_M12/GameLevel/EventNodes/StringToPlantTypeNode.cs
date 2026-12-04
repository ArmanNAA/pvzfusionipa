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
    public class StringToPlantTypeNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;

        public StringToPlantTypeNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("字符串", PortType.String, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("值", PortType.PlantType, PortDirection.Output), new PortDefinition("有效", PortType.Bool, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            string s = Input("字符串", string.Empty);
            PlantType pt = default;
            bool ok = !string.IsNullOrEmpty(s) && Enum.TryParse<PlantType>(s, true, out pt) && Enum.IsDefined(typeof(PlantType), pt);
            if (!ok && int.TryParse(s, out int n) && Enum.IsDefined(typeof(PlantType), n)) { pt = (PlantType)n; ok = true; }
            if (port == "有效") return Result(ok, fallback);
            if (port == "值") return ok ? Result(pt, fallback) : fallback;
            return fallback;
        }
    }
}
