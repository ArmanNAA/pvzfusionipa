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

public class WaitForUpdate : CustomYieldInstruction
{
    public class MainThreadAwaiter : INotifyCompletion
    {
    private Action continuation;
    
    public bool IsCompleted { get; set; }
    
    public MainThreadAwaiter() { }
    
    public void Complete()
    {
        IsCompleted = true;
        continuation?.Invoke();
    }
    
    
    public void GetResult()
    {
    }
    
    
    void System.Runtime.CompilerServices.INotifyCompletion.OnCompleted(Action continuation)
    {
        this.continuation = continuation;
    }
    
    }

    public override bool keepWaiting => false;

    public WaitForUpdate()
    {
    }
    public static IEnumerator CoroutineWrapper(IEnumerator theWorker, MainThreadAwaiter awaiter)
    {
        yield return theWorker;
        awaiter?.Complete();
    }
    public MainThreadAwaiter GetAwaiter()
    {
        var awaiter = new MainThreadAwaiter();
        if (GameAPP.Instance != null)
        {
            GameAPP.Instance.StartCoroutine(CoroutineWrapper(this, awaiter));
        }
        else
        {
            awaiter.Complete();
        }
        return awaiter;
    }
}
