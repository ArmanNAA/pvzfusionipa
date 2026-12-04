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
    public class GetBoundZombieNode : EventNodeBase
    {
        public string bindingName;

        public GetBoundZombieNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { InputPort("名称", PortType.String) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort("僵尸", PortType.Zombie), OutputPort("存在", PortType.Bool) };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            var key = ReadInput("名称", bindingName);
            var found = Runtime != null ? Runtime.GetEntity<Zombie>(key) : null;
            if (portName == "存在") return ConvertValue(found != null, defaultValue);
            if (portName == "僵尸") return ConvertValue(found, defaultValue);
            return defaultValue;
        }
        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            return NodeEditorControls.Text(ui, "读取绑定名称", bindingName, value => bindingName = value);
        }
    }
}
