using UnityEngine;

public class Bullet_fireMelon : Bullet_melon
{
    public override void HitLand()
    {
        CreateParticle.SetParticle(74, transform.position - Vector3.up * 0.3f, theBulletRow);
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

        CreateParticle.SetParticle(74, transform.position - Vector3.up * 0.3f, target.theZombieRow);
        target.TakeSourcedDamage(DamageType.Shieldless, Damage, fromType);
        target.SetJalaed();
        AttackOtherZombie(target);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }

    protected override void SplashEffect(Zombie splashed, float splashDuration)
    {
        splashed.SetJalaed();
    }
}
