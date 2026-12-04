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
using UI;

public class PetDrown : MiniPet
{
    public PetDrown()
    {
    }
    protected override void AnimAttack()
    {
        var nz = Lawnf.GetNearestZombie(transform.position, -1, Mathf.Max(8f, attackRange));
        if (nz == null || !CheckZombie(nz)) return;
        Vector3 p = shoot != null ? shoot.position : transform.position;
        if (CreateBullet.Instance != null)
        {
            var go = CreateBullet.Instance.SetBullet(p.x, p.y, nz.theZombieRow, (int)BulletType.ThreeSpike, 0);
            if (go != null && go.TryGetComponent<Bullet>(out var b))
                b.theBulletDamage = Mathf.Max(40, Mathf.RoundToInt(damage));
        }
        else
        {
            nz.TakeDamage(0, Mathf.Max(40, Mathf.RoundToInt(damage)));
        }
    }
    protected override void AttackReady(bool moveOver)
    {
        var nz = Lawnf.GetNearestZombie(transform.position, -1, Mathf.Max(6f, attackRange));
        if (nz == null) { Invoke(nameof(SetTarget), 0.25f); return; }
        if (anim != null) anim.SetTrigger("shoot");
        else AnimAttack();
        GetExperience(5);
    }
    protected override void AttributeEvent()
    {
        if (GameAPP.theGameStatus != 0) return;
        BossShoot();
        GetExperience(10);
        if (anim != null) anim.SetTrigger("shoot");
        GameAPP.PlaySound(3);
    }
    protected override void Awake()
    {
        base.Awake();
        attributeTimer = 0f;
    }
    private void BossShoot()
    {
        var lawn = board != null ? board : Board.Instance;
        if (lawn == null || lawn != Board.Instance || lawn.droppedAwardOrOver) return;
        var nz = Lawnf.GetNearestZombie(transform.position, -1, Mathf.Max(8f, attackRange));
        if (nz == null || !CheckZombie(nz)) return;
        Vector3 p = shoot != null ? shoot.position : transform.position;
        Vector3 vel = new Vector3((nz.transform.position.x - p.x) * 1.5f, 3.5f, 0f);
        var proj = new GameObject("PetDrownTrident");
        proj.transform.SetParent(lawn.transform, false);
        proj.transform.position = p;
        WeaponUpdate(proj, vel, 9.8f, nz.theZombieRow, Mathf.Max(1, level));
    }
    protected override bool CheckZombie(Zombie zombie)
    {
        return Lawnf.ThrowLandStatus(zombie) && !zombie.isMindControlled;
    }
    protected override void SetTarget()
    {
        int row = GetZombieMaxHealthRow();
        thePetRow = row;
        targetGrid = new Vector2Int(2, row);
        float tx = Lawnf.GetBoxXFromColumn(targetGrid.x);
        float ty = Mouse.Instance != null ? Mouse.Instance.GetLandY(tx, row) : Lawnf.GetBoxYFromRow(row);
        targetPosition = new Vector2(tx, ty);
        moving = true;
    }
    private async void WeaponUpdate(GameObject weapon, Vector3 velocity, float gravity, int weaponRow, int level)
    {
        var lawn = board != null ? board : Board.Instance;
        try
        {
            float t = 0f;
            while (t < 1.2f)
            {
                await UniTask.Yield();
                if (this == null || !isActiveAndEnabled || weapon == null || lawn == null
                    || lawn != Board.Instance || lawn.droppedAwardOrOver)
                    return;
                if (GameAPP.theGameStatus != 0)
                    continue;

                float dt = Time.deltaTime;
                t += dt;
                velocity.y -= gravity * dt;
                weapon.transform.position += velocity * dt;
            }
            var nz = Lawnf.GetNearestZombie(weapon.transform.position, weaponRow, 2.5f);
            if (nz != null && CheckZombie(nz))
                nz.TakeDamage(0, Mathf.Max(80, Mathf.RoundToInt(damage)) * Mathf.Max(1, level));
            if (weapon != null && lawn != null && lawn == Board.Instance)
                CreateParticle.SetParticle((int)ParticleType.WaterSplats, weapon.transform.position, weaponRow);
        }
        finally
        {
            if (weapon != null)
                Destroy(weapon);
        }
    }
}
