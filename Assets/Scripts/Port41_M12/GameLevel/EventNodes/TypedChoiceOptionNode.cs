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
    public class TypedChoiceOptionNode : AddMultipleChoiceOptionNode
    {
        public TypedChoiceOptionNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return UseChoiceOptions(base.GetInputPorts());
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return UseChoiceOptions(base.GetOutputPorts());
        }

        internal static PortDefinition[] UseChoiceOptions(PortDefinition[] ports)
        {
            foreach (var port in ports)
                if (port.portType == PortType.GameObject) port.portType = PortType.ChoiceOptions;
            return ports;
        }
    }
}
