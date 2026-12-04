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

public class CaltropTorch : Plant
{
    private int count;

    public CaltropTorch()
    {
    }
    private void FireUpdate()
    {
        SummonFire();
    }
                    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision == null) return;
        if (collision.TryGetComponent<Bullet>(out var b) && !b.isZombieBullet && b.torchWood != gameObject && b.theBulletRow == thePlantRow)
        {
            b.torchWood = gameObject;
            if (board != null)
                board.boardAction.FirePeas(b, this, Mathf.Max(b.theBulletDamage * 2, 40), (int)BulletType.FirePea_orange);
            count++;
            if (count >= 10) { count = 0; SummonCaltrop(); }
        }
    }
    private void SummonCaltrop()
    {
        if (Board.Instance != null && Board.Instance.createPlant != null) Board.Instance.createPlant.SetPlant(Mathf.Clamp(thePlantColumn + 1, 0, 8), thePlantRow, 1155, isFreeSet: true);
        CreateParticle.SetParticle(11, transform.position, Mathf.Clamp(thePlantRow, 0, 5));
    }
    private void SummonFire()
    {
        if (board != null && GameAPP.theGameStatus == 0)
        {
            var target = Lawnf.GetNearestZombie(transform.position, thePlantRow, 1.0f);
            if (target != null) target.TakeDamage(0, 237);
        }
        GameAPP.PlaySound(61);
    }
    protected override void Update()
    {
        base.Update();
    }
}
