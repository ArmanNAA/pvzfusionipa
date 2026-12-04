using UnityEngine;

public class Bullet_butter_ulti : Bullet
{
    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.TakeSourcedDamage(DamageType.Shieldless, Damage + 5 * target.PoisonLevel, fromType);
        GameAPP.PlaySound(100, 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(57, transform.position, target.theZombieRow);
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        GameAPP.PlaySound(100, 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(57, transform.position, theBulletRow);
        Die();
    }
}
