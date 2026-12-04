using UnityEngine;

public class Bullet_seaStar : Bullet_star
{
    protected override bool AllowHitAir()
    {
        return false;
    }

    protected override void HitZombie(GameObject contact)
    {
        if (contact == null || !contact.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.TakeSourcedDamage(DamageType.Normal, Damage, fromType);
        CreateParticle.SetParticle(17, transform.position, target.theZombieRow);
        PlaySound(target);
        Die();
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(17, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
