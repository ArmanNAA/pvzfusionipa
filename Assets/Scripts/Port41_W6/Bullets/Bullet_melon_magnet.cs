using UnityEngine;

public class Bullet_melon_magnet : Bullet_melon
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

        MelonVariantSplash.DamageArmorTarget(this, target, theBulletDamage);
        AttackOtherZombie(target);
        CreateParticle.SetParticle(123, transform.position, target.theZombieRow);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        CabbageFume.RelayLobImpact(this, target.board);
        Die();
    }

    public override void HitLand()
    {
        AttackOtherZombie(null);
        CreateParticle.SetParticle(123, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }

    protected override void AttackOtherZombie(Zombie primary)
    {
        MelonVariantSplash.Apply(this, primary, melonPotAtLaunch, (target, damage) =>
        {
            MelonVariantSplash.DamageArmorTarget(this, target, damage);
        });
    }
}
