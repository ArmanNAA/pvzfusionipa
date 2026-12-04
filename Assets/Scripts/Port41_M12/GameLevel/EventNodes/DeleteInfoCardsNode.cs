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
    public class DeleteInfoCardsNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        private int count;

        public DeleteInfoCardsNode()
        {
        }
        public override void Execute()
        {
            var cardObj = Input<GameObject>("卡牌对象", null);
            bool all = Input("全部", false);
            count = 0;
            if (all)
            {
                foreach (var card in EventCardOperations.GetCards())
                {
                    if (card is SpecialCard info && info.theCardType == FunctionCardType.InfoCard
                        && EventCardOperations.Delete(info))
                        count++;
                }
                Complete();
                return;
            }
            if (cardObj != null && cardObj.TryGetComponent<SpecialCard>(out var selected)
                && selected.theCardType == FunctionCardType.InfoCard && EventCardOperations.Delete(selected))
                count = 1;
            Complete();
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("触发", PortType.Trigger, PortDirection.Input), new PortDefinition("卡牌对象", PortType.GameObject, PortDirection.Input), new PortDefinition("全部", PortType.Bool, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort("完成"), OutputPort("删除数量", PortType.Int) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            return port == "删除数量" ? Result(count, fallback) : fallback;
        }
    }
}
