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
    public class RandomIntNode : EventNodeBase
    {
        public string min_PortName = "最小值";
        public string max_PortName = "最大值";
        public string result_PortName = "随机整数";

        public RandomIntNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(min_PortName) ? "最小值" : min_PortName, PortType.Int, legacyName: "min"),
                InputPort(string.IsNullOrEmpty(max_PortName) ? "最大值" : max_PortName, PortType.Int, legacyName: "max")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(result_PortName) ? "随机整数" : result_PortName, PortType.Int, legacyName: "result") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            string resultPort = string.IsNullOrEmpty(result_PortName) ? "随机整数" : result_PortName;
            if (portName != resultPort && portName != "随机整数") return defaultValue;
            int mn = ReadInput(string.IsNullOrEmpty(min_PortName) ? "最小值" : min_PortName, 0);
            int mx = ReadInput(string.IsNullOrEmpty(max_PortName) ? "最大值" : max_PortName, 100);
            if (mn > mx) { int tmp = mn; mn = mx; mx = tmp; }
            if (mx != int.MaxValue)
                return ConvertValue(UnityEngine.Random.Range(mn, mx + 1), defaultValue);

            // The exclusive upper bound cannot represent int.MaxValue + 1.
            long count = (long)mx - mn + 1;
            long limit = (1L << 32) / count * count;
            long bits;
            do
            {
                bits = ((long)UnityEngine.Random.Range(0, 65536) << 16)
                    | (uint)UnityEngine.Random.Range(0, 65536);
            } while (bits >= limit);
            return ConvertValue((int)(mn + bits % count), defaultValue);
        }
    }
}
