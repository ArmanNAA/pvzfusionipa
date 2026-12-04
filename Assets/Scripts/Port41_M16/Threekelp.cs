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

public class Threekelp : Tanglekelp
{
    public Threekelp()
    {
    }
    private void AnimShoot()
    {
        if (board != null && CreateBullet.Instance != null)
        {
            var bGo = CreateBullet.Instance.SetBullet(transform.position.x + 0.4f, transform.position.y + 0.3f, thePlantRow, 5, 0);
            if (bGo != null && bGo.TryGetComponent<Bullet>(out var b)) b.theBulletDamage = Port41ContentBootstrap.GetPlantAttackDamage(this, 40);
        }
        GameAPP.PlaySound(5);
    }
                    protected override GameObject SearchZombie()
    {
        Zombie best = null;
        float bestDist = float.MaxValue;
        foreach (var z in Lawnf.GetAllZombies(Board.Instance))
        {
            if (z == null || z.theStatus == 1 || z.isMindControlled) continue;
            if (Mathf.Abs(z.theZombieRow - thePlantRow) > 1) continue;
            float d = Vector2.Distance(transform.position, z.transform.position);
            if (d < 8f && d < bestDist) { bestDist = d; best = z; }
        }
        return best != null ? best.gameObject : null;
    }
    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0) return;
        if (thePlantAttackCountDown > 0f)
        {
            thePlantAttackCountDown -= Time.deltaTime;
            if (thePlantAttackCountDown <= 0f)
            {
                thePlantAttackCountDown = Mathf.Max(0.5f, thePlantAttackInterval);
                if (SearchZombie() != null) AnimShoot();
            }
        }
    }
}
