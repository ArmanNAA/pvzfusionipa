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
    public class VariableAsset
    {
        public string name;
        public string variableId;
        public List<string> referencedNodeIds = new List<string>();

        public VariableAsset()
        {
        }
        public void RegisterNode(string nodeId)
        {
            if (!string.IsNullOrEmpty(nodeId) && !referencedNodeIds.Contains(nodeId))
                referencedNodeIds.Add(nodeId);
        }
        public void UnregisterNode(string nodeId)
        {
            if (!string.IsNullOrEmpty(nodeId))
                referencedNodeIds.Remove(nodeId);
        }
    }
}
