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

public class PlantFireEffect : PlantEffect
{
    private int blockCount;

    public override EffectType EffectType => (EffectType)105;

    public PlantFireEffect(Plant plant)
    {
    }
    public override void OnRemove()
    {
        base.OnRemove();
    }
    public override void OnStart()
    {
        if (plant != null && plant.thePlantHealth > 0) plant.Recover(10);
    }
                    public override void OnUpdate()
    {
        if (plant == null || plant.thePlantHealth <= 0 || GameAPP.theGameStatus != 0) return;
        totalDuration += Time.deltaTime;
        if (totalDuration >= 0.75f)
        {
            totalDuration -= 0.75f;
            var cols = Physics2D.OverlapBoxAll(plant.transform.position, new Vector2(1.5f, 1.2f), 0f, LayerMask.GetMask("Zombie"));
            for (int i = 0; i < cols.Length; i++)
                if (cols[i] != null && cols[i].TryGetComponent<Zombie>(out var z) && Lawnf.InLandStatus(z))
                    z.TakeDamage(0, 20);
        }
    }
}
