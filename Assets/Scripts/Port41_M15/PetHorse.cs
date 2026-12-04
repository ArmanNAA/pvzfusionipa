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

public class PetHorse : MiniPet
{
    public GameObject horsePrefab;

    public PetHorse()
    {
    }
    protected override void AnimAttack()
    {
        float shotDamage = damage * (level == 2 ? 2f : level == 3 ? 3f : 1f);
        attackSpeed = level == 2 ? 2f : level == 3 ? 3f : 1f;
        if (anim != null) anim.SetFloat("ShootSpeed", attackSpeed);
        GetExperience(1);

        Vector3 muzzle = shoot != null ? shoot.position : transform.position;
        GameObject projectile = CreateBullet.Instance?.SetBullet(muzzle.x, muzzle.y, thePetRow, 90, 0);
        if (projectile != null && projectile.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = (int)shotDamage;
            bullet.fromType = PlantType.Synergy_魅惑僵尸;
        }
        GameAPP.PlaySound(UnityEngine.Random.Range(3, 5), 0.5f, 1f);
    }
    protected override void AttackReady(bool moveOver)
    {
        SetTarget();
        foreach (var target in Lawnf.GetZombiesByRow(thePetRow))
        {
            if (!Lawnf.InPcLandStatus(target.theStatus)) continue;
            if (anim != null) anim.SetTrigger("shoot");
            else AnimAttack();
            break;
        }
    }
    protected override void AttributeEvent()
    {
        SetHorse();
    }
    protected override void Awake()
    {
        base.Awake();
    }
    private async void HorseUpdate(GameObject horse, int row)
    {
        if (horse == null) return;
        float t = 0f;
        while (horse != null && t < 3f)
        {
            horse.transform.position += Vector3.right * 6f * Time.deltaTime;
            foreach (var z in Lawnf.GetZombiesByRow(row))
            {
                if (z != null && z.theStatus != 1 && !z.isMindControlled && Mathf.Abs(z.transform.position.x - horse.transform.position.x) < 0.7f)
                    z.TakeDamage(0, Mathf.Max(80, Mathf.RoundToInt(damage)));
            }
            t += Time.deltaTime;
            await Cysharp.Threading.Tasks.UniTask.Yield();
        }
        if (horse != null) Destroy(horse);
    }
    private void SetHorse()
    {
        if (horsePrefab == null || Board.Instance == null) return;
        float tx = Lawnf.GetBoxXFromColumn(0);
        float ty = Mouse.Instance != null ? Mouse.Instance.GetLandY(tx, thePetRow) : Lawnf.GetBoxYFromRow(thePetRow);
        var go = Instantiate(horsePrefab, new Vector3(tx, ty, 0f), Quaternion.identity, Board.Instance.transform);
        HorseUpdate(go, thePetRow);
    }
    protected override void SetTarget()
    {
        int row = GetZombieMaxHealthRow();
        if (row == thePetRow) return;
        targetGrid = new Vector2Int(0, row);
        float tx = Lawnf.GetBoxXFromColumn(targetGrid.x);
        float ty = Mouse.Instance != null ? Mouse.Instance.GetLandY(tx, row) : Lawnf.GetBoxYFromRow(row);
        targetPosition = new Vector2(tx, ty);
        moving = true;
    }
}
