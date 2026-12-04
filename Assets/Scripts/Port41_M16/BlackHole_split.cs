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

public class BlackHole_split : BlackHole
{
    protected float maxTime = 4f;
    protected float baseTime = 2f;
    protected float damageMultiplier = 1f;

    public BlackHole_split()
    {
    }
    private bool collapsed;

    public override void AnimDesotry()
    {
        if (collapsed) return;
        collapsed = true;

        Vector2 position = transform.position;
        ParticleManager.Instance?.SetParticle(88, position, 11, true);
        GameAPP.PlaySound(41, 0.5f, 1f);
        ScreenShake.TriggerShake(0.05f);

        if (Board.Instance != null && GameAPP.theGameStatus == 0)
        {
            // The direct collapse callback can also be invoked before a launcher assigns damage.
            int damage = theDamage > 0 ? theDamage : 11;
            Physics2D.SyncTransforms();
            var hit = new HashSet<Zombie>();
            foreach (var contact in Physics2D.OverlapCircleAll(position, 4f, LayerMask.GetMask("Zombie")))
            {
                if (BulletHitFilter.TryResolveZombie(contact, out var zombie) && !zombie.isMindControlled
                    && zombie.theStatus != 1 && hit.Add(zombie))
                    zombie.TakeDamage((int)DamageType.Carred, damage);
            }
        }
        Destroy(gameObject);
    }
    protected override void FixedUpdate()
    {
    }
    protected override void Start()
    {
        base.Start();
        if (!main)
            baseTime -= 1f;
        else
            ParticleManager.Instance?.SetParticle(11, (Vector2)transform.position, 11, true);

        if (gold)
            baseTime = 3f;
        if (Board.Instance != null && Board.Instance.boardTag.rogueShooting)
            damageMultiplier = 0.3f;
        if (Lawnf.TravelUltimate((UltiBuff)30))
            damageMultiplier *= 1.5f;
        if (Lawnf.TravelUltimate((UltiBuff)31))
            maxTime *= 2f;
        baseTime = 2f;
    }
}
