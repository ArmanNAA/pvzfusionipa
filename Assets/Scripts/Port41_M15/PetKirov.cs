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

public class PetKirov : MiniPet
{
    private Zombie target;
    private int cnt;

    public PetKirov()
    {
    }
    protected override void AnimAttack()
    {
        Vector3 p = shoot != null ? shoot.position : transform.position;
        if (CreateBullet.Instance != null)
        {
            var go = CreateBullet.Instance.SetBullet(p.x, p.y, thePetRow, (int)BulletType.NormalTrack, 0);
            if (go != null && go.TryGetComponent<Bullet>(out var b))
            {
                b.theBulletDamage = Mathf.Max(60, Mathf.RoundToInt(damage));
                BulletUpdate(b);
            }
        }
        cnt++;
    }
    protected override void AttackReady(bool moveOver)
    {
        target = FindLeftmostZombie();
        if (target == null)
        {
            SetTarget();
            return;
        }

        foreach (var candidate in Lawnf.GetAllZombies(board != null ? board : Board.Instance))
        {
            if (candidate.theZombieType != (int)ZombieType.UltimateKirovZombie) continue;
            // MiniPet's elapsed timer was reset before this callback. Preload two thirds of the interval.
            float interval = attackInterval > 0f ? attackInterval : 1.5f;
            attackTimer = interval * (2f / 3f);
            break;
        }
        if (anim != null) anim.SetTrigger("shoot");
        else AnimAttack();
        GetExperience(5);
    }
    private async void BulletUpdate(Bullet ob)
    {
        if (ob == null) return;
        ob.Vx = Mathf.Max(6f, attackSpeed * 3f);
        float elapsed = 0f;
        while (ob != null && elapsed < 1.5f)
        {
            await UniTask.Yield();
            elapsed += Time.deltaTime;
            if (ob != null && target != null && target.theStatus != 1)
                ob.transform.position = Vector3.MoveTowards(ob.transform.position, target.transform.position, Time.deltaTime * ob.Vx);
        }
    }
    private Zombie FindLeftmostZombie()
    {
        Zombie best = null;
        float minX = float.MaxValue;
        foreach (var z in Lawnf.GetZombiesByRow(thePetRow))
        {
            if (!CheckZombie_Search(z)) continue;
            if (z.transform.position.x < minX) { minX = z.transform.position.x; best = z; }
        }
        return best;
    }
    protected override void SetTarget()
    {
        int row = GetZombieMaxHealthRow();
        targetGrid = new Vector2Int(0, row);
        float tx = Lawnf.GetBoxXFromColumn(targetGrid.x);
        float ty = Mouse.Instance != null ? Mouse.Instance.GetLandY(tx, row) : Lawnf.GetBoxYFromRow(row);
        targetPosition = new Vector2(tx, ty);
        moving = true;
    }
    private void Start()
    {
        if (board == null) board = Board.Instance;
    }
}
