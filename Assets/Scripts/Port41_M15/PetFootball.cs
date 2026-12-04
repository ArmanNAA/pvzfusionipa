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
using UI;

public class PetFootball : MiniPet
{
    public PetFootball()
    {
    }
    protected override void AnimAttack()
    {
        var lawn = board != null ? board : Board.Instance;
        if (lawn == null || GameAPP.theGameStatus != 0 || !isActiveAndEnabled) return;

        var hits = Physics2D.OverlapCircleAll(transform.position, Mathf.Max(1.8f, attackRange));
        int damagePerTarget = Mathf.Max(220, Mathf.RoundToInt(damage));
        var damaged = new HashSet<Zombie>();
        foreach (var hit in hits)
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var zombie) || !IsEligibleTarget(lawn, zombie)
                || !damaged.Add(zombie))
                continue;
            zombie.TakeDamage(0, damagePerTarget);
        }

        if (damaged.Count > 0) GetExperience(damaged.Count * 5);
        GameAPP.PlaySound(28);
    }
    protected override void AttackReady(bool moveOver)
    {
        var lawn = board != null ? board : Board.Instance;
        if (lawn == null || GameAPP.theGameStatus != 0) return;
        var target = FindNearestTarget(lawn, 1.5f);
        if (target == null) return;

        target.TakeDamage(0, Mathf.Max(40, Mathf.RoundToInt(damage * 0.5f)));
        if (anim == null || !anim.isActiveAndEnabled || anim.runtimeAnimatorController == null)
        {
            AnimAttack();
            return;
        }

        foreach (var parameter in anim.parameters)
        {
            if (parameter.name != "shoot" || parameter.type != AnimatorControllerParameterType.Trigger) continue;
            anim.SetTrigger("shoot");
            return;
        }
        AnimAttack();
    }
    protected override void SetTarget()
    {
        var lawn = board != null ? board : Board.Instance;
        if (lawn == null) return;
        foreach (var p in Lawnf.GetAllPlants(lawn))
        {
            if (p != null && p.thePlantHealth > 0) p.Recover(10);
        }
        var nz = FindNearestTarget(lawn, 10f);
        if (nz != null)
        {
            thePetRow = nz.theZombieRow;
            targetPosition = nz.transform.position;
            moving = true;
        }
    }

    private bool IsEligibleTarget(Board lawn, Zombie zombie) =>
        zombie != null && zombie.board == lawn && zombie.isActiveAndEnabled && zombie.theHealth > 0
        && !zombie.IsAwaitingVisibleEntrance && CheckZombie(zombie);

    private Zombie FindNearestTarget(Board lawn, float range)
    {
        Zombie nearest = null;
        float closest = range * range;
        foreach (var zombie in Lawnf.GetAllZombies(lawn))
        {
            if (!IsEligibleTarget(lawn, zombie)) continue;
            float distance = ((Vector2)(zombie.transform.position - transform.position)).sqrMagnitude;
            if (distance >= closest) continue;
            nearest = zombie;
            closest = distance;
        }
        return nearest;
    }
}
