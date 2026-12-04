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

public abstract class ContactMine : Plant
{
    private bool detonated;

    protected ContactMine()
    {
    }
    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (!detonated && reason is DieReason.Default or DieReason.ByShovel or DieReason.CrashInWater or DieReason.Crash)
        {
            detonated = true;
            ExplodeOnContact();
        }
    }
    protected abstract void ExplodeOnContact();
    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        TryDetonate(collision);
    }
    protected virtual void OnTriggerStay2D(Collider2D collision)
    {
        TryDetonate(collision);
    }
    private void TryDetonate(Collider2D collision)
    {
        if (detonated || board == null || !this.IsPlantActive() || GameAPP.theGameStatus != 0) return;
        if (BulletHitFilter.TryResolveZombie(collision, out var target) && SearchUniqueZombie(target)
            && target.board == board && target.theZombieRow == thePlantRow && Lawnf.InPcLandStatus(target.theStatus))
        {
            Die();
        }
    }
}
