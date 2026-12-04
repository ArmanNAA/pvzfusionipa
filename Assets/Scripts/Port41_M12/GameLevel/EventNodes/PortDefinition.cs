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
    public class PortDefinition
    {
        public string portName;
        public PortType portType;
        public PortDirection direction;
        [NonSerialized] internal string legacyName;
        [NonSerialized] internal string alternateName;

        internal bool Matches(string name) => name != null && (portName == name || legacyName == name || alternateName == name);

        public PortDefinition(string name, PortType type, PortDirection dir)
        {
            portName = name;
            portType = type;
            direction = dir;
        }
    }
}
