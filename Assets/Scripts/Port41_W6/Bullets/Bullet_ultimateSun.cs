using System.Collections.Generic;
using UnityEngine;

public class Bullet_ultimateSun : Bullet_pierce
{
    public bool raised;

    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = 1;
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null) return;
        Vector2 center = transform.position;
        Explode(center, Damage);
        if (raised)
        {
            var consumed = new HashSet<Bullet>();
            foreach (var hit in Physics2D.OverlapCircleAll(center, 1.5f, LayerMask.GetMask("Bullet")))
            {
                var bullet = hit.GetComponentInParent<Bullet>();
                if (bullet == null || bullet.isZombieBullet != isZombieBullet || bullet.theBulletType == 165 || !consumed.Add(bullet)) continue;
                ParticleManager.Instance?.SetParticle(33, bullet.transform.position, bullet.theBulletRow);
                Explode(bullet.transform.position, Damage / 10);
                bullet.Die();
            }
        }
        CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.SmallSun, 0, center, true);
        GameAPP.PlaySound(40, .2f, 1f);
    }

    public void Explode(Vector2 center, int damage, float range = 1.5f)
    {
        ParticleManager.Instance?.SetParticle(117, center, 11);
        var targets = new HashSet<Zombie>();
        foreach (var hit in Physics2D.OverlapCircleAll(center, range, zombieLayer))
            if (BulletHitFilter.TryResolveZombie(hit, out var target) && !target.isMindControlled
                && Lawnf.InPcLandStatus(target.theStatus) && targets.Add(target))
                target.TakeSourcedDamage(DamageType.MaxDamage, damage, fromType);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.SmallSun, 0, transform.position, true);
        CreateParticle.SetParticle(96, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), .5f, 1f);
        Die();
    }

    protected override void Update()
    {
        base.Update();
        if (transform.childCount > 0 && TryGetComponent<Rigidbody2D>(out var rb))
            transform.GetChild(0).rotation = Lawnf.GetRotateFromSpeed(rb.velocity);
    }
}
