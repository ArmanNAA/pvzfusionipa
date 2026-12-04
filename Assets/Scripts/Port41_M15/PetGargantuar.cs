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

public class PetGargantuar : MiniPet
{
    private int emptyCount;

    public PetGargantuar()
    {
    }
    protected override void AnimAttack()
    {
        if (Board.Instance != null && GameAPP.theGameStatus == 0)
        {
            var hits = Physics2D.OverlapCircleAll(transform.position, Mathf.Max(1.5f, attackRange));
            int dmg = Mathf.Max(120, Mathf.RoundToInt(damage));
            int hitCount = 0;
            foreach (var c in hits)
            {
                if (c != null && c.TryGetComponent<Zombie>(out var z) && CheckZombie(z))
                {
                    z.TakeDamage(0, dmg);
                    hitCount++;
                }
            }
            if (hitCount > 0) GetExperience(hitCount * 10);
            else emptyCount++;
        }
        ScreenShake.TriggerShake(0.15f);
        GameAPP.PlaySound(2);
    }
    [UnityEngine.Scripting.Preserve]
    private void AnimSuper()
    {
        var lawn = board != null ? board : Board.Instance;
        if (!isActiveAndEnabled || lawn == null || GameAPP.theGameStatus != 0) return;
        var all = Lawnf.GetAllZombies(lawn);
        int dmg = Mathf.Max(300, Mathf.RoundToInt(damage * 2f));
        foreach (var z in all)
        {
            if (z != null && CheckZombie(z)) z.TakeDamage(0, dmg);
        }
        if (anim != null) anim.updateMode = AnimatorUpdateMode.UnscaledTime;
        ScreenShake.TriggerShake(0.25f);
        GameAPP.PlaySound(1);
    }
    protected override void AttackReady(bool moveOver)
    {
        var nz = Lawnf.GetNearestZombie(transform.position, thePetRow, Mathf.Max(1.5f, attackRange));
        if (nz != null && CheckZombie(nz))
        {
            if (anim != null) anim.SetTrigger("shoot");
            else AnimAttack();
        }
        else
        {
            SetTarget();
        }
    }
    protected override void AttributeEvent()
    {
        var all = Lawnf.GetAllZombies(Board.Instance);
        int enemies = 0;
        foreach (var z in all)
        {
            if (z != null && CheckZombie(z) && z.GetColumn() <= 6) enemies++;
        }
        if (enemies >= 3) Skill();
    }
    protected override void SetTarget()
    {
        var nz = Lawnf.GetNearestZombie(transform.position, -1, 12f);
        if (nz != null)
        {
            thePetRow = nz.theZombieRow;
            targetPosition = nz.transform.position - new Vector3(1.0f, 0f, 0f);
            moving = true;
        }
    }
    public void Skill()
    {
        if (anim != null && anim.isActiveAndEnabled && anim.runtimeAnimatorController != null)
            anim.SetTrigger("super");
        else
            AnimSuper();
    }
}
