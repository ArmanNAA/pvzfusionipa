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
    public class SilencePlantNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;

        public SilencePlantNode()
        {
        }
        public override void Execute()
        {
            var p = Input<Plant>("植物", null);
            float sec = Input("秒数", 1f);
            if (p == null)
            {
                Complete(false);
                return;
            }
            if (!Finite(sec) || sec <= 0f || sec > 100000f)
            {
                Reject("沉默秒数必须大于0且不超过100000");
                return;
            }
            float before = p.attributeCountdown;
            p.TryBeDisable(sec, Input("强制", false));
            Complete(p.attributeCountdown > before);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("触发", PortType.Trigger, PortDirection.Input), new PortDefinition("植物", PortType.Plant, PortDirection.Input), new PortDefinition("秒数", PortType.Float, PortDirection.Input), new PortDefinition("强制", PortType.Bool, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("完成", PortType.Trigger, PortDirection.Output), new PortDefinition("失败", PortType.Trigger, PortDirection.Output) };
        }
    }
}
