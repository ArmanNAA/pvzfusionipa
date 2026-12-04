using UnityEngine;

public class Bullet_garlicCabbage : Bullet_sunCabbage
{
    protected override bool PierceLobbedImpact => true;
    protected override int InitialPenetrationLimit => 2;

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        CreateParticle.SetParticle(57, transform.position, target.theZombieRow);
        int poisonLevel = target.PoisonLevel;
        if (poisonLevel > 0) AddPenetration();
        target.TakeSourcedDamage(DamageType.Shieldless, Damage + 20 * poisonLevel, fromType);
        target.AddPoisonLevel();
        BounceAfterHit();
    }

    public override void HitLand()
    {
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        CreateParticle.SetParticle(57, transform.position, theBulletRow);
        Die();
    }
}
