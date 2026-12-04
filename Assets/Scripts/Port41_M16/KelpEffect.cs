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

public class KelpEffect : ZombieEffect
{
    public float duration;
    public GameObject kelp;

    public override EffectType EffectType => EffectType.Kelp;
    public override bool SoftControl => true;

    public KelpEffect(Zombie zombie, float duration)
    {
        this.zombie = zombie;
        if (zombie != null && zombie.GetEffects().TryGetValue(EffectType.Kelp, out var prev) && prev is KelpEffect existing)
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
    }
    public override void OnStart()
    {
        base.OnStart();
        if (zombie == null || zombie.theStatus == 1) return;
        if (kelp != null) kelp.SetActive(true);
        CreateParticle.SetParticle(32, zombie.transform.position, Mathf.Clamp(zombie.theZombieRow, 0, 5));
        GameAPP.PlaySound(32);
    }
    public override void OnUpdate() => OnUpdate(Time.deltaTime);

    public override void OnUpdate(float dt)
    {
        if (zombie == null || zombie.theStatus == 1 || GameAPP.theGameStatus != 0) return;
        base.OnUpdate(dt);
    }
}
