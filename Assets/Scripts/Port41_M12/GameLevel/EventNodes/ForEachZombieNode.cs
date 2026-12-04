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
    public class ForEachZombieNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        private Zombie current;
        private int index;

        public ForEachZombieNode()
        {
        }
        public override void Execute()
        {
            var list = Input<List<Zombie>>("僵尸列表", null)?.ToArray();
            var runtime = Runtime;
            if (runtime == null) return;
            int offset = 0;
            Advance();

            void Advance()
            {
                if (list == null || offset >= list.Length)
                {
                    TriggerConnectedNodes("完成");
                    return;
                }
                runtime.ConsumeIteration(this);
                current = list[offset];
                index = offset++;
                runtime.Continue(this, Advance);
                TriggerConnectedNodes("每次循环");
            }
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("触发", PortType.Trigger, PortDirection.Input), new PortDefinition("僵尸列表", PortType.ZombieList, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("每次循环", PortType.Trigger, PortDirection.Output), new PortDefinition("当前僵尸", PortType.Zombie, PortDirection.Output), new PortDefinition("索引", PortType.Int, PortDirection.Output), new PortDefinition("完成", PortType.Trigger, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            if (portName == "当前僵尸") return Result(current, defaultValue);
            return Result(index, defaultValue);
        }
    }
}
