using UnityEngine;

public class Bullet_dragonFlame : Bullet
{
    protected override void OnDeath()
    {
        if (transform.position.x > startPosition.x + 1f) return;

        ParticleManager.Instance?.SetParticle(73, transform.position, 11);
        GameAPP.PlaySound(40, 0.3f, 1f);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        EmitImpact(theBulletRow);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        hasHitTarget = false;
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)
            || !TryRecordDistinctHit(zombie))
            return;

        target.TakeDamage(1, theBulletDamage);
        target.Warm();
        target.SetJalaed();
        EmitImpact(target.theZombieRow);
    }

    private void EmitImpact(int row)
    {
        ParticleManager.Instance?.SetParticle(ParticleType.Fire, transform.position, row);
        GameAPP.PlaySound(Random.Range(59, 61), 0.5f, 1f);
    }
}
