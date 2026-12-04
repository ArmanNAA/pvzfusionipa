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
    public class SetWaveCountdownPausedNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        private Board affected;

        public SetWaveCountdownPausedNode()
        {
        }
        public override void Execute()
        {
            affected = Board.Instance;
            if (affected != null)
                affected.eventWaveCountdownPaused = Input("暂停", true);
            Complete(affected != null);
        }
        public override PortDefinition[] GetInputPorts() => new[] { InputPort("触发"), InputPort("暂停", PortType.Bool) };
        public override PortDefinition[] GetOutputPorts() => new[] { OutputPort("完成"), OutputPort("失败") };
        public override void OnRuntimeStopped()
        {
            if (affected != null) affected.eventWaveCountdownPaused = false;
            affected = null;
        }
    }
}
