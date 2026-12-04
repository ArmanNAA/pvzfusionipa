using UnityEngine;

public class Bullet_melon_ulti2 : Bullet_melon_ulti
{
    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.TakeSourcedDamage(DamageType.IceShieldless, Damage + 5 * target.PoisonLevel, fromType);
        target.AddfreezeLevel(5);
        target.AddPoisonLevel();
        PlaySound(target);
        ParticleManager.Instance?.SetParticle(24, transform.position, target.theZombieRow);
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        ParticleManager.Instance?.SetParticle(24, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
