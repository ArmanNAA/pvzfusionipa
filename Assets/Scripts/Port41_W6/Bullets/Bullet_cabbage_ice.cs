using UnityEngine;

public class Bullet_cabbage_ice : Bullet_sunCabbage
{
    protected override bool PierceLobbedImpact => true;
    protected override int InitialPenetrationLimit => 1;

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        PlaySound(target);
        target.AddfreezeLevel(10);
        int damage = theBulletDamage;
        if (target.freezeSpeed == 0f)
        {
            AddPenetration();
            damage *= 4;
            if (parentPlant != null && parentPlant.TryGetComponent<IceCabbage>(out var source))
                source.FastShoot();
        }
        target.TakeSourcedDamage(DamageType.IceShieldless, damage, fromType);
        CreateParticle.SetParticle(24, transform.position, theBulletRow);
        BounceAfterHit(softBounceLimit: 2);
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(24, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
