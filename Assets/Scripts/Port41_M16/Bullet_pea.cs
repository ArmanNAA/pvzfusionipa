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

public class Bullet_pea : Bullet
{
    public Bullet_pea()
    {
    }
    public override void HitLand()
    {
        Die();
    }
                    protected virtual void HitPlant(Plant plant)
    {
        if (plant != null) plant.FlashOnce();
        ParticleManager.Instance?.SetParticle(ParticleType.PeaSplat, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        GameAPP.PlaySound(3);
        Die();
    }
                    protected virtual void HitZombie(Zombie zombie)
    {
        if (zombie == null) return;
        zombie.TakeDamage(0, Mathf.Max(20, theBulletDamage));
        ParticleManager.Instance?.SetParticle(ParticleType.PeaSplat, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        GameAPP.PlaySound(3);
        if (GameAPP.theGameStatus == 0 && hitTimes <= 0) Die();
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
                    protected override void HitPlant(GameObject plant)
    {
        if (plant == null) return;
        if (plant.TryGetComponent<Plant>(out var p))
        {
            HitPlant(p);
            return;
        }
        Die();
    }
}
