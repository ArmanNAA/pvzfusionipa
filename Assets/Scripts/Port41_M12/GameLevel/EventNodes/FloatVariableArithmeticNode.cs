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
    public class FloatVariableArithmeticNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        public EventArithmeticOperation operation;

        public FloatVariableArithmeticNode()
        {
        }
        public override void Execute()
        {
            var node = Input<FloatVariableNode>("变量", null);
            if (node == null)
            {
                Complete(false);
                return;
            }
            float a = node.Value;
            float b = Input("操作数", 1f);
            if (!Finite(a) || !Finite(b))
            {
                Reject("运算值必须有限");
                return;
            }
            if ((operation == EventArithmeticOperation.除 || operation == EventArithmeticOperation.取余) && b == 0f)
            {
                Reject("除数不能为0");
                return;
            }
            float result = operation switch
            {
                EventArithmeticOperation.加 => a + b,
                EventArithmeticOperation.减 => a - b,
                EventArithmeticOperation.乘 => a * b,
                EventArithmeticOperation.除 => a / b,
                EventArithmeticOperation.取余 => a % b,
                _ => a
            };
            if (!Finite(result))
            {
                Reject("小数运算溢出，原值保留");
                return;
            }
            node.Value = result;
            Complete(true);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { InputPort("触发"), InputPort("变量", PortType.FloatVariable), InputPort("操作数", PortType.Float) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort("完成"), OutputPort("失败"),
                OutputPort("变量", PortType.FloatVariable), OutputPort("结果", PortType.Float)
            };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            if (port != "变量" && port != "结果") return fallback;
            var variable = Input<FloatVariableNode>("变量", null);
            return port == "变量" ? Result(variable, fallback) : Result(variable?.Value ?? 0f, fallback);
        }
        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            return NodeEditorControls.Enum(ui, operation, value => operation = value);
        }
    }
}
