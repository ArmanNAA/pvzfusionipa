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
    public class PlayZombieAnimNode : EventNodeBase
    {
        public string animationName = "idle";
        public string trigger_PortName = "触发";
        public string zombie_PortName = "僵尸";

        public PlayZombieAnimNode()
        {
        }
        public override void Execute()
        {
            var zombie = ReadInput<Zombie>(string.IsNullOrEmpty(zombie_PortName) ? "僵尸" : zombie_PortName, null);
            if (zombie != null && zombie.anim != null && !string.IsNullOrEmpty(animationName))
                zombie.anim.Play(animationName);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(zombie_PortName) ? "僵尸" : zombie_PortName, PortType.Zombie, legacyName: "zombie")
            };
        }
        public override PortDefinition[] GetOutputPorts() => Array.Empty<PortDefinition>();
        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            if (ui == null) return 0;
            string current = animationName ?? string.Empty;
            int rows = NodeEditorControls.Text(ui, "动画名", current, v => animationName = v);
            if (ui.valueInputField != null) ui.valueInputField.contentType = TMP_InputField.ContentType.Standard;
            return rows;
        }
    }
}
