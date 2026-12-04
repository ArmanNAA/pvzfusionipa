using UnityEngine;

public class Bullet_pickaxeStar : Bullet_star
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
        CreateParticle.SetParticle(45, transform.position, target.theZombieRow);
        PlaySound(target);
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        CreateParticle.SetParticle(45, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
