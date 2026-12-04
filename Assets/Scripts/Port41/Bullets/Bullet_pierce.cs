using UnityEngine;

/// <summary>A lane projectile with a finite budget of distinct opposing targets.</summary>
public class Bullet_pierce : Bullet
{
    [Min(1)] public int maxDistinctHits = 3;
    public int damageType;
    public bool allowAirborne;
    public bool requireSameLane = true;
    protected virtual int PenetrationLimit => Mathf.Max(1, maxDistinctHits);
    protected virtual bool PierceLobbedImpact => false;

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        TryImpact(collision);
    }

    public bool TryImpact(Collider2D collision)
    {
        if (IsDestructionRequested || hasHitTarget)
            return false;

        if (!BulletHitFilter.TryResolveZombie(collision, out var target))
        {
            var plant = collision != null && isZombieBullet ? collision.GetComponentInParent<Plant>() : null;
            return CheckPlant(plant);
        }
        var movement = HitMoveWay;
        bool canHit = movement is BulletMoveWay.Track or BulletMoveWay.SmoothTrack or BulletMoveWay.Throw or BulletMoveWay.Free
            ? BulletHitFilter.CanHit(this, target, movement)
            : BulletHitFilter.CanHitZombie(this, target, requireSameLane, allowAirborne);
        return canHit && PierceZombie(target);
    }

    protected override void HitResolvedZombie(Zombie target)
    {
        if (PierceLobbedImpact) PierceZombie(target);
        else base.HitResolvedZombie(target);
    }

    protected override void HitResolvedPlant(Plant plant)
    {
        if (!TryRecordDistinctHit(plant.gameObject)) return;
        hitTimes++;
        plant.TakeDamage(Damage);
        FinishPierceHit();
    }

    private bool PierceZombie(Zombie target)
    {
        if (!TryRecordDistinctHit(target.gameObject))
            return false;

        hitTimes++;
        hasHitTarget = hitTimes >= PenetrationLimit;
        HitZombie(target.gameObject);
        FinishPierceHit();
        return true;
    }

    private void FinishPierceHit()
    {
        hasHitTarget = hitTimes >= PenetrationLimit;
        if (hasHitTarget) Die();
    }

    protected override void HitZombie(GameObject target)
    {
        if (target != null && target.TryGetComponent<Zombie>(out var zombie))
        {
            zombie.TakeDamage(damageType, theBulletDamage);
            PlaySound(zombie);
        }
    }
}
