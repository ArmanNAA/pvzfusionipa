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
    [Serializable]
    public class NodeInputDefault
    {
        public sealed class InputSource : EventNodeBase
        {
            internal NodeInputDefault input;

            public InputSource() { }

            public override PortDefinition[] GetInputPorts() => Array.Empty<PortDefinition>();

            public override PortDefinition[] GetOutputPorts() => new[]
            {
                OutputPort(input != null ? input.portName : "value", input != null ? input.portType : PortType.Trigger)
            };

            public override T GetPortValue<T>(string portName, T defaultValue)
            {
                if (input != null && input.TryGetValue(out var v)) return ConvertValue(v, defaultValue);
                return defaultValue;
            }
        }

        public string portName;
        public PortType portType;
        public string value;

        public NodeInputDefault()
        {
        }
        public static bool Supports(PortType type)
        {
            return type == PortType.Int || type == PortType.Float || type == PortType.Bool
                || type == PortType.String || type == PortType.PlantType || type == PortType.ZombieType
                || type == PortType.ToolType || type == PortType.BulletType;
        }
        public bool TryGetValue(out object result)
        {
            result = null;
            if (value == null) return false;
            switch (portType)
            {
                case PortType.Int:
                case PortType.PlantType:
                case PortType.ZombieType:
                case PortType.ToolType:
                case PortType.BulletType:
                    if (int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int iv))
                    {
                        result = iv;
                        return true;
                    }
                    return false;
                case PortType.Float:
                    if (float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float fv))
                    {
                        result = fv;
                        return true;
                    }
                    return false;
                case PortType.Bool:
                    if (bool.TryParse(value, out bool bv))
                    {
                        result = bv;
                        return true;
                    }
                    return false;
                case PortType.String:
                    result = value;
                    return true;
                default:
                    result = value;
                    return true;
            }
        }
    }
}
