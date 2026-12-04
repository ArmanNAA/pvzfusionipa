using UnityEngine;

public class Bullet_ironStar : Bullet_star
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        int damage = theBulletDamage + target.theSecondArmorHealth;
        target.TakeSourcedDamage(DamageType.Normal, damage, fromType);
        CreateParticle.SetParticle(18, transform.position, target.theZombieRow);
        PlaySound(target);
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        CreateParticle.SetParticle(18, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
