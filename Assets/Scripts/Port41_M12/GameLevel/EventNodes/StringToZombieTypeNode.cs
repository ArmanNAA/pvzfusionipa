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
    public class StringToZombieTypeNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;

        public StringToZombieTypeNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("字符串", PortType.String, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("值", PortType.ZombieType, PortDirection.Output), new PortDefinition("有效", PortType.Bool, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            string s = Input("字符串", string.Empty);
            ZombieType zt = default;
            bool ok = !string.IsNullOrEmpty(s) && Enum.TryParse<ZombieType>(s, true, out zt) && Enum.IsDefined(typeof(ZombieType), zt);
            if (!ok && int.TryParse(s, out int n) && Enum.IsDefined(typeof(ZombieType), n)) { zt = (ZombieType)n; ok = true; }
            if (port == "有效") return Result(ok, fallback);
            if (port == "值") return ok ? Result(zt, fallback) : fallback;
            return fallback;
        }
    }
}
