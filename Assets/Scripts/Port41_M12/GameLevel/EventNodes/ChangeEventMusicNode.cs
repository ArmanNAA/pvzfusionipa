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
    public class ChangeEventMusicNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        public MusicType music;

        public ChangeEventMusicNode()
        {
        }
        public override void Execute()
        {
            var target = Input("音乐", music);
            if (Board.Instance == null || GameAPP.music == null || GameAPP.musicDrum == null
                || GameAPP.GetMusicClip(target) == null)
            {
                Complete(false);
                return;
            }
            GameAPP.ChangeMusic(target);
            Complete(true);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { InputPort("触发") };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort("完成"), OutputPort("失败") };
        }
        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            return NodeEditorControls.Enum(ui, music, value => music = value);
        }
    }
}
