using UnityEngine;

public class Bullet_melon_hypno : Bullet_melon
{
    private bool? melonPotAtLaunch;

    protected override void Start()
    {
        base.Start();
        melonPotAtLaunch = MelonVariantSplash.HasMelonPot(this);
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        CreateParticle.SetParticle(112, transform.position, target.theZombieRow);
        target.TakeSourcedDamage(DamageType.NormalAll, theBulletDamage, fromType);
        MelonVariantSplash.TryHypnotize(target);
        AttackOtherZombie(target);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        CabbageFume.RelayLobImpact(this, target.board);
        Die();
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(112, transform.position, theBulletRow);
        AttackOtherZombie(null);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }

    protected override void AttackOtherZombie(Zombie primary)
    {
        MelonVariantSplash.Apply(this, primary, melonPotAtLaunch, (target, damage) =>
        {
            target.TakeSourcedDamage(DamageType.NormalAll, damage, fromType);
            MelonVariantSplash.TryHypnotize(target);
        });
    }
}
