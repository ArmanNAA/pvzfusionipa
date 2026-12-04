using UnityEngine;

public class Bullet_cabbage_small : Bullet_sunCabbage
{
    private bool smallEffect;
    protected override bool PierceLobbedImpact => true;
    protected override int InitialPenetrationLimit => 3;

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        if (target.isSmall) smallEffect = true;
        else if (smallEffect) target.BeSmall(0.7f);
        target.TakeSourcedDamage(DamageType.Shieldless, Damage, fromType);
        PlaySound(target);
        CreateParticle.SetParticle(0, transform.position, theBulletRow);
        BounceAfterHit();
    }

    public override void HitLand()
    {
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        CreateParticle.SetParticle(0, transform.position, theBulletRow);
        Die();
    }
}
