using UnityEngine;

public class Bullet_cabbage_ulti2 : Bullet_cabbage_ulti
{
    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.AddPoisonLevel();
        target.TakeSourcedDamage(DamageType.IceShieldless, Damage + 5 * target.PoisonLevel, fromType);
        target.AddfreezeLevel(5);
        PlaySound(target);
        ParticleManager.Instance?.SetParticle(24, transform.position, target.theZombieRow);
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(24, transform.position, theBulletRow);
        Die();
    }
}
