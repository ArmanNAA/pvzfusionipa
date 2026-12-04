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
    public class OnZombieHealthBelowNode : EventNodeBase
    {
        private Zombie watched;
        private bool fired;

        public OnZombieHealthBelowNode()
        {
        }
        public override void Execute()
        {
            TriggerConnectedNodes("触发");
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { InputPort("僵尸", PortType.Zombie), InputPort("血量比例", PortType.Float) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort("触发"), OutputPort("僵尸", PortType.Zombie) };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            if (portName == "僵尸") return ConvertValue(watched, defaultValue);
            return defaultValue;
        }
        public override void OnRuntimeStopped()
        {
            watched = null;
            fired = false;
        }
        public bool Poll()
        {
            var z = ReadInput<Zombie>("僵尸", null);
            if (z != watched)
            {
                watched = z;
                fired = false;
            }
            if (fired || watched == null || watched.theHealth <= 0f || watched.theMaxHealth <= 0) return false;
            float ratio = Mathf.Clamp01(ReadInput("血量比例", 0.5f));
            float cur = z.theMaxHealth > 0 ? Mathf.Clamp01(z.theHealth / z.theMaxHealth) : 0f;
            if (cur <= ratio)
            {
                fired = true;
                return true;
            }
            return false;
        }
    }
}
