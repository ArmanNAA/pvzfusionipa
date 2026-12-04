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
    public class SetEventObjectTransformNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;

        public SetEventObjectTransformNode()
        {
        }
        public override void Execute()
        {
            var go = Input<GameObject>("对象", null);
            Vector3 pos = Input("位置", Vector3.zero);
            float scale = Input("大小倍率", 1f);
            if (go == null || Runtime == null || !Runtime.OwnsObject(go) || !Finite(pos.x) || !Finite(pos.y) || !Finite(pos.z) || !Finite(scale))
            {
                Complete(false);
                return;
            }
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * Mathf.Max(0.01f, scale);
            Complete(true);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("触发", PortType.Trigger, PortDirection.Input), new PortDefinition("对象", PortType.GameObject, PortDirection.Input), new PortDefinition("位置", PortType.Vector3, PortDirection.Input), new PortDefinition("大小倍率", PortType.Float, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("完成", PortType.Trigger, PortDirection.Output), new PortDefinition("失败", PortType.Trigger, PortDirection.Output) };
        }
    }
}
