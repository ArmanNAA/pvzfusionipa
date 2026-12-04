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
    public class CopyListValuesNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;

        public CopyListValuesNode()
        {
        }
        public override void Execute()
        {
            var srcNode = Input<ListVariableNode>("源列表", null);
            var dstNode = Input<ListVariableNode>("目标列表", null);
            var src = srcNode != null ? srcNode.Value : null;
            var dst = dstNode != null ? dstNode.Value : null;
            if (src == null || dst == null || src.valueType != dst.valueType)
            {
                Complete(false);
                return;
            }
            if (ReferenceEquals(src, dst))
            {
                Complete();
                return;
            }
            if (dst.values == null) dst.values = new List<EventListValue>();
            dst.values.Clear();
            if (src.values != null)
            {
                foreach (var entry in src.values)
                {
                    if (dst.values.Count >= ListVariableAsset.MaxItems) break;
                    dst.values.Add(entry != null ? entry.Copy() : new EventListValue());
                }
            }
            Complete(true);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("触发", PortType.Trigger, PortDirection.Input), new PortDefinition("源列表", PortType.ListVariable, PortDirection.Input), new PortDefinition("目标列表", PortType.ListVariable, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("完成", PortType.Trigger, PortDirection.Output), new PortDefinition("失败", PortType.Trigger, PortDirection.Output) };
        }
    }
}
