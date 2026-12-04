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

public class ColdEffect : ZombieEffect
{
    public float duration;
    public float coldSpeed;

    public override EffectType EffectType => EffectType.Cold;
    public override bool SoftControl => true;

    public ColdEffect(Zombie zombie, float coldSpeed, float duration)
    {
        this.zombie = zombie;
        this.coldSpeed = coldSpeed;
        if (zombie != null && zombie.GetEffects().TryGetValue(EffectType.Cold, out var prev) && prev is ColdEffect existing)
        {
            duration = Mathf.Max(duration, existing.duration);
            InheritFields(existing);
        }
        this.duration = duration;
        totalDuration = duration;
    }

    public override void OnRemove()
    {
        base.OnRemove();
        if (zombie != null) zombie.ClearCold();
    }

    public override void OnStart()
    {
        base.OnStart();
        if (zombie != null) zombie.ApplyCold(duration, coldSpeed);
    }

    public override void OnUpdate() => OnUpdate(Time.deltaTime);

    public override void OnUpdate(float dt)
    {
        if (zombie == null || zombie.theStatus == 1 || GameAPP.theGameStatus != 0) return;
        base.OnUpdate(dt);
        totalDuration = zombie.theSlowCountDown;
    }
}
