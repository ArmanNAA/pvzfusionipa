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

public static class TimePeriod
{
    public static async void StartPeriod(float interval, CancellationToken cancellationToken, Action OnStart = null, Action OnCycle = null, Action OnEnd = null, bool immediately = false, int cycleCount = 1)
    {
        try
        {
            OnStart?.Invoke();
            if (immediately) OnCycle?.Invoke();
            int remaining = Mathf.Max(1, cycleCount);
            float wait = Mathf.Max(0.01f, interval);
            while (remaining > 0 && !cancellationToken.IsCancellationRequested)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(wait), cancellationToken: cancellationToken);
                if (cancellationToken.IsCancellationRequested) break;
                OnCycle?.Invoke();
                remaining--;
            }
            if (!cancellationToken.IsCancellationRequested) OnEnd?.Invoke();
        }
        catch (OperationCanceledException)
        {
        }
    }
}
