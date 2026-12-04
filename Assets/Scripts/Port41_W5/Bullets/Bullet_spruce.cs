using UnityEngine;

public class Bullet_spruce : Bullet_pierce
{
    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = 2;
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        PlaySound(target);
    }
}
