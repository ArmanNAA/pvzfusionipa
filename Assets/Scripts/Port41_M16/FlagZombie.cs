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

public class FlagZombie : Zombie
{
    public GameObject flag;
    public GameObject flagHand;

    protected override void BodyTakeDamage(int damage)
    {
        bool hadHead = theStatus != (int)ZombieStatus.Dying;
        base.BodyTakeDamage(damage);
        if (flag != null && theHealth < (long)theMaxHealth * 2 / 3)
        {
            if (flag.TryGetComponent<SpriteRenderer>(out var intact)) intact.enabled = false;
            if (flag.transform.childCount > 0) flag.transform.GetChild(0).gameObject.SetActive(true);
        }
        if (hadHead && theStatus == (int)ZombieStatus.Dying) LoseHeadEvent();
    }

    protected virtual void LoseHeadEvent()
    {
        if (flagHand != null) Destroy(flagHand);
        if (isAttacking && anim != null) anim.CrossFade("attack2", .2f);
    }

    protected override void Start()
    {
        base.Start();
        theOriginSpeed *= 1.3f;
    }
}
