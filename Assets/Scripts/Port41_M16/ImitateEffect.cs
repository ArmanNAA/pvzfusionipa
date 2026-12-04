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

public class ImitateEffect : BaseEffect
{
    [SerializeField]
    private Plant plant;
    [SerializeField]
    private float timer;
    [SerializeField]
    private int count;

    public override EffectType EffectType => (EffectType)100;

    public ImitateEffect(Plant plant, float timer)
    {
        this.plant = plant;
        this.timer = timer;
        this.totalDuration = timer;
        this.first = true;
    }
    public override void OnUpdate()
    {
        base.OnUpdate();
        if (timer > 0f)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f) TimeUp();
        }
    }
    private void TimeUp()
    {
        count++;
        if (plant == null || Board.Instance == null) return;
        var near = Lawnf.Get3x3Plants(plant.thePlantColumn, plant.thePlantRow);
        near.RemoveAll(p => p == null || p == plant);
        if (near.Count > 0)
        {
            var src = near[UnityEngine.Random.Range(0, near.Count)];
            plant.ModifyDamage(0, 0.25f, add: true);
            CreateParticle.SetParticle((int)ParticleType.MindControl, plant.transform.position, plant.thePlantRow);
        }
    }
}
