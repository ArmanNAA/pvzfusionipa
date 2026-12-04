using UnityEngine;

public class Bullet_puffNut : Bullet_pierce
{
    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = 1000000;
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        long healthBeforeContact = (long)target.theHealth + target.theFirstArmorHealth;
        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        CreateParticle.SetParticle(7, transform.position, theBulletRow);
        PlaySound(target);

        theBulletDamage -= (int)System.Math.Min(theBulletDamage, healthBeforeContact);
        if (theBulletDamage <= 0) Die();
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(7, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
