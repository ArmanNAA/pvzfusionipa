using UnityEngine;

public class Bullet_water_big : Bullet
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.TakeSourcedDamage(DamageType.NormalAll, theBulletDamage, fromType);
        ParticleManager.Instance?.SetParticle(32, transform.position, target.theZombieRow);
        PlaySound(target);
        Die();
    }

    public override void HitLand()
    {
        ParticleManager.Instance?.SetParticle(32, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
