using UnityEngine;

public class Bullet_smallButter : Bullet_butter
{
    protected override void HitZombie(GameObject contact)
    {
        if (contact == null || !contact.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        GameAPP.PlaySound(100, 0.5f, 1f);
        CreateParticle.SetParticle(44, transform.position, target.theZombieRow);
        target.TakeSourcedDamage(DamageType.Shieldless, Damage, fromType);

        // The Live shrink adapter represents the reduced size on the transform.
        float scale = Mathf.Abs(target.transform.localScale.y);
        if (Mathf.Approximately(scale, 0.7f) || Mathf.Approximately(scale, 0.4f))
            target.Buttered(1.5f, true);
        else
            target.BeSmall(0.7f);
        Die();
    }

    public override void HitLand()
    {
        GameAPP.PlaySound(100, 0.5f, 1f);
        CreateParticle.SetParticle(44, transform.position, theBulletRow);
        Die();
    }
}
