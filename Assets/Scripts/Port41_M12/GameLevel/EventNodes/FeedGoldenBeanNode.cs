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
    public class FeedGoldenBeanNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        private bool applied;

        public FeedGoldenBeanNode()
        {
        }
        public override void Execute()
        {
            var p = Input<Plant>("植物", null);
            if (p == null)
            {
                Complete(false);
                return;
            }
            var m = Board.Instance != null ? Board.Instance.GetComponent<Money>() : null;
            if (p is GoldSunflower && p.thePlantType == (int)PlantType.GoldSunflower)
            {
                if (m == null) m = Money.Instance;
                if (m != null) m.ReinforcePlant(p);
            }
            else if (m != null) m.ReinforcePlant(p);
            else p.Recover(p.thePlantMaxHealth);
            Complete(true);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("触发", PortType.Trigger, PortDirection.Input), new PortDefinition("植物", PortType.Plant, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("完成", PortType.Trigger, PortDirection.Output), new PortDefinition("失败", PortType.Trigger, PortDirection.Output), new PortDefinition("已生效", PortType.Bool, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            return fallback;
        }
    }
}
