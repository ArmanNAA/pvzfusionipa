using UnityEngine;

public class Bullet_butterMelon : Bullet_melon
{
    public override void HitLand()
    {
        CreateParticle.SetParticle(61, transform.position, theBulletRow);
        AttackOtherZombie(null);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject contact)
    {
        if (contact == null || !contact.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        CreateParticle.SetParticle(61, transform.position, target.theZombieRow);
        target.TakeSourcedDamage(DamageType.Shieldless, Damage, fromType);
        AttackEffect(target);
        AttackOtherZombie(target);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }

    protected override void AttackEffect(Zombie direct)
    {
        direct.Buttered(4f, true);
    }

    protected override void SplashEffect(Zombie splashed, float splashDuration)
    {
        splashed.Buttered(splashDuration, true);
    }
}
