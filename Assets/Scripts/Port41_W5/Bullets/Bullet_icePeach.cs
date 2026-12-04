using UnityEngine;

public class Bullet_icePeach : Bullet_pierce
{
    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = 3;
    }

    protected override void HitZombie(GameObject contact)
    {
        if (contact == null || !contact.TryGetComponent<Zombie>(out var target)) return;

        target.AddfreezeLevel(5);
        ParticleManager.Instance?.SetParticle(24, transform.position, target.theZombieRow);
        target.TakeSourcedDamage(DamageType.IceAll, Damage * (target.freezeSpeed == 0f ? 4 : 1), fromType);
        PlaySound(target);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        ParticleManager.Instance?.SetParticle(24, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
