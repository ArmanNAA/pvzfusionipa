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

public class WetEffect : PlantEffect
{
    private float during;
    private float a;
    private bool started;
    private float speedReduction;

    public override EffectType EffectType => EffectType.Wet;

    public WetEffect(Plant plant, float during)
    {
        this.plant = plant;
        this.during = during;
        this.totalDuration = during;
        this.a = 0.25f;
    }
    public override void OnRemove()
    {
        base.OnRemove();
        RefreshSpeed();
    }
    public override void OnStart()
    {
        if (started || plant == null || totalDuration <= 0f) return;
        started = true;
        base.OnStart();
        plant.Recover(20);
        Slow();
    }
    public override void OnUpdate()
    {
        base.OnUpdate();
        if (totalDuration <= 0f || plant == null || plant.thePlantHealth <= 0 || GameAPP.theGameStatus != 0) return;
        if (Board.Instance != null) plant.Recover(1);
    }
    public void RefreshSpeed()
    {
        if (plant != null && speedReduction > 0f) plant.AddSpeed(speedReduction);
        speedReduction = 0f;
    }
    private void Slow()
    {
        if (plant == null) return;
        float previousSpeed = plant.thePlantSpeed;
        plant.AddSpeed(-Mathf.Abs(a));
        speedReduction = Mathf.Max(0f, previousSpeed - plant.thePlantSpeed);
    }
}
