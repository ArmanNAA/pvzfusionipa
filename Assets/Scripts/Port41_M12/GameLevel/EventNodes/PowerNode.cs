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
    public class PowerNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;

        public PowerNode()
        {
        }
        private float Calculate(out bool valid)
        {
            float val = Input("数值", 1f);
            float exp = Input("指数", 1f);
            valid = Finite(val) && Finite(exp);
            if (!valid) return 0f;
            double res = Math.Pow(val, exp);
            valid = res >= -float.MaxValue && res <= float.MaxValue;
            return valid ? (float)res : 0f;
        }
        public override PortDefinition[] GetInputPorts() => new[] { InputPort("数值", PortType.Float), InputPort("指数", PortType.Float) };
        public override PortDefinition[] GetOutputPorts() => new[] { OutputPort("结果", PortType.Float), OutputPort("有效", PortType.Bool) };
        public override T GetPortValue<T>(string port, T fallback)
        {
            if (port != "结果" && port != "有效") return fallback;
            float res = Calculate(out bool valid);
            if (port == "有效") return Result(valid, fallback);
            return Result(res, fallback);
        }
    }
}
