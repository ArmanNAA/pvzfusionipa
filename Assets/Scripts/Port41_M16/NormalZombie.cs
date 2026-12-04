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

public class NormalZombie : Zombie
{
    public GameObject duck;
    private int hash_inWater;

    public NormalZombie()
    {
    }
    protected override void Awake()
    {
        base.Awake();
    }
                    private void EnterWater()
    {
        inWater = true;
        if (duck != null) duck.SetActive(true);
        if (anim != null && hash_inWater != 0) anim.SetBool(hash_inWater, true);
        Lawnf.SetWaterSplat(transform.position, Mathf.Clamp(theZombieRow, 0, 5));
        GameAPP.PlaySound(32);
    }
                    private void ExitWater()
    {
        inWater = false;
        if (duck != null) duck.SetActive(false);
        if (anim != null && hash_inWater != 0) anim.SetBool(hash_inWater, false);
        Lawnf.SetWaterSplat(transform.position, Mathf.Clamp(theZombieRow, 0, 5));
        GameAPP.PlaySound(32);
    }
    protected virtual void FirstArmorBroken()
    {
    }
    private void MoveWaterUpdate()
    {
        if (theStatus == 1 || GameAPP.theGameStatus != 0) return;
        if (theHealth > 0f) theSpeed = Mathf.Max(0.35f, theSpeed);
    }
    protected override void OnAnimatorMove()
    {
        base.OnAnimatorMove();
        if (board == null || theStatus == 1 || GameAPP.theGameStatus != 0) return;
        bool onWater = board.GetBoxType(GetColumn(), theZombieRow) == BoxType.Water;
        if (onWater != inWater)
        {
            if (onWater) EnterWater();
            else ExitWater();
        }
    }
    protected virtual void SecondArmorBroken()
    {
    }
                    protected override void Start()
    {
        base.Start();
        hash_inWater = Animator.StringToHash("inWater");
        if (duck != null) duck.SetActive(false);
        if (board != null && board.GetBoxType(GetColumn(), theZombieRow) == BoxType.Water)
            EnterWater();
    }
}
