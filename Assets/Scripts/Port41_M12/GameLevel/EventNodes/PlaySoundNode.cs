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
    public class PlaySoundNode : EventNodeBase
    {
        public int soundId;
        public string trigger_PortName = "触发";
        public string soundId_PortName = "音效ID";

        public PlaySoundNode()
        {
        }
        public override void Execute()
        {
            string port = string.IsNullOrEmpty(soundId_PortName) ? "音效ID" : soundId_PortName;
            int id = ReadInput(port, soundId);
            GameAPP.PlaySound(id);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(soundId_PortName) ? "音效ID" : soundId_PortName, PortType.Int, legacyName: "soundId")
            };
        }
        public override PortDefinition[] GetOutputPorts() => Array.Empty<PortDefinition>();
    }
}
