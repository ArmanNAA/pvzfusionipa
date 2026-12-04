using UnityEngine;

public class Bullet_melon_small : Bullet
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        PlaySound(target);
        ParticleManager.Instance?.SetParticle(111, transform.position, target.theZombieRow);
        Die();
    }

    public override void HitLand()
    {
        ParticleManager.Instance?.SetParticle(111, transform.position, theBulletRow);
        base.HitLand();
    }
}
