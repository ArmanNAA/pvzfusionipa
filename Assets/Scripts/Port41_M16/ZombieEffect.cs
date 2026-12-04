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

public abstract class ZombieEffect : BaseEffect
{
    public Zombie zombie;
    private bool rwkr;
    private float _rwkrElapsed;

    public virtual bool HardControl => false;
    public virtual bool SoftControl => false;

    protected ZombieEffect()
    {
        first = true;
    }
    protected void InheritFields<T>(T originalEffect)
    {
        if (originalEffect is ZombieEffect ze)
        {
            zombie = ze.zombie;
            rwkr = ze.rwkr;
            _rwkrElapsed = ze._rwkrElapsed;
            first = false;
            totalDuration = ze.totalDuration;
            Value = ze.Value;
        }
    }
    public override void OnRemove()
    {
        _rwkrElapsed = 0f;
        base.OnRemove();
        if (zombie != null)
        {
            zombie.RemoveBuff((int)EffectType);
            if (zombie.GetEffects().TryGetValue(EffectType, out var current) && ReferenceEquals(current, this))
                zombie.GetEffects().Remove(EffectType);
        }
    }
    public override void OnStart()
    {
        base.OnStart();
        if (first || !rwkr)
        {
            rwkr = Lawnf.TravelDebuff(5000);
            if (first) _rwkrElapsed = 0f;
        }
        first = false;
    }
    public override void OnUpdate() => OnUpdate(Time.deltaTime);

    public virtual void OnUpdate(float dt)
    {
        if (dt <= 0f) return;
        RwkrActive(dt);
    }

    private void RwkrActive(float dt)
    {
        if (!rwkr || !HardControl || zombie == null || zombie.theStatus == 1) return;
        _rwkrElapsed += dt;
        if (_rwkrElapsed > 5f)
        {
            _rwkrElapsed = 0f;
            zombie.TriggerRwkrControlBreak();
        }
    }
}
