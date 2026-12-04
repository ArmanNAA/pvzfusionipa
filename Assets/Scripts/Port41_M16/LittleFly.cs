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

public class LittleFly : MonoBehaviour
{
    protected Zombie target;
    protected float shootCountDown;
    protected Animator anim;
    protected bool onTarget;
    protected readonly float moveSpeed;
    protected readonly float rotationSpeed;
    protected Vector3 offset;
    protected Transform axis;
    public GameObject shoot;
    public int theFlyRow;
    public Plant parentPlant;
    public float positionOffset;
    public PlantType fromType;

    public LittleFly()
    {
        shootCountDown = 1f;
        moveSpeed = 6f;
        rotationSpeed = 5f;
        fromType = (PlantType)(-1);
    }
    protected virtual void AnimShoot()
    {
        if (target == null)
            return;

        Vector3 origin = shoot != null ? shoot.transform.position : transform.position;
        const int cactusBulletType = 37;
        const int flyMovement = 4;
        var shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, target.theZombieRow, cactusBulletType, flyMovement, 30);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet))
            return;

        bullet.fromType = fromType;
        GameAPP.PlaySound(UnityEngine.Random.Range(3, 5), 1f, 1f);
    }
    protected virtual void Awake()
    {
        anim = GetComponent<Animator>();
        axis = transform.Find("Axis") ?? transform;
        offset = new Vector3(UnityEngine.Random.Range(-0.1f, 0.1f), 0.5f, 0f);
        SetLayer(gameObject);
    }
    public virtual void Die()
    {
        Destroy(gameObject);
    }
    protected void FollowingTarget(Vector3 position)
    {
        float spd = moveSpeed > 0f ? moveSpeed : 5f;
        float rotSpd = rotationSpeed > 0f ? rotationSpeed : 6f;
        Vector3 dest = position + offset;
        transform.position = Vector3.MoveTowards(transform.position, dest, spd * Time.deltaTime);
        Vector3 diff = position - transform.position;
        if (diff.sqrMagnitude > 0.001f)
        {
            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, 0f, angle), rotSpd * Time.deltaTime);
        }
        onTarget = (transform.position - dest).sqrMagnitude <= 0.25f;
    }
    protected virtual Zombie GetZombie()
    {
        Zombie best = null;
        float bestDist = float.MaxValue;
        foreach (var z in Lawnf.GetAllZombies(Board.Instance))
        {
            if (z == null || z.isMindControlled || z.theStatus != (int)ZombieStatus.Flying) continue;
            float d = (z.transform.position - transform.position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = z; }
        }
        return best;
    }
                    protected void SetLayer(GameObject obj)
    {
        if (obj == null) return;
        string layer = $"bullet{Mathf.Clamp(theFlyRow, 0, 5)}";
        if (obj.TryGetComponent<Renderer>(out var ren))
        {
            ren.sortingLayerName = layer;
            ren.sortingOrder += 10;
        }
        UnitVisualEffectBridge.GetOrAdd(obj).SetSortingLayerAndOrder(layer, 10);
        for (int i = 0; i < obj.transform.childCount; i++)
            SetLayer(obj.transform.GetChild(i).gameObject);
    }
    protected void ShootUpdate()
    {
        shootCountDown -= Time.deltaTime;
        if (shootCountDown <= 0f)
        {
            shootCountDown = 1f;
            if (anim != null) anim.SetTrigger("shoot");
            else AnimShoot();
        }
    }
    protected virtual void Update()
    {
        if (GameAPP.theGameStatus != 0) return;
        if (target == null || target.theStatus != (int)ZombieStatus.Flying || target.isMindControlled)
            target = GetZombie();
        if (target != null)
        {
            FollowingTarget(target.transform.position);
            if (onTarget) ShootUpdate();
        }
        else if (parentPlant != null)
        {
            FollowingTarget(parentPlant.transform.position + Vector3.up * 0.6f);
        }
    }
}
