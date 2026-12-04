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
    public class SetZombieStatusNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        public EventZombieStatus status;

        public SetZombieStatusNode()
        {
        }
        public override void Execute()
        {
            var z = Input<Zombie>("僵尸", null);
            float v = Input("数值", 0f);
            Complete(z != null && Finite(v) && EventCombatOperations.SetStatus(z, status, v));
        }
        public override PortDefinition[] GetInputPorts() => new[] { InputPort("触发"), InputPort("僵尸", PortType.Zombie), InputPort("数值", PortType.Float) };
        public override PortDefinition[] GetOutputPorts() => new[] { OutputPort("完成"), OutputPort("失败") };
        public override int ShowEditorUI(RuntimeNodeUI ui) => NodeEditorControls.Enum(ui, status, value => status = value);
    }
}
