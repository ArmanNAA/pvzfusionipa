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

public abstract class BaseEffect
{
    public bool first;
    public float totalDuration;

    public virtual EffectType EffectType => default(EffectType);
    public virtual float Value { get; set; }

    protected BaseEffect()
    {
    }
    public virtual void OnCover()
    {
        totalDuration = Mathf.Max(totalDuration, 1f);
    }
    public virtual void OnFixedUpdate()
    {
    }
    public virtual void OnRemove()
    {
        totalDuration = 0f;
    }
    public virtual void OnStart()
    {
        first = false;
    }
    public virtual void OnUpdate()
    {
        if (totalDuration > 0f)
        {
            totalDuration -= Time.deltaTime;
            if (totalDuration <= 0f)
            {
                totalDuration = 0f;
                OnRemove();
            }
        }
    }
}
