using UnityEngine;

public class Bullet_garlicButter : Bullet_butter
{
    protected override void HitZombie(GameObject contact)
    {
        if (contact == null || !contact.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        GameAPP.PlaySound(100, 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(57, transform.position, target.theZombieRow);
        target.TakeSourcedDamage(DamageType.Shieldless, Damage + 20 * target.PoisonLevel, fromType);
        target.Buttered(4f, false);
        target.SetPoison(10f);
        Die();
    }

    public override void HitLand()
    {
        GameAPP.PlaySound(100, 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(57, transform.position, theBulletRow);
        Die();
    }
}
