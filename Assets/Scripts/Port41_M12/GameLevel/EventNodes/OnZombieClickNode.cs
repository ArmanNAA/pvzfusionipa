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
    public class OnZombieClickNode : EventSuggestedNode
    {
        private Zombie clickedZombie;
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;

        public OnZombieClickNode()
        {
        }
        public override void Execute()
        {
            if (clickedZombie != null) TriggerConnectedNodes("触发");
        }
        public override PortDefinition[] GetInputPorts()
        {
            return Array.Empty<PortDefinition>();
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("触发", PortType.Trigger, PortDirection.Output), new PortDefinition("僵尸", PortType.Zombie, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            if (port == "僵尸") return Result(clickedZombie, fallback);
            return fallback;
        }
        public void SetZombie(Zombie zombie) { clickedZombie = zombie; }
    }
}
