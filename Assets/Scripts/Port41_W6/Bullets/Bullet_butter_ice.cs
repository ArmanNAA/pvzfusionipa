using UnityEngine;

public class Bullet_butter_ice : Bullet_butter
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        GameAPP.PlaySound(100, 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(24, transform.position, target.theZombieRow);
        int damage = target.HasBuff(EffectType.Freeze) ? theBulletDamage * 4 : theBulletDamage;
        target.TakeSourcedDamage(DamageType.IceShieldless, damage, fromType);
        target.SetFreeze(4f);
        Die();
    }

    public override void HitLand()
    {
        GameAPP.PlaySound(100, 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(24, transform.position, theBulletRow);
        Die();
    }
}
