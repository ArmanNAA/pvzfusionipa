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
    public class DoOnceNode : EventNodeBase
    {
        private bool fired;

        public DoOnceNode()
        {
        }
        public override void Execute()
        {
            if (ReadInput("重置", false))
            {
                fired = false;
                return;
            }
            if (!fired)
            {
                fired = true;
                TriggerConnectedNodes("首次触发");
            }
            else
            {
                TriggerConnectedNodes("已触发");
            }
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort("触发"),
                InputPort("重置", PortType.Bool)
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("首次触发", PortType.Trigger, PortDirection.Output), new PortDefinition("已触发", PortType.Trigger, PortDirection.Output) };
        }
        public override void OnRuntimeStopped()
        {
            fired = false;
        }
    }
}
