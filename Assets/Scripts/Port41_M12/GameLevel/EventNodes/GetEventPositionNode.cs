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
    public class GetEventPositionNode : EventNodeBase
    {
        public GetEventPositionNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return Array.Empty<PortDefinition>();
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort("行", PortType.Int),
                OutputPort("列", PortType.Int),
                OutputPort("有位置", PortType.Bool)
            };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            int r = 0, c = 0;
            bool hasPos = Runtime != null && Runtime.TryGetEventPosition(out r, out c);
            if (portName == "有位置") return ConvertValue(hasPos, defaultValue);
            if (portName == "行") return ConvertValue(r, defaultValue);
            if (portName == "列") return ConvertValue(c, defaultValue);
            return defaultValue;
        }
    }
}
