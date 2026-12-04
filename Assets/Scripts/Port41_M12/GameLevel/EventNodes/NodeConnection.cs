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
    public class NodeConnection
    {
        public string sourceNodeId;
        public string sourcePortName;
        public string targetNodeId;
        public string targetPortName;

        public NodeConnection()
        {
        }
        public NodeConnection(string sourceNode, string sourcePort, string targetNode, string targetPort)
        {
            sourceNodeId = sourceNode;
            sourcePortName = sourcePort;
            targetNodeId = targetNode;
            targetPortName = targetPort;
        }
    }
}
