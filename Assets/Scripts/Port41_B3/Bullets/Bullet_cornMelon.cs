using UnityEngine;

public class Bullet_cornMelon : Bullet_melon
{
    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        CreateParticle.SetParticle(60, transform.position, theBulletRow);
        AttackOtherZombie(null);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        CreateParticle.SetParticle(60, transform.position, target.theZombieRow);
        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        AttackOtherZombie(target);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }
}
