using UnityEngine;

public class Bullet_ultimateJalaPea : Bullet
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
        ParticleManager.Instance?.SetParticle(33, transform.position, target.theZombieRow);
        GameAPP.PlaySound(Random.Range(59, 61), 0.5f, 1f);
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        ParticleManager.Instance?.SetParticle(33, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(59, 61), 0.5f, 1f);
        Die();
    }
}
