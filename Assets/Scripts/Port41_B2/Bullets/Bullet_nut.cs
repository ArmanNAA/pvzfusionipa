using UnityEngine;

public class Bullet_nut : Bullet_pierce
{
    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = int.MaxValue;
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
        CreateParticle.SetParticle(7, transform.position, theBulletRow);
        PlaySound(target);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        CreateParticle.SetParticle(7, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
