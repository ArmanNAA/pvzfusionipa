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
    public class FindZombieTypeListValueNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;

        public FindZombieTypeListValueNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("列表", PortType.ListVariable, PortDirection.Input), new PortDefinition("值", PortType.ZombieType, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("索引", PortType.Int, PortDirection.Output), new PortDefinition("包含", PortType.Bool, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            if (port != "索引" && port != "包含") return fallback;
            var node = Input<ListVariableNode>("列表", null);
            var asset = node != null ? node.Value : null;
            int idx = -1;
            if (asset != null && asset.valueType == EventListValueType.僵尸类型)
            {
                var val = Input<ZombieType>("值", (ZombieType)0);
                idx = asset.IndexOf(val, Runtime);
            }
            if (port == "包含") return Result(idx >= 0, fallback);
            return Result(idx, fallback);
        }
    }
}
