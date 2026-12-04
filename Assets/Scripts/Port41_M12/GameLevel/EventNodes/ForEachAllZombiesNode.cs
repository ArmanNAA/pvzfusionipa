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
    public class ForEachAllZombiesNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        private Zombie current;
        private int index;

        public ForEachAllZombiesNode()
        {
        }
        public override void Execute()
        {
            var board = Board.Instance;
            var list = board == null || board.zombieArray == null
                ? Array.Empty<Zombie>() : board.zombieArray.Where(entry => entry != null)
                    .Select(entry => entry.GetComponent<Zombie>())
                    .Where(zombie => zombie != null && zombie.theStatus != 1).ToArray();
            var runtime = Runtime;
            if (runtime == null) return;
            int offset = 0;
            Advance();

            void Advance()
            {
                while (offset < list.Length && (list[offset] == null || list[offset].theStatus == 1))
                    offset++;
                if (offset >= list.Length)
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
            return new[] { new PortDefinition("触发", PortType.Trigger, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("每次循环", PortType.Trigger, PortDirection.Output), new PortDefinition("当前僵尸", PortType.Zombie, PortDirection.Output), new PortDefinition("索引", PortType.Int, PortDirection.Output), new PortDefinition("完成", PortType.Trigger, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            if (port == "当前僵尸") return Result(current, fallback);
            return Result(index, fallback);
        }
    }
}
