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

public class BallistaBomb : MonoBehaviour
{
    public PlantType fromType;
    public float timer;
    public Zombie zombie;
    public int damage;
    public ParticleType particleType;

    public BallistaBomb()
    {
    }

    private void ExplodeAction(Zombie zombie, int damage)
    {
        if (zombie == null) return;

        Vector2 center = (zombie.shadow != null ? (Vector2)zombie.shadow.transform.position
            : (Vector2)zombie.transform.position) + Vector2.up * 0.8f;
        ParticleManager.Instance?.SetParticle(particleType, center);
        var hit = new HashSet<Zombie>();
        foreach (Collider2D contact in Physics2D.OverlapCircleAll(center, 1.5f, LayerMask.GetMask("Zombie")))
        {
            if (!BulletHitFilter.TryResolveZombie(contact, out var target)
                || target.isMindControlled || Mathf.Abs(target.theZombieRow - zombie.theZombieRow) > 1
                || !Lawnf.InLandStatus(target) || !hit.Add(target))
                continue;

            target.TakeSourcedDamage(DamageType.Explode, damage, fromType);
        }

        if ((int)particleType == 108)
            GameAPP.PlaySound(139, 1f, 1f);
        else
            GameAPP.PlaySound(40, 0.2f, 1f);
    }

    private void Update()
    {
        if (GameAPP.theGameStatus != 0) return;

        timer -= Time.deltaTime;
        if (timer >= 0f) return;

        ExplodeAction(zombie, damage);
        Destroy(this);
    }
}
