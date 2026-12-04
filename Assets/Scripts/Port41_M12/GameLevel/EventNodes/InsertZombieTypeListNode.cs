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
    public class InsertZombieTypeListNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;

        public InsertZombieTypeListNode()
        {
        }
        public override void Execute()
        {
            var node = Input<ListVariableNode>("列表", null);
            var asset = node != null ? node.Value : null;
            if (asset == null || asset.valueType != EventListValueType.僵尸类型)
            {
                Complete(false);
                return;
            }
            var val = Input<ZombieType>("值", (ZombieType)0);
            int index = Input("索引", 0);
            bool ok = index >= 0 && asset.Mutate(ListVariableAsset.Insert, index, val);
            Complete(ok);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("触发", PortType.Trigger, PortDirection.Input), new PortDefinition("列表", PortType.ListVariable, PortDirection.Input), new PortDefinition("值", PortType.ZombieType, PortDirection.Input), new PortDefinition("索引", PortType.Int, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("完成", PortType.Trigger, PortDirection.Output), new PortDefinition("失败", PortType.Trigger, PortDirection.Output), new PortDefinition("列表", PortType.ListVariable, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            if (port == "列表") return Result(Input<ListVariableNode>("列表", null), fallback);
            return fallback;
        }
    }
}
