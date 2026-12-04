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
    public class SetToolCooldownNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;

        public SetToolCooldownNode()
        {
        }
        public override void Execute()
        {
            var type = Input("类型", EventToolType.无);
            float total = Input("总秒数", 15f);
            float rem = Input("剩余秒数", 0f);
            if (!Finite(total) || !Finite(rem))
            {
                Complete(false);
                return;
            }
            total = Mathf.Max(0f, total);
            Complete(EventToolOperations.TrySetCooldown(type, total, Mathf.Clamp(rem, 0f, total)));
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("触发", PortType.Trigger, PortDirection.Input), new PortDefinition("类型", PortType.ToolType, PortDirection.Input), new PortDefinition("总秒数", PortType.Float, PortDirection.Input), new PortDefinition("剩余秒数", PortType.Float, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("完成", PortType.Trigger, PortDirection.Output), new PortDefinition("失败", PortType.Trigger, PortDirection.Output) };
        }
    }
}
