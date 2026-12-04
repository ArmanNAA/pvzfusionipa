using UnityEngine;

public class Bullet_magnetStar : Bullet_star
{
    protected override bool AllowHitAir()
    {
        return true;
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        bool ironArmor = target.theFirstArmorType is 2 or 4 or 7 or 8
            || target.theSecondArmorType is 1 or 3 or 6
            || target is LadderZombie && target.theSecondArmorType == 2;
        target.TakeSourcedDamage(DamageType.Normal, ironArmor ? Damage * 2 : Damage, fromType);
        CreateParticle.SetParticle(46, transform.position, target.theZombieRow);
        PlaySound(target);
        Die();
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(46, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
