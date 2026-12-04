using System.Collections.Generic;
using UnityEngine;

public class Bullet_lostMachine_red : Bullet
{
    private Transform spriteObj;
    private bool impactResolved;

    protected override void Awake()
    {
        base.Awake();
        if (transform.childCount > 0) spriteObj = transform.GetChild(0);
    }

    protected override void Update()
    {
        base.Update();
        if (spriteObj != null && TryGetComponent<Rigidbody2D>(out var rb))
        {
            spriteObj.rotation = Lawnf.GetRotateFromSpeed(rb.velocity);
        }
    }

    protected override void HitPlant(GameObject plant)
    {
        if (!TryBeginImpact()) return;
        if (plant != null && plant.TryGetComponent<Plant>(out var p))
        {
            p.TakeDamage(Mathf.Max(40, theBulletDamage));
            p.FlashOnce();
        }
        ParticleManager.Instance?.SetParticle(116, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    public override void HitLand()
    {
        if (!TryBeginImpact()) return;
        if (theBulletDamage < 0) theBulletDamage = 20;
        if (theBulletRow < 0) theBulletRow = 0;
        if (Board.Instance != null && theExistTime > 0f && theBulletDamage > 0 && zombieLayer != 0)
        {
            var board = GetComponentInParent<Board>();
            if (board == null) board = Board.Instance;
            foreach (var contact in Physics2D.OverlapCircleAll(transform.position, 0.85f, zombieLayer))
            {
                if (!BulletHitFilter.TryResolveZombie(contact, out var target)
                    || target.board != board || !Lawnf.InLandStatus(target))
                    continue;
                target.TakeDamage(0, Mathf.Max(5, theBulletDamage / 4));
                break;
            }
        }
        ParticleManager.Instance?.SetParticle(116, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (!TryBeginImpact()) return;
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var z))
        {
            z.TakeDamage(0, Mathf.Max(40, theBulletDamage));
            PlaySound(z);
        }
        var board = GetComponentInParent<Board>();
        if (board == null) board = Board.Instance;
        var seen = new HashSet<Zombie>();
        foreach (var contact in Physics2D.OverlapCircleAll(transform.position, 1.4f, zombieLayer))
        {
            if (BulletHitFilter.TryResolveZombie(contact, out var target) && target.board == board
                && Lawnf.InLandStatus(target) && seen.Add(target))
                target.TakeDamage(0, Mathf.Max(20, theBulletDamage / 2));
        }
        ParticleManager.Instance?.SetParticle(116, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        Die();
    }

    private bool TryBeginImpact()
    {
        if (impactResolved || IsDestructionRequested) return false;
        impactResolved = true;
        return true;
    }
}
