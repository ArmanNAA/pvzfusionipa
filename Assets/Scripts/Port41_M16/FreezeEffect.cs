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

public class FreezeEffect : ZombieEffect
{
    public float duration;
    public GameObject iceTrap;

    public override EffectType EffectType => EffectType.Freeze;
    public override bool HardControl => true;

    public FreezeEffect(Zombie zombie, float duration)
    {
        this.zombie = zombie;
        if (zombie != null && zombie.GetEffects().TryGetValue(EffectType.Freeze, out var prev) && prev is FreezeEffect existing)
        {
            duration = Mathf.Max(duration, existing.duration);
            InheritFields(existing);
        }
        this.duration = duration;
        totalDuration = Mathf.Max(0f, duration);
    }

    public override void OnRemove()
    {
        base.OnRemove();
        if (zombie != null) zombie.ClearFreeze();
        if (iceTrap != null)
        {
            if (zombie != null)
                ParticleManager.Instance?.SetParticle(145, (Vector2)iceTrap.transform.position, zombie.theZombieRow, true);
            UnityEngine.Object.Destroy(iceTrap);
            iceTrap = null;
        }
    }

    public override void OnStart()
    {
        base.OnStart();
        if (zombie == null || !zombie.Alive) return;
        zombie.SetFreeze(duration);
        if (iceTrap != null) iceTrap.SetActive(zombie.isFrozen);
    }

    public override void OnUpdate() => OnUpdate(Time.deltaTime);

    public override void OnUpdate(float dt)
    {
        if (zombie == null || zombie.theStatus == 1 || GameAPP.theGameStatus != 0) return;
        base.OnUpdate(dt);
        bool wasActive = totalDuration > 0f;
        totalDuration = zombie.theFreezeCountDown;
        if (wasActive && totalDuration <= 0f) OnRemove();
    }
}
