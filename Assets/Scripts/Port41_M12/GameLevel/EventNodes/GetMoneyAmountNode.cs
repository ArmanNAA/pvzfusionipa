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
    public class GetMoneyAmountNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;

        public GetMoneyAmountNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return Array.Empty<PortDefinition>();
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("金币", PortType.Int, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            int money = Board.Instance != null ? Board.Instance.theMoney : 0;
            return ConvertValue(money, defaultValue);
        }
    }
}
