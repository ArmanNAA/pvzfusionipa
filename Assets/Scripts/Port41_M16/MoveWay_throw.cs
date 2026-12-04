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

public class MoveWay_throw : BulletMovement
{
    public MoveWay_throw()
    {
    }
    public virtual void PositionUpdate()
    {
        if (bullet == null || bullet.isLand) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        bullet.Vy -= bullet.g * dt * 4f;
        Transform projectile = bullet.transform;
        Vector3 previous = projectile.position;
        Vector3 next = previous + new Vector3(bullet.Vx * dt, bullet.Vy * dt, 0f);
        if (bullet.Vy < 0f)
        {
            float nextClearance = next.y - LandingHeight(next.x);
            if (nextClearance <= 0f)
            {
                float previousClearance = Mathf.Max(0f, previous.y - LandingHeight(previous.x));
                float clearanceChange = previousClearance - nextClearance;
                float fraction = clearanceChange > 0f ? previousClearance / clearanceChange : 0f;
                next.x = Mathf.Lerp(previous.x, next.x, fraction);
                next.y = LandingHeight(next.x);
                bullet.isLand = true;
            }
        }
        projectile.position = next;
    }

    private float LandingHeight(float x)
    {
        Mouse mouse = Mouse.Instance;
        float ground = mouse != null && Board.Instance != null
            ? mouse.GetLandY(x, bullet.theBulletRow) : bullet.originY;
        return ground + 0.5f;
    }
    public virtual void UpdateHitFilter()
    {
        if (bullet != null) bullet.zombieBlockType = 0;
    }
}
