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
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine.U2D;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using AutoChess;
using RhythmGame;
using RhythmGameEditor;
using VarietyFX;
using PVPScaryPot;
using HuaLun;
using UI;

public class PlantMixTreeNode
{
    public List<PlantMixTreeNode> AllDescendants { get; set; }
    public int Depth { get; set; }
    public List<PlantMixTreeNode> DirectChildren { get; set; }
    public bool IsBasicPlant { get; set; }
    public PlantType PlantType { get; set; }
    public Dictionary<PlantType, PlantType> Recipes { get; set; }

    public PlantMixTreeNode(PlantType plantType)
    {
        PlantType = plantType;
        DirectChildren = new List<PlantMixTreeNode>();
        AllDescendants = new List<PlantMixTreeNode>();
        Recipes = new Dictionary<PlantType, PlantType>();
        IsBasicPlant = true;
    }
    public bool CanMixInto(PlantType targetPlant)
    {
        if (PlantType == targetPlant) return true;
        if (AllDescendants != null)
            foreach (var d in AllDescendants)
                if (d != null && d.PlantType == targetPlant) return true;
        if (Recipes != null)
            foreach (var kv in Recipes)
                if (kv.Value == targetPlant) return true;
        return false;
    }
    public int GetAllDescendantsCount()
    {
        return AllDescendants != null ? AllDescendants.Count : 0;
    }
    public int GetDirectChildrenCount()
    {
        return DirectChildren != null ? DirectChildren.Count : 0;
    }
    public void PrintTree()
    {
        Debug.Log($"=== {PlantType} 融合树 ===");
        var visited = new HashSet<PlantType>();
        var q = new Queue<PlantMixTreeNode>();
        q.Enqueue(this);
        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            if (cur == null || !visited.Add(cur.PlantType)) continue;
            string indent = new string(' ', Mathf.Max(0, cur.Depth) * 2);
            Debug.Log($"{indent}{cur.PlantType} (深度:{cur.Depth}, 直接子节点:{cur.GetDirectChildrenCount()})");
            if (cur.DirectChildren != null)
                foreach (var c in cur.DirectChildren)
                    if (c != null) q.Enqueue(c);
        }
        Debug.Log($"总后代数: {GetAllDescendantsCount()}");
    }
    public bool TryMixWith(PlantType otherPlant, out PlantType result)
    {
        if (Recipes != null && Recipes.TryGetValue(otherPlant, out result))
            return true;
        result = default;
        return false;
    }
}
