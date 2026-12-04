using UnityEngine;

public class IronPea : Bullet
{
    private bool impactResolved;

    public override void HitLand()
    {
        if (!TryBeginImpact()) return;
        ParticleManager.Instance?.SetParticle(18, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void HitPlant(GameObject plant)
    {
        if (plant == null || !plant.TryGetComponent<Plant>(out var target))
        {
            HitLand();
            return;
        }

        if (!TryBeginImpact()) return;
        target.TakeDamage(theBulletDamage);
        target.FlashOnce();
        ParticleManager.Instance?.SetParticle(18, transform.position, target.thePlantRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        if (!TryBeginImpact()) return;
        target.TakeSourcedDamage(DamageType.Normal, theBulletDamage + target.theSecondArmorHealth, fromType);
        target.KnockBack(0.2f, 1);
        ParticleManager.Instance?.SetParticle(18, transform.position, target.theZombieRow);
        PlaySound(target);
        Die();
    }

    protected bool TryBeginImpact()
    {
        if (impactResolved || IsDestructionRequested) return false;
        impactResolved = true;
        return true;
    }
}
