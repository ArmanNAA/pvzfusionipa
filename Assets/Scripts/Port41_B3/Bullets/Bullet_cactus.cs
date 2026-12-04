using UnityEngine;

public class Bullet_cactus : Bullet
{
    internal static bool IsFlying(Zombie zombie)
    {
        return zombie != null && (zombie.theStatus == (int)ZombieStatus.Flying || TypeMgr.IsAirborneZombie(zombie));
    }

    protected override void CheckZombie(GameObject zombie)
    {
        if (hasHitTarget || zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        bool sameLane = isZombieBullet || (!FreeAim && theMovingWay != 2);
        if (!BulletHitFilter.CanHitZombie(this, target, sameLane, allowAirborne: true)) return;
        if (!isZombieBullet && !IsFlying(target) && !BulletHitFilter.CanHitGroundZombie(target)) return;

        hasHitTarget = true;
        HitZombie(zombie);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target))
        {
            target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
            PlaySound(target);
            if ((int)fromType == 1488 && IsFlying(target)) target.BeSmall(0.7f);
        }
        Die();
    }
}
