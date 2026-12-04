using UnityEngine;

public class Bullet_cactus_ice : Bullet_pierce
{
    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = 3;
        allowAirborne = true;
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        target.AddfreezeLevel(10);
        bool flying = target.theStatus == (int)ZombieStatus.Flying;
        if (!flying) hasHitTarget = true;

        int damage = theBulletDamage;
        if (flying) damage *= 4;
        if (target.isFrozen) damage *= 4;
        target.TakeSourcedDamage(DamageType.IceShieldless, damage, fromType);

        PlaySound(target);
        ParticleManager.Instance?.SetParticle(24, transform.position, target.theZombieRow);
        if (!flying) Die();
    }
}
