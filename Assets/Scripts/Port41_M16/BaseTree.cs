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

public class BaseTree : MonoBehaviour
{
    public TreeNode head;

    public BaseTree()
    {
    }
    public void AddNode(TreeNode parent, TreeNode treeNode)
    {
        if (treeNode == null) return;
        if (head == null && parent == null)
        {
            head = treeNode;
            return;
        }
        TreeNode host = parent != null ? parent : head;
        treeNode.parent = host;
        if (host != null && !host.childs.Contains(treeNode))
            host.childs.Add(treeNode);
    }
    public void Traverse(Action<TreeNode> action)
    {
        if (head == null || action == null) return;
        var q = new Queue<TreeNode>();
        var visited = new HashSet<TreeNode>();
        q.Enqueue(head);
        visited.Add(head);
        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            if (cur == null) continue;
            action(cur);
            if (cur.childs == null) continue;
            foreach (var child in cur.childs)
            {
                if (child != null && visited.Add(child))
                    q.Enqueue(child);
            }
        }
    }
}
