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

public class GameMassage
{
    private static GameMassage _instance;
    private readonly Dictionary<string, EventInfo> _eventDic = new Dictionary<string, EventInfo>();

    public static GameMassage Instance => _instance ?? (_instance = new GameMassage());

    public GameMassage()
    {
    }
    public void AddEventListener(string name, UnityAction action)
    {
        if (string.IsNullOrEmpty(name) || action == null) return;
        if (_eventDic.TryGetValue(name, out var info) && info != null)
            info.actions += action;
        else
            _eventDic[name] = new EventInfo(action);
    }
    public void Clear()
    {
        _eventDic.Clear();
    }
    public void EventTrigger(string name)
    {
        if (string.IsNullOrEmpty(name)) return;
        if (_eventDic.TryGetValue(name, out var info) && info != null)
            info.actions?.Invoke();
    }
    public void RemoveEventLister(string name, UnityAction action)
    {
        if (string.IsNullOrEmpty(name) || action == null) return;
        if (_eventDic.TryGetValue(name, out var info) && info != null)
            info.actions -= action;
    }
}
