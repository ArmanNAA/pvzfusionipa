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

public class QuestNode : MonoBehaviour
{
    public QuestNode parent;
    public List<QuestNode> childs = new List<QuestNode>();
    [Header("任务描述")]
    public int id;
    public string questName;
    public string questDescription;
    [Header("任务目标")]
    public QuestType questType;
    public QuestTarget questTarget;
    public int target;
    [Header("任务奖励")]
    public QuestAward questAward;
    public int award;
    [Header("任务状态")]
    public bool onTask;
    public bool completed;

    public QuestNode()
    {
    }
    public void AddQuest()
    {
        if (onTask || completed) return;
        onTask = true;
    }
    public bool Check()
    {
        if (completed) return true;
        if (childs != null && childs.Count > 0)
        {
            foreach (var c in childs)
                if (c != null && !c.Check()) return false;
        }
        return completed;
    }
}
