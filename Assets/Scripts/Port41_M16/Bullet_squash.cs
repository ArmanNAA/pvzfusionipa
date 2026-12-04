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

public class Bullet_squash : Bullet
{
    public Bullet_squash()
    {
    }
    protected virtual void AttackZombie()
    {
        if (Board.Instance != null && GameAPP.theGameStatus == 0)
        {
            var hits = Physics2D.OverlapCircleAll(transform.position, 0.75f);
            foreach (var c in hits)
            {
                if (c != null && c.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && !z.isMindControlled)
                    z.TakeDamage(0, Mathf.Max(14, theBulletDamage));
            }
        }
        GameAPP.PlaySound(14);
    }
    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        GameAPP.PlaySound(UnityEngine.Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
    protected virtual void HitZombie(Zombie zombie)
    {
        if (IsDestructionRequested || zombie == null) return;
        zombie.TakeDamage(0, Mathf.Max(20, theBulletDamage));
        if (GameAPP.theGameStatus == 0 && hitTimes <= 0) Die();
    }
    public override void InitData()
    {
        if (TryGetComponent<Collider2D>(out var col)) col.enabled = true;
        if (Mathf.Approximately(Vx, 0f)) Vx = 1.8f;
    }
    public override void JumpLand()
    {
        if (IsDestructionRequested) return;
        AttackZombie();
        HitLand();
    }
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var z)) HitZombie(z);
    }
}
