using UnityEngine;

public class Bullet_star_garlic : Bullet_star
{
    protected override void HitZombie(GameObject contact)
    {
        if (contact == null || !contact.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.TakeSourcedDamage(HitDamageType, Damage + 5 * target.PoisonLevel, fromType);
        target.AddPoisonLevel();
        ParticleManager.Instance?.SetParticle(57, transform.position, target.theZombieRow);
        PlaySound(target);
        Die();
    }

    public override void HitLand()
    {
        ParticleManager.Instance?.SetParticle(57, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
