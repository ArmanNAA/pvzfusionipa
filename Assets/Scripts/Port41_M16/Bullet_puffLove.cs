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

public class Bullet_puffLove : Bullet
{
    public Bullet_puffLove()
    {
    }
    private void AttackZombie(int row)
    {
        if (Board.Instance == null || GameAPP.theGameStatus != 0) return;
        var hits = Physics2D.OverlapCircleAll(transform.position, 1.5f);
        foreach (var col in hits)
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && !z.isMindControlled)
            {
                if (row >= 0 && Mathf.Abs(z.theZombieRow - row) > 1) continue;
                z.TakeDamage(0, Mathf.Max(20, theBulletDamage / 2));
                TrySetMindControl(z);
            }
        }
    }
    public override void HitLand()
    {
        Die();
    }
    protected virtual void HitZombie(Zombie zombie)
    {
        if (zombie == null) return;
        zombie.TakeDamage(0, Mathf.Max(20, theBulletDamage));
        TrySetMindControl(zombie);
        AttackZombie(theBulletRow);
        if (GameAPP.theGameStatus == 0 && hitTimes <= 0) Die();
    }
    private void TrySetMindControl(Zombie zombie)
    {
        if (zombie == null || zombie.theStatus == 1 || zombie.isMindControlled) return;
        float threshold = Lawnf.TravelUltimate(5) ? 0.6f : 0.25f;
        float ratio = zombie.theMaxHealth > 0 ? zombie.CurrentFirstHealth / Mathf.Max(1f, (float)zombie.theMaxHealth) : 0f;
        if (ratio <= threshold || UnityEngine.Random.value < 0.3f)
            zombie.SetMindControl();
    }
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var z)) HitZombie(z);
    }
}
