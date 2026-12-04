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

public class Bullet_puffRandomColor : Bullet
{
    public Bullet_puffRandomColor()
    {
    }
    private void AttackZombie()
    {
        if (Board.Instance == null || GameAPP.theGameStatus != 0) return;
        var hits = Physics2D.OverlapBoxAll(transform.position, new Vector2(3.0f, 1.0f), 0f);
        foreach (var col in hits)
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && !z.isMindControlled)
            {
                z.TakeDamage(0, Mathf.Max(14, theBulletDamage));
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
        CreateParticle.SetParticle(1, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        GameAPP.PlaySound(3);
        if (GameAPP.theGameStatus == 0 && hitTimes <= 0) Die();
    }
                public override void InitData()
    {
        if (puffColor < 0 || puffColor > 6)
            puffColor = UnityEngine.Random.Range(0, 7);
        var sr = GetComponentInChildren<SpriteRenderer>(true);
        if (sr != null && sprite != null) sr.sprite = sprite;
        transform.localScale = Vector3.one;
    }
    private void TrySetMindControl(Zombie zombie)
    {
        if (zombie == null || zombie.theStatus == 1 || zombie.isMindControlled) return;
        if (UnityEngine.Random.value < 0.05f)
            zombie.SetMindControl();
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
