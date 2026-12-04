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

public class Bullet_smallSun : Bullet_pea
{
    private Animator Animator;

    public Bullet_smallSun()
    {
    }
    protected override void Awake()
    {
        base.Awake();
        Animator = GetComponent<Animator>();
    }
                    protected override void FixedUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        transform.Rotate(0f, 0f, -200f * Time.fixedDeltaTime);
        if (TryGetComponent<Rigidbody2D>(out var rb) && rb.velocity.sqrMagnitude > 0.01f)
            theExistTime += Time.fixedDeltaTime;
        if (theExistTime > 6f) Die();
    }
                    public override void HitLand()
    {
        if (CreateItem.Instance != null)
            CreateItem.Instance.SetCoin(Lawnf.GetColumnFromX(transform.position.x), Mathf.Clamp(theBulletRow, 0, 5), 0, 0);
        CreateParticle.SetParticle(1, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        GameAPP.PlaySound(19);
        Die();
    }
                    protected virtual void HitZombie(Zombie zombie)
    {
        if (zombie == null) return;
        zombie.TakeDamage(0, Mathf.Max(20, theBulletDamage));
        CreateParticle.SetParticle(1, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        GameAPP.PlaySound(3);
        if (GameAPP.theGameStatus == 0 && hitTimes <= 0) Die();
    }
    public override void InitData()
    {
        if (Animator == null) Animator = GetComponent<Animator>();
        if (Animator != null) Animator.enabled = true;
    }
                    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null) return;
        if (zombie.TryGetComponent<Zombie>(out var z))
        {
            HitZombie(z);
            return;
        }
        Die();
    }
}
