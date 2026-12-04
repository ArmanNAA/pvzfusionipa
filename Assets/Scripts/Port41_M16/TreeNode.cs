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

public class TreeNode : MonoBehaviour
{
    public TreeNode parent;
    public List<TreeNode> childs = new List<TreeNode>();

    public TreeNode()
    {
    }
    public void AddNode()
    {
        // The PC distribution contains no Tree/Node prefab. A child carries the same data component as its parent.
        var go = new GameObject($"TreeNode_{childs.Count}", typeof(TreeNode));
        go.transform.SetParent(transform, false);
        var tn = go.GetComponent<TreeNode>();
        tn.parent = this;
        tn.transform.position = transform.position + new Vector3(0.5f * (childs.Count + 1), -1f, 0f);
        childs.Add(tn);
    }
    public void Clear()
    {
        if (childs == null) return;
        foreach (var c in childs)
            if (c != null) DestroyImmediate(c.gameObject);
        childs.Clear();
    }
    private TreeNode GetHead()
    {
        var cur = this;
        int guard = 64;
        while (cur.parent != null && guard-- > 0) cur = cur.parent;
        return cur;
    }
}
