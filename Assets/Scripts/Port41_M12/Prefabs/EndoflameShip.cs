using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using PlantType = MixData.PlantType;
using BulletType = CreateBullet.BulletType;
using BoardTag = Board.BoardTag;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;

public class EndoflameShip : MonoBehaviour
{
    public SortingGroup sortingGroup;
    public Animator anim;
    public LineRenderer line;
    public Transform shoot;
    public Board board;
    public int row;
    private Zombie targetZombie;
    private RaycastHit2D[] results = Array.Empty<RaycastHit2D>();
    private LayerMask zombieLayer;
    private readonly List<Zombie> extraHitZombies = new List<Zombie>();
    private readonly List<Zombie> lineZombies = new List<Zombie>();

    private void Awake()
    {
        if (anim == null) anim = GetComponent<Animator>();
        if (sortingGroup == null) sortingGroup = GetComponent<SortingGroup>();
        zombieLayer = LayerMask.GetMask("Zombie");
    }

    private void LineUpdate()
    {
        if (line == null || shoot == null) return;
        line.SetPosition(0, shoot.position);
        if (targetZombie != null)
            line.SetPosition(1, targetZombie.transform.position);
    }

    private void LineCheckUpdate()
    {
        if (shoot == null) return;
        results = Physics2D.RaycastAll(shoot.position, Vector2.right, 100000f, zombieLayer);
        targetZombie = null;
        for (int i = 0; i < results.Length; i++)
        {
            var col = results[i].collider;
            if (col != null && col.TryGetComponent<Zombie>(out var z) && z != null && Lawnf.InLandStatus(z))
            {
                targetZombie = z;
                if (line != null && Lawnf.TravelAdvanced(AdvBuff.Shooting_光棱2))
                {
                    line.SetPosition(0, shoot.position);
                    line.SetPosition(1, col.bounds.center.With(x: shoot.position.x));
                }
                else if (line != null)
                {
                    line.SetPosition(0, shoot.position);
                    line.SetPosition(1, z.transform.position.Add(y: 0.5f));
                }
                break;
            }
        }
    }

    private void Update()
    {
        if (GameAPP.theGameStatus != 0) return;
        UpdateRow();
        targetZombie = GetZombie();
        if (line != null && line.gameObject.activeSelf && shoot != null)
        {
            LineUpdate();
        }
        float desiredX = Lawnf.GetBoxXFromColumn(0);
        float desiredY = Mouse.Instance != null ? Mouse.Instance.GetLandY(desiredX, row) : Lawnf.GetBoxYFromRow(row);
        Vector3 desired = new Vector3(desiredX, desiredY, 0f);
        if ((transform.position - desired).sqrMagnitude > 0.0001f)
        {
            transform.position = Vector3.Lerp(transform.position, desired, Mathf.Clamp01(Time.deltaTime * 2f));
        }
        if (anim != null)
        {
            anim.speed = Mathf.Max(0.2f, Time.deltaTime * 10f);
            anim.SetBool("shoot", targetZombie != null);
        }
    }

    private void FixedUpdate()
    {
        if (line != null && line.gameObject.activeSelf)
            LineCheckUpdate();
    }

    private void UpdateRow()
    {
        var z = Lawnf.GetAllZombies()
            .Where(a => a != null && a.TryGetComponent<Collider2D>(out var col) && col.enabled && Lawnf.InLandStatus(a))
            .OrderBy(a => a.transform.position.x)
            .FirstOrDefault();
        if (z != null)
        {
            row = z.theZombieRow;
            if (sortingGroup != null && board != null)
                sortingGroup.sortingLayerName = $"plant{board.VisualRow(row)}";
        }
    }

    private Zombie GetZombie()
    {
        return Lawnf.GetZombiesByRow(row)
            .Where(a => a != null && a.TryGetComponent<Collider2D>(out var col) && col.enabled && Lawnf.InLandStatus(a))
            .OrderBy(a => a.transform.position.x)
            .FirstOrDefault();
    }

    public void AnimShootStart()
    {
        GameAPP.PlaySound(75, 0.5f, 1f);
    }

    public int GetRefractCount()
    {
        if (Lawnf.TravelAdvanced(AdvBuff.Shooting_光棱3)) return 3;
        return Lawnf.TravelAdvanced(AdvBuff.Shooting_光棱2) ? 1 : 0;
    }

    public void AnimShoot()
    {
        if (shoot == null) return;
        GameAPP.PlaySound(UnityEngine.Random.Range(75, 77), 0.5f, 1f);
        int baseDmg = Lawnf.Multiply(500, ShootingManager.Damage);
        int refractCount = GetRefractCount();
        bool hasMax = Lawnf.TravelAdvanced(AdvBuff.Shooting_光棱Max);

        lineZombies.Clear();
        var hits = Physics2D.RaycastAll(shoot.position, Vector2.right, 100000f, zombieLayer);
        for (int i = 0; i < hits.Length; i++)
        {
            var c = hits[i].collider;
            if (c != null && c.TryGetComponent<Zombie>(out var z) && z != null && Lawnf.InLandStatus(z))
                lineZombies.Add(z);
        }

        foreach (var lz in lineZombies)
        {
            if (lz == null) continue;
            lz.ApplyDamage(DamageType.NormalAll, baseDmg, (PlantType)274);
            Collider2D lzCol = lz.GetComponent<Collider2D>();
            if (refractCount > 0 && lzCol != null)
            {
                extraHitZombies.Clear();
                var near = Physics2D.OverlapCircleAll(lzCol.bounds.center, 2f, zombieLayer);
                foreach (var nc in near)
                {
                    if (nc != null && nc.TryGetComponent<Zombie>(out var nz) && nz != null && nz != lz && Lawnf.InLandStatus(nz))
                        extraHitZombies.Add(nz);
                }
                for (int r = 0; r < refractCount && extraHitZombies.Count > 0; r++)
                {
                    var picked = extraHitZombies.GetRandom();
                    if (picked != null)
                    {
                        picked.ApplyDamage(DamageType.NormalAll, baseDmg, (PlantType)274);
                        ExtraHit(lzCol.bounds.center, picked);
                    }
                }
            }
            else if (hasMax && lzCol != null)
            {
                var near = Physics2D.OverlapCircleAll(lzCol.bounds.center, 2f, zombieLayer);
                foreach (var nc in near)
                {
                    if (nc != null && nc.TryGetComponent<Zombie>(out var nz) && nz != null && nz != lz && Lawnf.InLandStatus(nz))
                    {
                        nz.ApplyDamage(DamageType.NormalAll, baseDmg, (PlantType)274);
                        ExtraHit(lzCol.bounds.center, nz);
                    }
                }
            }
        }
    }

    public async void ExtraHit(Vector2 start, Zombie zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Collider2D>(out var zCol) || zCol == null) return;
        ParticleManager.Instance?.SetParticle(74, start, zombie.theZombieRow, true);
        if (line != null)
        {
            var go = Instantiate(line.gameObject, transform);
            var lr = go.GetComponent<LineRenderer>();
            if (lr != null)
            {
                lr.SetPosition(0, start);
                lr.SetPosition(1, zCol.bounds.center);
            }
            var token = this.GetCancellationTokenOnDestroy();
            try
            {
                await UniTask.Delay(500, cancellationToken: token);
            }
            catch (OperationCanceledException) { }
            if (go != null) Destroy(go);
        }
    }
}
