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
    public class GetPlantBasicComponentsNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;

        public GetPlantBasicComponentsNode()
        {
        }
        private void Collect(PlantType type, List<PlantType> output, HashSet<PlantType> path, int depth)
        {
            if (output == null || depth > 16 || !path.Add(type)) return;
            try
            {
                if (MixData.TryGetParents((int)type, out int a, out int b) && a >= 0 && b >= 0)
                {
                    Collect((PlantType)a, output, path, depth + 1);
                    Collect((PlantType)b, output, path, depth + 1);
                    return;
                }
                if (Enum.IsDefined(typeof(PlantType), type))
                    output.Add(type);
            }
            finally
            {
                path.Remove(type);
            }
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { InputPort("植物类型", PortType.PlantType) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort("植物类型列表", PortType.PlantTypeList) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            var pt = Input("植物类型", PlantType.Peashooter);
            var list = new List<PlantType>();
            Collect(pt, list, new HashSet<PlantType>(), 0);
            return Result(list, fallback);
        }
    }
}
