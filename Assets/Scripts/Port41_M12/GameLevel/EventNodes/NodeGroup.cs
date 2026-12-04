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
    public class NodeGroup
    {
        public string groupId;
        public string title;
        public Color backgroundColor;
        public List<string> nodeIds = new List<string>();
        public Vector2 position;
        public Vector2 size;
        public bool isFolded;

        public int NodeCount => nodeIds != null ? nodeIds.Count : 0;

        public NodeGroup()
        {
        }
        public void AddNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) return;
            nodeIds ??= new List<string>();
            if (!nodeIds.Contains(nodeId)) nodeIds.Add(nodeId);
        }
        public bool ContainsNode(string nodeId)
        {
            return !string.IsNullOrEmpty(nodeId) && nodeIds?.Contains(nodeId) == true;
        }
        public bool RemoveNode(string nodeId)
        {
            return !string.IsNullOrEmpty(nodeId) && nodeIds?.Remove(nodeId) == true;
        }
        public void ToggleFold()
        {
            isFolded = !isFolded;
        }
    }
}
