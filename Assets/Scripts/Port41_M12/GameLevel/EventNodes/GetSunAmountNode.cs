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
    public class GetSunAmountNode : EventNodeBase
    {
        public string sunAmount_PortName = "阳光数量";

        public GetSunAmountNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return Array.Empty<PortDefinition>();
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(sunAmount_PortName) ? "阳光数量" : sunAmount_PortName, PortType.Int, legacyName: "sunAmount") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            int sun = Board.Instance != null ? Board.Instance.theSun : 0;
            return ConvertValue(sun, defaultValue);
        }
    }
}
