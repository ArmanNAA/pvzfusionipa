using UnityEngine;

public class Bullet_star_ice : Bullet_star
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            base.HitZombie(zombie);
            return;
        }

        target.AddfreezeLevel(10);
        int damage = target.HasBuff(EffectType.Freeze) ? theBulletDamage * 4 : theBulletDamage;
        target.TakeSourcedDamage(DamageType.Ice, damage, fromType);
        ParticleManager.Instance?.SetParticle(24, transform.position, target.theZombieRow);
        PlaySound(target);
        Die();
    }

    public override void HitLand()
    {
        ParticleManager.Instance?.SetParticle(24, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
