using UnityEngine;

public class Bullet_portalPea : Bullet
{
    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.SetPortaled();
        target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
        ParticleManager.Instance?.SetParticle(ParticleType.BambooDeath, transform.position, theBulletRow);
        PlaySound(target);
        Die();
    }

    protected override void HitPlant(GameObject plant)
    {
        if (IsDestructionRequested) return;
        if (plant != null && plant.TryGetComponent<Plant>(out var target))
        {
            target.TakeDamage(theBulletDamage);
            target.FlashOnce();
        }
        HitLand();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        ParticleManager.Instance?.SetParticle(ParticleType.BambooDeath, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
