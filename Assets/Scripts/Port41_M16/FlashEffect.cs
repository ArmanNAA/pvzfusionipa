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

public class FlashEffect : IEffect
{
    private const float FlashDuration = 0.2f;
    private const float PeakBrightness = 2.5f;

    [SerializeField]
    private float flashTimer;
    [SerializeField]
    private List<SpriteRenderer> spriteRenderers = new List<SpriteRenderer>();

    public FlashEffect(List<SpriteRenderer> spriteRenderers)
    {
        this.spriteRenderers = spriteRenderers ?? new List<SpriteRenderer>();
        flashTimer = 0f;
    }
    public virtual void Main()
    {
        flashTimer = FlashDuration;
        SetBrightness(PeakBrightness);
    }
    public virtual void OnFixedUpdate()
    {
        if (flashTimer <= 0f) return;
        flashTimer = Mathf.Max(0f, flashTimer - Time.fixedDeltaTime);
        SetBrightness(Mathf.Lerp(1f, PeakBrightness, flashTimer / FlashDuration));
    }
    public virtual void OnUpdate()
    {
    }
    private void SetBrightness(float b)
    {
        if (spriteRenderers == null) return;
        foreach (var sr in spriteRenderers)
        {
            if (sr != null)
                UnitVisualEffectBridge.GetOrAdd(sr.gameObject).SetBrightness(b);
        }
    }
}
