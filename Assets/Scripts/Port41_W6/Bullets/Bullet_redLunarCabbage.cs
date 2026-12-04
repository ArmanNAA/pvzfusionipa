using UnityEngine;

public class Bullet_redLunarCabbage : Bullet_cabbage
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        ParticleManager.Instance?.SetParticle(111, transform.position, theBulletRow);
        PlaySound(target);
        Die();
    }

    public override void HitLand()
    {
        ParticleManager.Instance?.SetParticle(111, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
