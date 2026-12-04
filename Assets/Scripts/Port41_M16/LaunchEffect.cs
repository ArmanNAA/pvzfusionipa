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

public class LaunchEffect : ZombieEffect
{
    private bool state;

    public override EffectType EffectType => EffectType.Launch;

    public LaunchEffect(Zombie zombie, float value)
    {
        this.zombie = zombie;
        this.Value = value;
        this.totalDuration = Mathf.Max(0.5f, value);
    }
    public override void OnFixedUpdate()
    {
        if (zombie != null && zombie.theStatus != 1 && zombie.TryGetComponent<Rigidbody2D>(out var rb))
        {
            if (rb.velocity.y < -12f)
                rb.velocity = new Vector2(rb.velocity.x, -12f);
        }
    }
    public override void OnRemove()
    {
        if (zombie != null)
        {
            float landY = Mouse.Instance != null
                ? Mouse.Instance.GetLandY(zombie.transform.position.x, zombie.theZombieRow)
                : zombie.transform.position.y;
            if (zombie.inWater) landY += 0.25f;
            var pos = zombie.transform.position;
            zombie.AdjustPosition(zombie.gameObject, new Vector3(pos.x, landY, pos.z));
            zombie.AdjustPosition();
            if (zombie.TryGetComponent<Rigidbody2D>(out var rb))
            {
                rb.velocity = Vector2.zero;
                rb.gravityScale = 0f;
                rb.isKinematic = true;
            }
            Physics2D.SyncTransforms();
            if (zombie.shadow != null && zombie.shadow.TryGetComponent<Renderer>(out var sr))
                sr.enabled = state;
        }
        base.OnRemove();
    }
    public override void OnStart()
    {
        base.OnStart();
        state = true;
        if (zombie != null && zombie.theStatus != 1 && zombie.TryGetComponent<Rigidbody2D>(out var rb))
        {
            rb.isKinematic = false;
            rb.gravityScale = 1f;
            rb.AddForce(new Vector2(0f, Mathf.Max(4f, Value)), ForceMode2D.Impulse);
        }
    }
    public override void OnUpdate()
    {
        base.OnUpdate();
        if (zombie == null || zombie.theStatus == 1 || GameAPP.theGameStatus != 0) return;
        float landY = Mouse.Instance != null ? Mouse.Instance.GetLandY(zombie.transform.position.x, zombie.theZombieRow) : zombie.transform.position.y;
        if (state && zombie.TryGetComponent<Rigidbody2D>(out var rb) && rb.velocity.y <= 0f && zombie.transform.position.y <= landY + 0.05f)
        {
            state = false;
            rb.velocity = Vector2.zero;
            rb.gravityScale = 0f;
            rb.isKinematic = true;
            OnRemove();
        }
    }
}
