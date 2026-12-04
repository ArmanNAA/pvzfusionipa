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

public class PeriodTimerManager
{
    public class Timer : IDisposable
    {
    public float Interval;
    public float RemainingTime;
    private Action action;
    public bool cycle;
    public bool end;
    private bool disposed;
    
    public Action Action => action;
    
    public Timer(float interval, Action action, bool startImmediately, bool cycle)
    {
        this.Interval = interval;
        this.action = action;
        this.RemainingTime = startImmediately ? 0f : interval;
        this.cycle = cycle;
    }
    
    public void Dispose()
    {
        if (disposed) return;
        action = null;
        end = true;
        disposed = true;
    }
    
    
    public void OnUpdate()
    {
        if (disposed) return;
        RemainingTime -= Time.deltaTime;
        if (RemainingTime <= 0f)
        {
            RemainingTime = Interval;
            action?.Invoke();
            if (!cycle) end = true;
        }
    }
    
    }

    private readonly List<Timer> timers = new List<Timer>();

    public PeriodTimerManager()
    {
    }
    public void OnUpdate()
    {
        if (timers == null) return;
        for (int i = timers.Count - 1; i >= 0; i--)
        {
            var timer = timers[i];
            if (timer == null)
            {
                timers.RemoveAt(i);
                continue;
            }
            timer.OnUpdate();
            if (timer.end)
            {
                timers.RemoveAt(i);
            }
        }
    }
}
