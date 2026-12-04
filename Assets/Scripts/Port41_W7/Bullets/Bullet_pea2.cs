using UnityEngine;

public class Bullet_pea2 : Bullet
{
    private const int HitBudget = 6;

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            base.HitZombie(zombie);
            return;
        }

        if (TryRecordDistinctHit(zombie))
        {
            hitTimes++;
            target.TakeSourcedDamage(DamageType.NormalAll, theBulletDamage, fromType);
            ParticleManager.Instance?.SetParticle(ParticleType.PeaSplat, transform.position, target.theZombieRow);
            PlaySound(target);
        }

        if (hitTimes >= HitBudget)
            Die();
        else if (!IsDestructionRequested)
            hasHitTarget = false;
    }
}
