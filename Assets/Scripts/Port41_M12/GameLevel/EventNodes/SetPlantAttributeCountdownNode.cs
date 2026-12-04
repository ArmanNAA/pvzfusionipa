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
    [Serializable]
    public class SetPlantAttributeCountdownNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;

        public SetPlantAttributeCountdownNode()
        {
        }
        public override void Execute()
        {
            var p = Input<Plant>("植物", null);
            float remaining = Input("剩余秒数", 0f);
            float maximum = Input("最大秒数", -1f);
            if (p == null || !Finite(remaining) || !Finite(maximum) || remaining < 0f || remaining > 1000000f
                || maximum < -1f || maximum > 1000000f)
            {
                Complete(false);
                return;
            }
            p.SetAttributeCountdown(remaining, maximum);
            Complete(true);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("触发", PortType.Trigger, PortDirection.Input), new PortDefinition("植物", PortType.Plant, PortDirection.Input), new PortDefinition("剩余秒数", PortType.Float, PortDirection.Input), new PortDefinition("最大秒数", PortType.Float, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("完成", PortType.Trigger, PortDirection.Output), new PortDefinition("失败", PortType.Trigger, PortDirection.Output) };
        }
    }
}
