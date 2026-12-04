using UnityEngine;

public class Bullet_butter_ulti2 : Bullet_butter_ulti
{
    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        GameAPP.PlaySound(100, 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(24, transform.position, target.theZombieRow);
        target.TakeSourcedDamage(DamageType.IceShieldless, Damage + 5 * target.PoisonLevel, fromType);
        if (target.HasBuff(EffectType.Freeze))
        {
            target.ClearFreeze();
            target.RemoveBuff((int)EffectType.Freeze);
            target.TakeSourcedDamage(DamageType.IceShieldless, Damage * 4, fromType);
        }
        else if (target.HasBuff(EffectType.Cold))
        {
            target.SetFreeze(4f);
            target.TakeSourcedDamage(DamageType.IceShieldless, Damage, fromType);
        }
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        GameAPP.PlaySound(100, 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(24, transform.position, theBulletRow);
        Die();
    }
}
