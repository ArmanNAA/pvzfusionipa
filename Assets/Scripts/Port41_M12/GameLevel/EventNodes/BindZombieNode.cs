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
    public class BindZombieNode : EventNodeBase
    {
        public string bindingName;

        public BindZombieNode()
        {
        }
        public override void Execute()
        {
            var zombie = ReadInput<Zombie>("僵尸", null);
            var key = ReadInput("名称", bindingName);
            if (zombie != null && Runtime != null && Runtime.BindEntity(key, zombie))
                TriggerConnectedNodes("成功");
            else
                TriggerConnectedNodes("目标不存在");
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort("触发"),
                InputPort("名称", PortType.String),
                InputPort("僵尸", PortType.Zombie)
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("成功", PortType.Trigger, PortDirection.Output), new PortDefinition("目标不存在", PortType.Trigger, PortDirection.Output) };
        }
        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            return NodeEditorControls.Text(ui, "绑定名称（本关卡共享）", bindingName, value => bindingName = value);
        }
    }
}
